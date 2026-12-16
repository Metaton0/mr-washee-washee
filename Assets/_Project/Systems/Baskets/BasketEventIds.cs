namespace MrWashee.Baskets
{
    /// <summary>
    /// Baskets'in dinlediği gün olayı kimlikleri (<see cref="MrWashee.Shared.DayEventTriggered.EventId"/>). Sabit metin id;
    /// gün tanımlarında (<c>DayDefinition</c>) bu yazılır, değiştirilmez.
    /// </summary>
    public static class BasketEventIds
    {
        /// <summary>Sepetli müşteri gelir, tezgaha sepet bırakır (docs/11: ilk kez 5. gün).</summary>
        public const string Arrives = "basket_arrives";
    }
}
