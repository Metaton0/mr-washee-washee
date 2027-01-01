namespace MrWashee.Shared
{
    /// <summary>Süresi olan seçenekler (docs/21, öneri): süre dolunca liste kapanmaz, baştan başlar; bedelini nesne belirler.</summary>
    public interface ITimedChoices : IChoiceInteractable
    {
        /// <summary>Bu oyuncu seçenekleri kaç saniye görür (rolüne göre değişebilir); 0 = süre yok. İstemcide de çağrılır.</summary>
        float ChoiceSeconds(PlayerId actor);

        /// <summary>Oyuncu süresinde seçmedi. Yalnızca host çağırır.</summary>
        void ChoicesExpired(PlayerId actor);
    }
}
