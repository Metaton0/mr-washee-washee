using System;

namespace MrWashee.Gang
{
    /// <summary>Çetenin sayıları (düz C#). Değerler <c>GangConfig</c>'ten gelir; kodda sayı yok (docs/10 "Çete").</summary>
    public readonly struct GangSettings
    {
        public GangSettings(
            string encounterId,
            int day,
            string arrivalEventId,
            string memberTypeId,
            int harac,
            int fightLossTake,
            float decisionSeconds,
            float fightTimeLimitSeconds,
            float playerDownSeconds,
            int hitsToKnockDownPlayer,
            int standUpChances = 0,
            int throwOutsToBeat = 1)
        {
            if (string.IsNullOrEmpty(encounterId))
            {
                throw new ArgumentException("Karşılaşma kimliği boş olamaz.", nameof(encounterId));
            }

            if (string.IsNullOrEmpty(arrivalEventId))
            {
                throw new ArgumentException("Geliş olayı kimliği boş olamaz.", nameof(arrivalEventId));
            }

            if (string.IsNullOrEmpty(memberTypeId))
            {
                throw new ArgumentException("Çeteci tip kimliği boş olamaz.", nameof(memberTypeId));
            }

            EncounterId = encounterId;
            Day = Math.Max(1, day);
            ArrivalEventId = arrivalEventId;
            MemberTypeId = memberTypeId;
            Harac = Math.Max(0, harac);
            FightLossTake = Math.Max(0, fightLossTake);
            DecisionSeconds = Math.Max(0f, decisionSeconds);
            FightTimeLimitSeconds = Math.Max(0f, fightTimeLimitSeconds);
            PlayerDownSeconds = Math.Max(0.1f, playerDownSeconds);
            HitsToKnockDownPlayer = Math.Max(1, hitsToKnockDownPlayer);
            StandUpChances = Math.Max(0, standUpChances);
            ThrowOutsToBeat = Math.Max(1, throwOutsToBeat);
        }

        /// <summary>Sabit metin id (kayıtta bu durur), ör. <c>day3_harac</c>.</summary>
        public string EncounterId { get; }

        /// <summary>Çetenin geldiği gün (demo: 3).</summary>
        public int Day { get; }

        /// <summary><c>DayEventTriggered.EventId</c> (ör. <c>gang_arrives</c>); zamanı o günün <c>DayDefinition</c>'ı verir.</summary>
        public string ArrivalEventId { get; }

        /// <summary>Çetecinin sabit tip id'si (<c>gang</c>); <c>ThrownOut</c>/<c>BrawlHappened</c> içinde bu görünür.</summary>
        public string MemberTypeId { get; }

        /// <summary>Haraç tabanı (₺, 5 oyuncu).</summary>
        public int Harac { get; }

        /// <summary>Kavga kaybedilince alınan para tabanı (₺, 5 oyuncu).</summary>
        public int FightLossTake { get; }

        /// <summary>Liderin "Düşünün bakalım" bekleyişi (sn); dolarsa ödeme reddedilmiş sayılır.</summary>
        public float DecisionSeconds { get; }

        /// <summary>Kavga süre sınırı (sn); dolarsa kavga kaybedilir.</summary>
        public float FightTimeLimitSeconds { get; }

        /// <summary>Yere düşen oyuncunun yerde kaldığı süre (sn).</summary>
        public float PlayerDownSeconds { get; }

        /// <summary>Bir oyuncu kaç çeteci vuruşunda yere düşer (öneri).</summary>
        public int HitsToKnockDownPlayer { get; }

        /// <summary>Herkes aynı anda yere düşünce kavganın bitmeyip oyuncuların kalktığı sefer sayısı (öneri).</summary>
        public int StandUpChances { get; }

        /// <summary>Bir çeteci kaç kez dışarı atılınca pes eder (öneri; docs/13 "düşman tekrar tekrar geri geliyor").</summary>
        public int ThrowOutsToBeat { get; }
    }

    /// <summary>Oyuncu sayısına göre çete ölçeği (docs/10 "Oyuncu sayısına göre ölçek": haraç tabanı ve çeteci sayısı).</summary>
    public readonly struct GangScale
    {
        public GangScale(float extortion, int members)
        {
            Extortion = Math.Max(0f, extortion);
            Members = Math.Max(1, members);
        }

        public float Extortion { get; }

        public int Members { get; }

        /// <summary>Tam tutar, yuvarlama yarımda yukarı.</summary>
        public int Scale(int amount) => (int)Math.Round(amount * Extortion, MidpointRounding.AwayFromZero);
    }
}
