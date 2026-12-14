using UnityEngine;

namespace MrWashee.Shared
{
    /// <summary>Seçilen dili PlayerPrefs'te saklar.</summary>
    public sealed class PlayerPrefsLanguageStore : ILanguageStore
    {
        public const string PrefKey = "language";

        public string Load() => PlayerPrefs.HasKey(PrefKey) ? PlayerPrefs.GetString(PrefKey) : null;

        public void Save(string code)
        {
            PlayerPrefs.SetString(PrefKey, code);
            PlayerPrefs.Save();
        }
    }
}
