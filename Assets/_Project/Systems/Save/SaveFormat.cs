using System.Text.RegularExpressions;

namespace MrWashee.Save
{
    /// <summary>Kayıt formatının sabitleri (docs/19).</summary>
    public static class SaveFormat
    {
        /// <summary>
        /// Kayıt formatının sürümü. Format değişince 1 artar; aynı PR'da <see cref="ISaveMigration"/> ve
        /// <c>Tests/Fixtures/save_v&lt;N&gt;.json</c> eklenir (docs/19 kural 3-4).
        /// </summary>
        public const int CurrentVersion = 7;

        /// <summary>
        /// Kayıtta izin verilen en büyük gün. Yazma, okuma ve budama aynı sınırı kullanır (dosya adı <c>day_N</c>);
        /// ağdan gelen kayıt budanamayan dosya bırakamaz.
        /// </summary>
        /// <remarks>Öneri: 99999 (gerçek oyunda ulaşılamaz bir üst sınır).</remarks>
        public const int MaxDay = 99999;

        private static readonly Regex RunIdPattern = new Regex(@"\A[0-9a-f]{32}\z", RegexOptions.CultureInvariant);

        /// <summary>
        /// <c>runId</c> klasör adı olarak kullanılır; yalnızca küçük harf, tiresiz GUID kabul edilir
        /// (ör. <c>Guid.NewGuid().ToString("N")</c>). Ağdan gelen kayıtta yol kaçışını (<c>../</c>) engeller.
        /// </summary>
        /// <remarks>Öneri: biçim docs/19'da "GUID" diye geçiyor; tiresiz küçük harf seçildi.</remarks>
        public static bool IsValidRunId(string runId) => runId != null && runId.Length == 32 && RunIdPattern.IsMatch(runId);

        /// <summary>Gün 1..<see cref="MaxDay"/> aralığında mı.</summary>
        public static bool IsValidDay(int day) => day >= 1 && day <= MaxDay;
    }
}
