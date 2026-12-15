using System;

namespace MrWashee.UI
{
    /// <summary>"Devam et" listesindeki bir satır: hangi oyun, hangi metin anahtarı, hangi gün ve tarih.</summary>
    public sealed class ContinueEntry
    {
        public string RunId { get; }

        /// <summary><c>UI</c> tablosundaki anahtar (<c>{0}</c> gün, <c>{1}</c> tarih).</summary>
        public string TextKey { get; }

        public int Day { get; }

        public DateTime CreatedAtUtc { get; }

        public ContinueEntry(string runId, string textKey, int day, DateTime createdAtUtc)
        {
            RunId = runId;
            TextKey = textKey;
            Day = day;
            CreatedAtUtc = createdAtUtc;
        }
    }
}
