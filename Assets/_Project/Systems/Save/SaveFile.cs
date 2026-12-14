using System;
using Newtonsoft.Json.Linq;

namespace MrWashee.Save
{
    /// <summary>
    /// Bir kayıt dosyasının içeriği (docs/19 "Format"). Değişmez: <see cref="State"/> kurulurken kopyalanır.
    /// <c>checksum</c> burada tutulmaz; <see cref="SaveSerializer"/> yazarken üretir, okurken doğrular.
    /// </summary>
    public sealed class SaveFile
    {
        private readonly JObject _state;

        public int SaveVersion { get; }
        public string GameVersion { get; }
        public string Build { get; }
        public string RunId { get; }
        public int Seed { get; }
        public int Day { get; }
        public DateTime CreatedAtUtc { get; }

        /// <summary>Sistemlerin durumu, <c>SaveKey → alt nesne</c>. Kopya döner; değiştirmek kaydı etkilemez.</summary>
        public JObject State => (JObject)_state.DeepClone();

        public SaveFile(int saveVersion, string gameVersion, string build, string runId, int seed, int day,
            DateTime createdAtUtc, JObject state)
        {
            SaveVersion = saveVersion;
            GameVersion = gameVersion ?? "";
            Build = build;
            RunId = runId;
            Seed = seed;
            Day = day;
            CreatedAtUtc = createdAtUtc.Kind == DateTimeKind.Utc ? createdAtUtc : createdAtUtc.ToUniversalTime();
            _state = state == null ? new JObject() : (JObject)state.DeepClone();
        }
    }
}
