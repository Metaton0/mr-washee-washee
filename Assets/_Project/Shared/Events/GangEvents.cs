using System;

namespace MrWashee.Shared
{
    /// <summary>Çete karşılaşmasının sonucu (docs/04 "Çete ve haraç"). Sayılar sabittir; kayıtta metin id durur (<c>Gang</c> README).</summary>
    public enum GangOutcome
    {
        /// <summary>Haraç ödendi.</summary>
        Paid = 0,
        /// <summary>Kavga edildi, tüm çeteciler dışarı atıldı.</summary>
        FightWon = 1,
        /// <summary>Kavga kaybedildi: çete fazladan para alıp gitti.</summary>
        FightLost = 2,
    }

    /// <summary>Çete geldi, lider tezgahta haraç istiyor (host). Yayıncı: <c>Gang</c>.</summary>
    public readonly struct GangArrived : IGameEvent
    {
        /// <summary>Karşılaşmanın sabit metin id'si (ör. <c>day3_harac</c>); kayıtta bu durur.</summary>
        public string EncounterId { get; }

        public int MemberCount { get; }

        /// <summary>İstenen haraç (₺, oyuncu sayısına göre ölçeklenmiş).</summary>
        public int Demand { get; }

        /// <summary>Liderin karar için beklediği süre (sn); dolarsa ödemeyi reddetmiş sayılır.</summary>
        public float DecisionSeconds { get; }

        public GangArrived(string encounterId, int memberCount, int demand, float decisionSeconds)
        {
            EncounterId = GangEventRules.RequireId(encounterId);
            if (memberCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(memberCount));
            }

            if (demand < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(demand));
            }

            MemberCount = memberCount;
            Demand = demand;
            DecisionSeconds = Math.Max(0f, decisionSeconds);
        }
    }

    /// <summary>Haraç reddedildi, çeteciler saldırıyor (host). Yayıncı: <c>Gang</c>.</summary>
    public readonly struct GangFightStarted : IGameEvent
    {
        public string EncounterId { get; }

        public int MemberCount { get; }

        /// <summary>Kavganın süre sınırı (sn); dolarsa kavga kaybedilir.</summary>
        public float TimeLimitSeconds { get; }

        public GangFightStarted(string encounterId, int memberCount, float timeLimitSeconds)
        {
            EncounterId = GangEventRules.RequireId(encounterId);
            if (memberCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(memberCount));
            }

            MemberCount = memberCount;
            TimeLimitSeconds = Math.Max(0f, timeLimitSeconds);
        }
    }

    /// <summary>Çete karşılaşması bitti (host). Yayıncı: <c>Gang</c>. Kalan çeteciler gider.</summary>
    public readonly struct GangResolved : IGameEvent
    {
        public string EncounterId { get; }

        public GangOutcome Outcome { get; }

        /// <summary>Kasadan gerçekte alınan para (₺). Kazanılan kavgada 0.</summary>
        public int AmountTaken { get; }

        public GangResolved(string encounterId, GangOutcome outcome, int amountTaken)
        {
            EncounterId = GangEventRules.RequireId(encounterId);
            if (amountTaken < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amountTaken));
            }

            Outcome = outcome;
            AmountTaken = amountTaken;
        }
    }

    /// <summary>
    /// Bir oyuncu yere düştü (host; docs/13 "3. gün": çeteciler oyuncuları da düşürür, ölüm yok).
    /// Yayıncı: <c>Gang</c>. <c>Player</c>/<c>Combat</c> dinler: süre boyunca girdi kapalı, beden yerde.
    /// </summary>
    public readonly struct PlayerKnockedDown : IGameEvent
    {
        public PlayerId Player { get; }

        /// <summary>Yerde kalma süresi (sn).</summary>
        public float Seconds { get; }

        public PlayerKnockedDown(PlayerId player, float seconds)
        {
            if (seconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(seconds));
            }

            Player = player;
            Seconds = seconds;
        }
    }

    /// <summary>Yere düşen oyuncu kalktı (host). Yayıncı: <c>Gang</c>.</summary>
    public readonly struct PlayerGotUp : IGameEvent
    {
        public PlayerId Player { get; }

        public PlayerGotUp(PlayerId player)
        {
            Player = player;
        }
    }

    internal static class GangEventRules
    {
        internal static string RequireId(string encounterId)
        {
            if (string.IsNullOrEmpty(encounterId))
            {
                throw new ArgumentException("Karşılaşma kimliği boş olamaz.", nameof(encounterId));
            }

            return encounterId;
        }
    }
}
