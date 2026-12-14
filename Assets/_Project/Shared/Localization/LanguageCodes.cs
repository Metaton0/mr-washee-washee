namespace MrWashee.Shared
{
    /// <summary>Desteklenen dil kodları. Türkçe kaynak dildir (docs/20).</summary>
    public static class LanguageCodes
    {
        public const string Turkish = "tr";
        public const string English = "en";

        public static bool IsSupported(string code) =>
            code == Turkish || code == English;
    }
}
