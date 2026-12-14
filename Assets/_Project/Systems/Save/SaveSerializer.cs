using System;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MrWashee.Save
{
    /// <summary>
    /// Kayıt dosyasını JSON'a yazar ve okur (docs/19 "Format"). Okurken sırasıyla: JSON → <c>checksum</c> →
    /// <c>saveVersion</c> → migration → kök alanlar. Tanımadığı alanı yok sayar, eksik alanı varsayılanla doldurur.
    /// </summary>
    /// <remarks>
    /// Öneri: <c>checksum</c> = <c>checksum</c> alanı çıkarılmış kökün boşluksuz JSON'unun SHA-256'sı (küçük harf hex).
    /// Tutmazsa kayıt bozuk sayılır ve yüklenmez. Hile koruması değildir, yalnızca bozulma kontrolüdür (docs/19).
    /// </remarks>
    public static class SaveSerializer
    {
        private const string DateFormat = "yyyy-MM-dd'T'HH:mm:ss'Z'";

        public static string Serialize(SaveFile file)
        {
            if (file == null)
            {
                throw new ArgumentNullException(nameof(file));
            }

            var root = new JObject
            {
                ["saveVersion"] = file.SaveVersion,
                ["gameVersion"] = file.GameVersion,
                ["build"] = file.Build,
                ["runId"] = file.RunId,
                ["seed"] = file.Seed,
                ["day"] = file.Day,
                ["createdAtUtc"] = file.CreatedAtUtc.ToString(DateFormat, CultureInfo.InvariantCulture),
                ["state"] = file.State,
            };

            return WithChecksum(root).ToString(Formatting.Indented);
        }

        /// <summary>Kökün <c>checksum</c> alanını (en sona) hesaplayıp yazar. Testler ve migration fixture'ları için de.</summary>
        public static JObject WithChecksum(JObject root)
        {
            root.Remove("checksum");
            root["checksum"] = ComputeChecksum(root);
            return root;
        }

        public static SaveReadResult Read(string json, string gameBuild) => Read(json, gameBuild, SaveMigrator.CreateDefault());

        public static SaveReadResult Read(string json, string gameBuild, SaveMigrator migrator)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return SaveReadResult.Fail(SaveReadStatus.Corrupt, "Boş kayıt.");
            }

            JObject root;
            try
            {
                using (var reader = new JsonTextReader(new StringReader(json)) { DateParseHandling = DateParseHandling.None })
                {
                    root = JToken.ReadFrom(reader) as JObject;
                    if (root == null || reader.Read())
                    {
                        return SaveReadResult.Fail(SaveReadStatus.Corrupt, "Kök bir JSON nesnesi değil.");
                    }
                }
            }
            catch (JsonException e)
            {
                return SaveReadResult.Fail(SaveReadStatus.Corrupt, "JSON okunamadı: " + e.Message);
            }

            var checksum = root["checksum"];
            if (checksum == null || checksum.Type != JTokenType.String)
            {
                return SaveReadResult.Fail(SaveReadStatus.Corrupt, "checksum yok.");
            }

            root.Remove("checksum");
            if (!string.Equals((string)checksum, ComputeChecksum(root), StringComparison.Ordinal))
            {
                return SaveReadResult.Fail(SaveReadStatus.Corrupt, "checksum tutmuyor.");
            }

            var versionToken = root["saveVersion"];
            if (versionToken == null || versionToken.Type != JTokenType.Integer)
            {
                return SaveReadResult.Fail(SaveReadStatus.Invalid, "saveVersion yok.");
            }

            var version = (long)versionToken;
            if (version > migrator.TargetVersion)
            {
                return SaveReadResult.Fail(SaveReadStatus.TooNew, $"saveVersion {version} > {migrator.TargetVersion}.");
            }

            if (version < 1)
            {
                return SaveReadResult.Fail(SaveReadStatus.Invalid, "saveVersion 1'den küçük.");
            }

            try
            {
                migrator.Migrate(root);
            }
            catch (InvalidOperationException e)
            {
                return SaveReadResult.Fail(SaveReadStatus.Invalid, e.Message);
            }

            return ReadRootFields(root, gameBuild);
        }

        private static SaveReadResult ReadRootFields(JObject root, string gameBuild)
        {
            var build = root["build"]?.Type == JTokenType.String ? (string)root["build"] : null;
            if (!SaveBuild.IsKnown(build))
            {
                return SaveReadResult.Fail(SaveReadStatus.Invalid, "build bilinmiyor.");
            }

            if (!SaveBuild.CanOpen(gameBuild, build))
            {
                return SaveReadResult.Fail(SaveReadStatus.WrongBuild, $"{gameBuild} oyunu {build} kaydını açamaz.");
            }

            var runId = root["runId"]?.Type == JTokenType.String ? (string)root["runId"] : null;
            if (!SaveFormat.IsValidRunId(runId))
            {
                return SaveReadResult.Fail(SaveReadStatus.Invalid, "runId geçersiz.");
            }

            if (!TryInt(root["day"], out var day) || !SaveFormat.IsValidDay(day))
            {
                return SaveReadResult.Fail(SaveReadStatus.Invalid, "day geçersiz.");
            }

            TryInt(root["seed"], out var seed);

            var createdText = root["createdAtUtc"]?.Type == JTokenType.String ? (string)root["createdAtUtc"] : null;
            if (createdText == null || !DateTime.TryParseExact(createdText, DateFormat, CultureInfo.InvariantCulture,
                    DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out var createdAt))
            {
                return SaveReadResult.Fail(SaveReadStatus.Invalid, "createdAtUtc geçersiz.");
            }

            var stateToken = root["state"];
            if (stateToken != null && stateToken.Type != JTokenType.Object && stateToken.Type != JTokenType.Null)
            {
                return SaveReadResult.Fail(SaveReadStatus.Invalid, "state bir nesne değil.");
            }

            var gameVersion = root["gameVersion"]?.Type == JTokenType.String ? (string)root["gameVersion"] : "";

            return SaveReadResult.Success(new SaveFile((int)root["saveVersion"], gameVersion, build, runId, seed, day,
                DateTime.SpecifyKind(createdAt, DateTimeKind.Utc), stateToken as JObject));
        }

        private static bool TryInt(JToken token, out int value)
        {
            value = 0;
            if (token == null || token.Type != JTokenType.Integer)
            {
                return false;
            }

            var raw = (long)token;
            if (raw < int.MinValue || raw > int.MaxValue)
            {
                return false;
            }

            value = (int)raw;
            return true;
        }

        private static string ComputeChecksum(JObject rootWithoutChecksum)
        {
            var bytes = Encoding.UTF8.GetBytes(rootWithoutChecksum.ToString(Formatting.None));
            using (var sha = SHA256.Create())
            {
                var hash = sha.ComputeHash(bytes);
                var sb = new StringBuilder(hash.Length * 2);
                foreach (var b in hash)
                {
                    sb.Append(b.ToString("x2", CultureInfo.InvariantCulture));
                }

                return sb.ToString();
            }
        }
    }
}
