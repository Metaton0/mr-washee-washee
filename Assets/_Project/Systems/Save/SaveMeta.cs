using System;

namespace MrWashee.Save
{
    /// <summary>Kayda sistemlerin dışından giren kök bilgiler: oyun kimliği, seed, gün, sürüm.</summary>
    public sealed class SaveMeta
    {
        public string RunId { get; }
        public int Seed { get; }
        public int Day { get; }
        public string GameVersion { get; }
        public string Build { get; }

        public SaveMeta(string runId, int seed, int day, string gameVersion, string build)
        {
            RunId = runId;
            Seed = seed;
            Day = day;
            GameVersion = gameVersion ?? "";
            Build = build;
        }

        /// <summary>Yeni oyun: yeni <c>runId</c> (tiresiz küçük harf GUID), 1. gün.</summary>
        public static SaveMeta NewRun(int seed, string gameVersion, string build) =>
            new SaveMeta(Guid.NewGuid().ToString("N"), seed, 1, gameVersion, build);
    }
}
