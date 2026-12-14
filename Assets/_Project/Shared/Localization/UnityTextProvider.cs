using UnityEngine.Localization.Settings;

namespace MrWashee.Shared
{
    /// <summary>Unity Localization String Table'larından metin getirir.</summary>
    public sealed class UnityTextProvider : ITextProvider
    {
        public string Get(string table, string key)
        {
            var entry = LocalizationSettings.StringDatabase.GetTableEntry(table, key).Entry;
            return entry?.GetLocalizedString();
        }
    }
}
