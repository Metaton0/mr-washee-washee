using System;

namespace MrWashee.Economy
{
    /// <summary>Mafya vadesinin sayıları (docs/10 "Mafya vadesi", <c>DebtConfig</c>'ten).</summary>
    public sealed class DebtRules
    {
        /// <summary>Vadenin haber verildiği gün (gün sonu). Demo: 5.</summary>
        public int AnnounceDay { get; }

        /// <summary>İlk vade günü (gün sonu). 10.</summary>
        public int FirstDueDay { get; }

        /// <summary>Vadeler arası gün. 5.</summary>
        public int IntervalDays { get; }

        /// <summary>İlk vade (₺, 5 oyuncu).</summary>
        public int FirstAmount { get; }

        /// <summary>Her vadede çarpan (×1,5).</summary>
        public float Growth { get; }

        /// <summary>Ödenemeyen kalanın sonraki vadeye çarpanı (×2).</summary>
        public float UnpaidMultiplier { get; }

        /// <summary>Yaptırım süresi (gün).</summary>
        public int PenaltyDays { get; }

        /// <summary>Kaçıncı ödenemeyen vadede oyun biter (2).</summary>
        public int StrikesToLose { get; }

        public DebtRules(int announceDay, int firstDueDay, int intervalDays, int firstAmount, float growth,
            float unpaidMultiplier, int penaltyDays, int strikesToLose)
        {
            AnnounceDay = Math.Max(1, announceDay);
            FirstDueDay = Math.Max(AnnounceDay, firstDueDay);
            IntervalDays = Math.Max(1, intervalDays);
            FirstAmount = Math.Max(0, firstAmount);
            Growth = Math.Max(1f, growth);
            UnpaidMultiplier = Math.Max(1f, unpaidMultiplier);
            PenaltyDays = Math.Max(1, penaltyDays);
            StrikesToLose = Math.Max(1, strikesToLose);
        }

        /// <summary><paramref name="index"/>. vadenin (0'dan) taban tutarı, oyuncu sayısı çarpanıyla.</summary>
        public int BaseAmount(int index, float playerScale)
        {
            var scale = playerScale > 0f ? playerScale : 1f;
            return (int)Math.Round(FirstAmount * scale * Math.Pow(Growth, Math.Max(0, index)), MidpointRounding.AwayFromZero);
        }

        public int DueDay(int index) => FirstDueDay + Math.Max(0, index) * IntervalDays;
    }
}
