namespace MrWashee.Shared
{
    /// <summary>
    /// Oyuncunun bakıp etkileşim tuşuna (E) basabildiği nesne (docs/21). Örnek: kapı, şifre kağıdı, makine.
    /// Oyuncu (<c>Player</c>) yalnızca isteği taşır; ne olacağına nesnenin sahibi olan sistem karar verir.
    /// </summary>
    /// <remarks>
    /// Akış: istemci bakılan nesneyi bulur ve ipucunu gösterir, E'ye basınca istek host'a gider,
    /// host mesafeyi doğrular ve <see cref="CanInteract"/> doğruysa <see cref="Interact"/> çağırır.
    /// Bu arayüzü uygulayan bileşen, ağda kimliği olan nesnenin (FishNet <c>NetworkObject</c>) kendi
    /// GameObject'inde durur; sonucu herkese kendi ağ kodu taşır.
    /// </remarks>
    public interface IInteractable
    {
        /// <summary>Ekrandaki etkileşim ipucunun metin anahtarı, <c>UI</c> tablosundan (ör. <c>player.prompt.use</c>).</summary>
        string PromptKey { get; }

        /// <summary>Bu oyuncu şu an etkileşebilir mi? İstemcide ipucu için, host'ta karar için çağrılır.</summary>
        bool CanInteract(PlayerId actor);

        /// <summary>Etkileşimi uygular. Yalnızca host çağırır.</summary>
        void Interact(PlayerId actor);
    }
}
