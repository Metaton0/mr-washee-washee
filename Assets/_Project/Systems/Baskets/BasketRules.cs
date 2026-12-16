using System;

namespace MrWashee.Baskets
{
    /// <summary>
    /// Sepet sayıları, düz C#. Değerler <see cref="BasketConfig"/>'ten gelir
    /// ([docs/11](../../../../docs/11-npc.md#sepetli-npc)). Kodda sayı yoktur.
    /// </summary>
    public sealed class BasketRules
    {
        public BasketRules(
            float earlyLaundryChance,
            int laterFromDay,
            float laterLaundryChance,
            float laterMarkedChance,
            int moneyMin,
            int moneyMax,
            int laundryFee,
            float openSeconds,
            int extraBasketDay,
            float extraBasketChance,
            float extraBasketDelaySeconds)
        {
            RequireChance(earlyLaundryChance, nameof(earlyLaundryChance));
            RequireChance(laterLaundryChance, nameof(laterLaundryChance));
            RequireChance(laterMarkedChance, nameof(laterMarkedChance));
            RequireChance(extraBasketChance, nameof(extraBasketChance));

            if (laterLaundryChance + laterMarkedChance > 1f)
            {
                throw new ArgumentException("Çamaşır + tuzak olasılığı 1'i geçemez.");
            }

            if (laterFromDay < 1 || extraBasketDay < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(laterFromDay), "Gün 1'den küçük olamaz.");
            }

            if (moneyMin < 0 || moneyMax < moneyMin)
            {
                throw new ArgumentOutOfRangeException(nameof(moneyMax), "Para aralığı 0 ≤ en az ≤ en çok olmalı.");
            }

            if (laundryFee < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(laundryFee), "Ücret negatif olamaz.");
            }

            if (!(openSeconds >= 0f) || !(extraBasketDelaySeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(openSeconds), "Süreler negatif olamaz.");
            }

            EarlyLaundryChance = earlyLaundryChance;
            LaterFromDay = laterFromDay;
            LaterLaundryChance = laterLaundryChance;
            LaterMarkedChance = laterMarkedChance;
            MoneyMin = moneyMin;
            MoneyMax = moneyMax;
            LaundryFee = laundryFee;
            OpenSeconds = openSeconds;
            ExtraBasketDay = extraBasketDay;
            ExtraBasketChance = extraBasketChance;
            ExtraBasketDelaySeconds = extraBasketDelaySeconds;
        }

        /// <summary>Demo günlerinde (≤ <see cref="LaterFromDay"/>-1) "sadece çamaşır" olasılığı; kalanı para.</summary>
        public float EarlyLaundryChance { get; }

        /// <summary>Bu günden itibaren sonraki olasılıklar ve tuzak geçerli (docs/11: 6. gün).</summary>
        public int LaterFromDay { get; }

        public float LaterLaundryChance { get; }

        public float LaterMarkedChance { get; }

        public int MoneyMin { get; }

        public int MoneyMax { get; }

        /// <summary>Çamaşır sepeti ücreti (₺, temiz).</summary>
        public int LaundryFee { get; }

        /// <summary>Açılış süresi (sn): herkes görsün diye yavaş.</summary>
        public float OpenSeconds { get; }

        /// <summary>İlk sepetten sonra ek sepet şansının geçerli olduğu gün (docs/11: 5. gün).</summary>
        public int ExtraBasketDay { get; }

        public float ExtraBasketChance { get; }

        /// <summary>Ek sepetin ilk sepet açıldıktan kaç sn sonra geleceği.</summary>
        public float ExtraBasketDelaySeconds { get; }

        private static void RequireChance(float value, string name)
        {
            if (!(value >= 0f && value <= 1f))
            {
                throw new ArgumentOutOfRangeException(name, "Olasılık 0-1 arasında olmalı.");
            }
        }
    }
}
