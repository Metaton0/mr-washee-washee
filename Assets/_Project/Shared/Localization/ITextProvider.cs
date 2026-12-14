namespace MrWashee.Shared
{
    /// <summary>Tablodan metin getiren kaynak. Oyunda Unity Localization, testte sahte.</summary>
    public interface ITextProvider
    {
        /// <summary>Metni döner; tabloda yoksa null.</summary>
        string Get(string table, string key);
    }
}
