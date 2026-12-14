using System;

namespace MrWashee.Shared
{
    /// <summary>
    /// Başlangıç dilini seçer: kayıtlı tercih varsa o, yoksa Steam dili Türkçe ise tr, değilse en (docs/20).
    /// </summary>
    public static class LanguageResolver
    {
        public static string ResolveDefault(string steamLanguage) =>
            string.Equals(steamLanguage, "turkish", StringComparison.OrdinalIgnoreCase)
                ? LanguageCodes.Turkish
                : LanguageCodes.English;

        public static string Resolve(ILanguageStore store, string steamLanguage)
        {
            var saved = store?.Load();
            return LanguageCodes.IsSupported(saved) ? saved : ResolveDefault(steamLanguage);
        }

        /// <summary>Geçerli bir dil kodunu kaydeder; geçersizse false döner ve hiçbir şey yazmaz.</summary>
        public static bool TrySet(ILanguageStore store, string code)
        {
            if (store == null || !LanguageCodes.IsSupported(code))
            {
                return false;
            }

            store.Save(code);
            return true;
        }
    }
}
