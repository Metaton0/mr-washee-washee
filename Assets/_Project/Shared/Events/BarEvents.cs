namespace MrWashee.Shared
{
    /// <summary>
    /// Barmen masadaki bir müşteriye içki verdi. Yayıncı: <c>Bar</c> (yalnızca host). <c>Customers</c> dinler: müşterinin
    /// mutluluğu <see cref="MoodGain"/> kadar artar, oynama süresi <see cref="PlayTimeBonus"/> oranında uzar
    /// ([docs/10](../../../../docs/10-denge.md#masalar-ve-müşteri-mutluluğu-tableconfig-customertypedefinition)).
    /// En fazla 2 içki etkilidir; sonrakilerde etki 0 gelir (içki yine satılır).
    /// </summary>
    public readonly struct DrinkServed : IGameEvent
    {
        public int CustomerId { get; }

        /// <summary>Müşterinin bugün aldığı içki sayısı (bu dahil, 1'den).</summary>
        public int DrinkNumber { get; }

        /// <summary>Mutluluk artışı (0-100 ölçeğinde).</summary>
        public float MoodGain { get; }

        /// <summary>Oynama süresine eklenen oran (0,3 = %30).</summary>
        public float PlayTimeBonus { get; }

        public DrinkServed(int customerId, int drinkNumber, float moodGain, float playTimeBonus)
        {
            CustomerId = customerId;
            DrinkNumber = drinkNumber;
            MoodGain = moodGain < 0f ? 0f : moodGain;
            PlayTimeBonus = playTimeBonus < 0f ? 0f : playTimeBonus;
        }
    }

    /// <summary>
    /// Masadaki bir müşteri içki istedi (docs/10, öneri): <see cref="Seconds"/> içinde getiren daha çok kazanır.
    /// Yayıncı: <c>Bar</c> (yalnızca host). <c>Customers</c> dinler: istek müşterinin etrafında görünür.
    /// </summary>
    public readonly struct DrinkWished : IGameEvent
    {
        public int CustomerId { get; }

        public float Seconds { get; }

        public DrinkWished(int customerId, float seconds)
        {
            CustomerId = customerId;
            Seconds = seconds;
        }
    }

    /// <summary>İçki isteği bitti: içkisi geldi, süresi doldu ya da müşteri masadan kalktı. Yayıncı: <c>Bar</c> (yalnızca host).</summary>
    public readonly struct DrinkWishEnded : IGameEvent
    {
        public int CustomerId { get; }

        /// <summary>Süresi dolmadan içkisi geldi mi.</summary>
        public bool InTime { get; }

        public DrinkWishEnded(int customerId, bool inTime)
        {
            CustomerId = customerId;
            InTime = inTime;
        }
    }

    /// <summary>Müşteri çıkarken bahşiş bıraktı. Yayıncı: <c>Bar</c> (yalnızca host); para kasaya (kirli, <c>tip</c>) girdi.</summary>
    public readonly struct TipLeft : IGameEvent
    {
        public int CustomerId { get; }

        public int Amount { get; }

        public TipLeft(int customerId, int amount)
        {
            CustomerId = customerId;
            Amount = amount;
        }
    }
}
