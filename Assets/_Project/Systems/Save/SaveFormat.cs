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
        public const int CurrentVersion = 1;

        private static readonly Regex RunIdPattern = new Regex("^[0-9a-f]{32}$", RegexOptions.CultureInvariant);

        /// <summary>
        /// <c>runId</c> klasör adı olarak kullanılır; yalnızca küçük harf, tiresiz GUID kabul edilir
        /// (ör. <c>Guid.NewGuid().ToString("N")</c>). Ağdan gelen kayıtta yol kaçışını (<c>../</c>) engeller.
        /// </summary>
        /// <remarks>Öneri: biçim docs/19'da "GUID" diye geçiyor; tiresiz küçük harf seçildi.</remarks>
        public static bool IsValidRunId(string runId) => runId != null && RunIdPattern.IsMatch(runId);
    }
}
