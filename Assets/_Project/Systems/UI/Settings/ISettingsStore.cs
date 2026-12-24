using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>Ayarların saklandığı yer.</summary>
    public interface ISettingsStore
    {
        /// <summary>Kayıtlı metin; yoksa <c>null</c>.</summary>
        string Read(string key);

        void Write(string key, string value);
    }

    /// <summary>Ayarları <c>PlayerPrefs</c>'te saklar (docs/21).</summary>
    public sealed class PlayerPrefsSettingsStore : ISettingsStore
    {
        public string Read(string key) => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetString(key) : null;

        public void Write(string key, string value)
        {
            PlayerPrefs.SetString(key, value);
            PlayerPrefs.Save();
        }
    }
}
