using System;
using System.Collections.Generic;

namespace MrWashee.Shared
{
    /// <summary>
    /// Ertesi günün polis rüşveti (docs/10 "Rüşvet ve baskın"). Gün sonunda yayınlanır; hesap ekranı önceden gösterir.
    /// <see cref="Amount"/> 0 ise ertesi gün rüşvet yok.
    /// </summary>
    public readonly struct PoliceBribeDue : IGameEvent
    {
        /// <summary>Rüşvetin alınacağı gün.</summary>
        public int DayNumber { get; }

        /// <summary>Tutar (₺). 0 = rüşvet yok.</summary>
        public int Amount { get; }

        public PoliceBribeDue(int dayNumber, int amount)
        {
            DayNumber = DayRules.RequireDayNumber(dayNumber);
            Amount = Math.Max(0, amount);
        }
    }

    /// <summary>Gün başında rüşvet kasadan ödendi (yalnızca host yayınlar).</summary>
    public readonly struct PoliceBribePaid : IGameEvent
    {
        public int DayNumber { get; }

        public int Amount { get; }

        public PoliceBribePaid(int dayNumber, int amount)
        {
            DayNumber = DayRules.RequireDayNumber(dayNumber);
            Amount = Math.Max(0, amount);
        }
    }

    /// <summary>
    /// Rüşvet ödenemedi: baskın, mekan kapanır (onaylı kaybetme durumu, docs/04). Yalnızca host yayınlar.
    /// </summary>
    public readonly struct VenueRaided : IGameEvent
    {
        public int DayNumber { get; }

        /// <summary>İstenen rüşvet.</summary>
        public int Bribe { get; }

        /// <summary>Kasadaki toplam para (kirli + temiz).</summary>
        public int Available { get; }

        public VenueRaided(int dayNumber, int bribe, int available)
        {
            DayNumber = DayRules.RequireDayNumber(dayNumber);
            Bribe = Math.Max(0, bribe);
            Available = Math.Max(0, available);
        }
    }

    /// <summary>Bir sivil polis ziyareti (docs/11 "Sivil polis"). Kılık ve işaretler sabit metin id.</summary>
    public readonly struct CopVisit
    {
        /// <summary>Kılık id'si (ör. <c>retired_uncle</c>). Yalnızca görünüş.</summary>
        public string DisguiseId { get; }

        /// <summary>Polisi ele veren işaretlerin id'leri (ör. <c>police_boots</c>).</summary>
        public IReadOnlyList<string> SignIds { get; }

        /// <summary>Kapı şifresini biliyor mu (şüphe ≥ 80'de %50).</summary>
        public bool KnowsPassword { get; }

        /// <summary>4. günün senaryolu ilk ziyareti mi (öğretici, 3 işaret).</summary>
        public bool Scripted { get; }

        /// <summary>Arkaya bakmak ister mi (gizli zil ve saklama telaşı, #164, öneri).</summary>
        public bool Inspects { get; }

        public CopVisit(string disguiseId, IReadOnlyList<string> signIds, bool knowsPassword, bool scripted, bool inspects = false)
        {
            Inspects = inspects;
            DisguiseId = disguiseId ?? string.Empty;
            SignIds = signIds ?? Array.Empty<string>();
            KnowsPassword = knowsPassword;
            Scripted = scripted;
        }
    }

    /// <summary>
    /// Günün sivil polis planı. Gün başında host yayınlar; müşteri akışı (Customers) polisleri bu listeden doğurur.
    /// </summary>
    public readonly struct CopVisitsPlanned : IGameEvent
    {
        public int DayNumber { get; }

        public IReadOnlyList<CopVisit> Visits { get; }

        public CopVisitsPlanned(int dayNumber, IReadOnlyList<CopVisit> visits)
        {
            DayNumber = DayRules.RequireDayNumber(dayNumber);
            Visits = visits ?? Array.Empty<CopVisit>();
        }
    }
}
