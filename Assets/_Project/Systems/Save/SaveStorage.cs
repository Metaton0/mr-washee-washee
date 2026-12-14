using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace MrWashee.Save
{
    /// <summary>
    /// Kayıt dosyalarının yeri ve yaşam döngüsü (docs/19 "Dosya yeri"):
    /// <c>&lt;kök&gt;/Saves/&lt;runId&gt;/day_&lt;N&gt;.json</c>. Önce <c>.tmp</c>'ye yazar, sonra yerine koyar;
    /// her <c>runId</c> için son N gün kalır. Aynı <c>runId</c>'den en yeni (<c>createdAtUtc</c>) geçerlidir.
    /// </summary>
    public sealed class SaveStorage
    {
        private static readonly Regex DayFile = new Regex(@"\Aday_(\d{1,5})\.json\z", RegexOptions.CultureInvariant);

        private readonly string _savesDir;
        private readonly ISaveFileSystem _fs;
        private readonly int _keepDaysPerRun;

        /// <summary>Bu oyunun sürümü (<see cref="SaveBuild"/>); açılamayan kayıtlar listelenmez.</summary>
        public string GameBuild { get; }

        /// <param name="rootPath">Genelde <c>Application.persistentDataPath</c>.</param>
        public SaveStorage(string rootPath, ISaveFileSystem fileSystem, int keepDaysPerRun, string gameBuild)
        {
            if (keepDaysPerRun < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(keepDaysPerRun), "En az 1 gün saklanmalı.");
            }

            if (!SaveBuild.IsKnown(gameBuild))
            {
                throw new ArgumentException("build bilinmiyor.", nameof(gameBuild));
            }

            _savesDir = Join(rootPath ?? throw new ArgumentNullException(nameof(rootPath)), "Saves");
            _fs = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
            _keepDaysPerRun = keepDaysPerRun;
            GameBuild = gameBuild;
        }

        /// <summary>Kaydı yazar ve yazılan metni döner (ağa aynı baytlar gider).</summary>
        public string Write(SaveFile file)
        {
            if (file == null)
            {
                throw new ArgumentNullException(nameof(file));
            }

            var json = SaveSerializer.Serialize(file);
            WriteText(file.RunId, file.Day, json);
            return json;
        }

        /// <summary>Doğrulanmış kayıt metnini olduğu gibi yazar (istemcide host'tan gelen kayıt).</summary>
        internal void WriteText(string runId, int day, string json)
        {
            if (!SaveFormat.IsValidRunId(runId))
            {
                throw new ArgumentException("runId geçersiz.", nameof(runId));
            }

            if (!SaveFormat.IsValidDay(day))
            {
                throw new ArgumentOutOfRangeException(nameof(day), $"Gün 1..{SaveFormat.MaxDay} aralığında olmalı.");
            }

            var dir = Join(_savesDir, runId);
            _fs.EnsureDirectory(dir);

            var final = Join(dir, "day_" + day.ToString(CultureInfo.InvariantCulture) + ".json");
            var tmp = final + ".tmp";
            _fs.WriteAllText(tmp, json);
            try
            {
                _fs.ReplaceOrMove(tmp, final);
            }
            catch
            {
                _fs.DeleteFile(tmp);
                throw;
            }

            Prune(dir);
        }

        /// <summary>Bir oyunun en yeni geçerli kaydı. Bozuk dosyalar atlanır.</summary>
        public SaveReadResult LoadLatest(string runId)
        {
            if (!SaveFormat.IsValidRunId(runId))
            {
                return SaveReadResult.Fail(SaveReadStatus.Invalid, "runId geçersiz.");
            }

            SaveReadResult best = null;
            SaveReadResult lastFailure = null;
            foreach (var path in DayFiles(Join(_savesDir, runId)).Select(f => f.Path))
            {
                var result = SaveSerializer.Read(_fs.ReadAllText(path), GameBuild);
                if (result.Status != SaveReadStatus.Ok)
                {
                    lastFailure = result;
                    continue;
                }

                if (result.File.RunId != runId)
                {
                    continue; // Başka klasöre kopyalanmış dosya: yok say.
                }

                if (best == null || IsNewer(result.File, best.File))
                {
                    best = result;
                }
            }

            return best ?? lastFailure ?? SaveReadResult.Fail(SaveReadStatus.NotFound, "Kayıt yok.");
        }

        /// <summary>"Devam et" listesi: her oyunun en yeni geçerli kaydı, en yeni önce.</summary>
        public IReadOnlyList<SaveRunInfo> ListRuns()
        {
            var runs = new List<SaveRunInfo>();
            foreach (var dir in _fs.ListDirectories(_savesDir))
            {
                var runId = LastSegment(dir);
                if (!SaveFormat.IsValidRunId(runId))
                {
                    continue;
                }

                var latest = LoadLatest(runId);
                if (latest.Status == SaveReadStatus.Ok)
                {
                    runs.Add(new SaveRunInfo(runId, latest.File.Day, latest.File.CreatedAtUtc, latest.File.Build));
                }
            }

            return runs.OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Day).ToList();
        }

        private void Prune(string dir)
        {
            foreach (var old in DayFiles(dir).OrderByDescending(f => f.Day).Skip(_keepDaysPerRun))
            {
                _fs.DeleteFile(old.Path);
            }
        }

        private IEnumerable<(string Path, int Day)> DayFiles(string dir)
        {
            foreach (var path in _fs.ListFiles(dir))
            {
                var match = DayFile.Match(LastSegment(path));
                if (match.Success)
                {
                    yield return (path, int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture));
                }
            }
        }

        private static bool IsNewer(SaveFile a, SaveFile b) =>
            a.CreatedAtUtc > b.CreatedAtUtc || (a.CreatedAtUtc == b.CreatedAtUtc && a.Day > b.Day);

        private static string Join(string a, string b) => a.TrimEnd('/', '\\') + "/" + b;

        private static string LastSegment(string path) => Path.GetFileName(path.TrimEnd('/', '\\'));
    }
}
