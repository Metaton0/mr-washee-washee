namespace MrWashee.Shared
{
    /// <summary>Seçilen dilin saklandığı yer (oyunda PlayerPrefs, testte sahte).</summary>
    public interface ILanguageStore
    {
        /// <summary>Kayıtlı dil kodu; yoksa null.</summary>
        string Load();

        void Save(string code);
    }
}
