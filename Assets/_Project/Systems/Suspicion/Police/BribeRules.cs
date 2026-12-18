using System;

namespace MrWashee.Suspicion
{
    /// <summary>
    /// Polis rüşveti kuralları (docs/10 "Rüşvet ve baskın"). Sayılar <see cref="SuspicionConfig"/>'ten gelir.
    /// </summary>
    public sealed class BribeRules
    {
        public BribeRules(int baseAmount, int perExcess, float endsBelow, int firstDay, float baseMultiplier = 1f)
        {
            if (baseAmount < 0 || perExcess < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(baseAmount), "Rüşvet tutarları negatif olamaz.");
            }

            if (firstDay < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(firstDay), "Gün numarası 1'den başlar.");
            }

            BaseAmount = baseAmount;
            PerExcess = perExcess;
            EndsBelow = endsBelow;
            FirstDay = firstDay;
            BaseMultiplier = float.IsNaN(baseMultiplier) ? 1f : Math.Max(0f, baseMultiplier);
        }

        /// <summary>Taban rüşvet (<c>bribeBase</c>, docs/10: 250 ₺).</summary>
        public int BaseAmount { get; }

        /// <summary>Fazlanın her puanı için ek (<c>bribePerExcess</c>, docs/10: 5 ₺).</summary>
        public int PerExcess { get; }

        /// <summary>Fazla 0 ve şüphe bunun altındaysa rüşvet dönemi biter (docs/10: 80).</summary>
        public float EndsBelow { get; }

        /// <summary>Rüşvetin alınabileceği ilk gün (bar bu gün açılır).</summary>
        public int FirstDay { get; }

        /// <summary>Oyuncu sayısına göre taban çarpanı (docs/10 "Haraç, rüşvet tabanı").</summary>
        public float BaseMultiplier { get; }

        /// <summary>Rüşvet: taban × çarpan + fazla × ek, en yakın tam sayıya yuvarlanır.</summary>
        public int Amount(float excess) => Amount(excess, BaseMultiplier);

        /// <summary>Rüşvet, taban çarpanı o anki oyuncu sayısından verilerek (oyuncu ayrılır/katılırsa değişir).</summary>
        public int Amount(float excess, float baseMultiplier)
        {
            var multiplier = float.IsNaN(baseMultiplier) ? 1d : Math.Max(0d, baseMultiplier);
            var safeExcess = float.IsNaN(excess) ? 0d : Math.Max(0d, excess);
            var total = BaseAmount * multiplier + PerExcess * safeExcess;
            return total >= int.MaxValue ? int.MaxValue : (int)Math.Round(total, MidpointRounding.AwayFromZero);
        }
    }
}
