using System;
using System.Collections.Generic;

namespace MrWashee.Bar
{
    /// <summary>
    /// Bar sayıları, düz C#. Değerler <see cref="BarConfig"/>'ten gelir
    /// ([docs/10](../../../../docs/10-denge.md#gelir-kalemleri), [masalar ve mutluluk](../../../../docs/10-denge.md#masalar-ve-müşteri-mutluluğu-tableconfig-customertypedefinition)).
    /// </summary>
    public sealed class BarRules
    {
        public BarRules(int drinkPrice, float drinkMoodGain, float drinkPlayTimeBonus, int maxEffectiveDrinks,
            int tipMin, int tipMax, float tipMoodThreshold, int seatsPerTable, IEnumerable<BarAppetite> appetites = null,
            int barWaitIncome = 0, float barWaitSeconds = 10f, int crateDrinkBonus = 0,
            float wishSeconds = 0f, float wishGapMin = 0f, float wishGapMax = 0f, int wishBonus = 0)
        {
            if (drinkPrice < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(drinkPrice), "İçki fiyatı negatif olamaz.");
            }

            if (!(drinkMoodGain >= 0f) || !(drinkPlayTimeBonus >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(drinkMoodGain), "İçki etkileri negatif olamaz.");
            }

            if (maxEffectiveDrinks < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxEffectiveDrinks), "Etkili içki sayısı negatif olamaz.");
            }

            if (tipMin < 0 || tipMax < tipMin)
            {
                throw new ArgumentOutOfRangeException(nameof(tipMax), "Bahşiş aralığı geçersiz.");
            }

            if (!(tipMoodThreshold >= 0f && tipMoodThreshold <= 100f))
            {
                throw new ArgumentOutOfRangeException(nameof(tipMoodThreshold), "Bahşiş eşiği 0-100 arasında olmalı.");
            }

            if (seatsPerTable < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(seatsPerTable), "Masada en az bir koltuk olmalı.");
            }

            if (barWaitIncome < 0 || !(barWaitSeconds > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(barWaitIncome), "Barda bekleyenin geliri negatif, aralığı sıfır olamaz.");
            }

            if (!(wishSeconds >= 0f) || !(wishGapMin >= 0f) || !(wishGapMax >= wishGapMin) || wishBonus < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(wishSeconds), "İçki isteğinin süresi, aralığı ve ek kazancı negatif olamaz.");
            }

            WishSeconds = wishSeconds;
            WishGapMin = wishGapMin;
            WishGapMax = wishGapMax;
            WishBonus = wishBonus;
            CrateDrinkBonus = Math.Max(0, crateDrinkBonus);
            BarWaitIncome = barWaitIncome;
            BarWaitSeconds = barWaitSeconds;
            DrinkPrice = drinkPrice;
            DrinkMoodGain = drinkMoodGain;
            DrinkPlayTimeBonus = drinkPlayTimeBonus;
            MaxEffectiveDrinks = maxEffectiveDrinks;
            TipMin = tipMin;
            TipMax = tipMax;
            TipMoodThreshold = tipMoodThreshold;
            SeatsPerTable = seatsPerTable;
            if (appetites != null)
            {
                foreach (var appetite in appetites)
                {
                    _appetites[appetite.TypeId] = appetite;
                }
            }
        }

        private readonly Dictionary<string, BarAppetite> _appetites = new Dictionary<string, BarAppetite>(StringComparer.Ordinal);

        /// <summary>Bu müşteri tipinin ikram değerleri; özel satırı yoksa genel içki değerleri.</summary>
        public BarAppetite AppetiteOf(string typeId) =>
            typeId != null && _appetites.TryGetValue(typeId, out var appetite)
                ? appetite
                : new BarAppetite(typeId ?? string.Empty, DrinkPrice, DrinkMoodGain, DrinkPlayTimeBonus, MaxEffectiveDrinks);

        /// <summary>Barda bekleyen kişi başına, <see cref="BarWaitSeconds"/>'de bir kirli gelir (₺; öneri).</summary>
        public int BarWaitIncome { get; }

        public float BarWaitSeconds { get; }

        /// <summary>Siparişle gelen kasadan verilen içkinin ek kirli geliri (₺; öneri).</summary>
        public int CrateDrinkBonus { get; }

        /// <summary>İçki isteyen müşteri kaç saniye bekler (öneri); 0 = istek yok.</summary>
        public float WishSeconds { get; }

        /// <summary>İki istek arası en az / en çok süre (sn; öneri).</summary>
        public float WishGapMin { get; }

        public float WishGapMax { get; }

        /// <summary>İsteğe süresinde yetişilen içkinin ek kirli geliri (₺; öneri).</summary>
        public int WishBonus { get; }

        /// <summary>İçki başına kirli gelir (₺). docs/10: 15.</summary>
        public int DrinkPrice { get; }

        /// <summary>İçki alınca mutluluk artışı. docs/10: +30.</summary>
        public float DrinkMoodGain { get; }

        /// <summary>İçki alınca oynama süresine eklenen oran. docs/10: +%30.</summary>
        public float DrinkPlayTimeBonus { get; }

        /// <summary>Etkisi olan en fazla içki sayısı. docs/10: 2.</summary>
        public int MaxEffectiveDrinks { get; }

        /// <summary>Bahşiş aralığı (₺, kirli). docs/10: 10-25.</summary>
        public int TipMin { get; }

        public int TipMax { get; }

        /// <summary>Müşteri çıkarken bu mutluluk ve üstündeyse bahşiş bırakır. docs/10: 70.</summary>
        public float TipMoodThreshold { get; }

        /// <summary>Masa başına koltuk (koltuk sırası = masa × bu + koltuk). docs/10: 4.</summary>
        public int SeatsPerTable { get; }
    }
}
