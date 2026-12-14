using System;

namespace MrWashee.Save
{
    /// <summary>"Devam et" listesinin bir satırı: bir oyunun (runId) en yeni geçerli kaydı.</summary>
    public sealed class SaveRunInfo
    {
        public string RunId { get; }
        public int Day { get; }
        public DateTime CreatedAtUtc { get; }
        public string Build { get; }

        public SaveRunInfo(string runId, int day, DateTime createdAtUtc, string build)
        {
            RunId = runId;
            Day = day;
            CreatedAtUtc = createdAtUtc;
            Build = build;
        }
    }
}
