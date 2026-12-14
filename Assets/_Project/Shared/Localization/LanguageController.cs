using UnityEngine.Localization.Settings;

namespace MrWashee.Shared
{
    /// <summary>
    /// Dili uygular ve saklar. Seçilen locale değişince Unity Localization bağlı metinleri anında günceller.
    /// </summary>
    public sealed class LanguageController
    {
        private readonly ILanguageStore _store;

        public LanguageController(ILanguageStore store)
        {
            _store = store;
        }

        /// <summary>Açılışta kayıtlı dili ya da Steam diline göre varsayılanı uygular ve <see cref="Loc"/>'u bağlar.</summary>
        public void Initialize(string steamLanguage)
        {
            Loc.Provider = new UnityTextProvider();
            Apply(LanguageResolver.Resolve(_store, steamLanguage));
        }

        /// <summary>Kullanıcı seçimi: uygular ve PlayerPrefs'e yazar.</summary>
        public bool Change(string code)
        {
            if (!LanguageResolver.TrySet(_store, code))
            {
                return false;
            }

            Apply(code);
            return true;
        }

        private static void Apply(string code)
        {
            var locale = LocalizationSettings.AvailableLocales.GetLocale(code);
            if (locale != null)
            {
                LocalizationSettings.SelectedLocale = locale;
            }
        }
    }
}
