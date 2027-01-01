namespace MrWashee.Shared
{
    /// <summary>
    /// Elde tutulan eşya, E'ye basılınca ne olacağını kendi söyler (ör. para çuvalı boş makinenin önündeyken "Makineye at").
    /// Yalnızca ekrandaki ipucu içindir; ne olacağına eşyanın sahibi olan sistem karar verir.
    /// </summary>
    public interface IHeldPrompt
    {
        /// <summary>İpucunun metin anahtarı (<c>UI</c> tablosu); <c>null</c> = her zamanki "Bırak".</summary>
        string HeldPromptKey { get; }
    }
}
