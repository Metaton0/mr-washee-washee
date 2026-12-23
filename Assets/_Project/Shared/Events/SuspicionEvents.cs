using System;

namespace MrWashee.Shared
{
    /// <summary>Kavganın büyüklüğü (<see cref="BrawlHappened"/>, [docs/13](../../../../docs/13-kavga-fizik.md)).</summary>
    public enum BrawlScale
    {
        /// <summary>Tek tük itişme (dövüş, dışarı atma).</summary>
        Small = 0,

        /// <summary>Büyük arbede (ör. çete kavgası). Şüpheyi artırır ([docs/10](../../../../docs/10-denge.md#şüphe-suspicionconfig)).</summary>
        Major = 1,
    }

    /// <summary>
    /// Bir kavga oldu. Yayıncı: <c>Fighting</c> / <c>Gang</c> (yalnızca host). Kavga sistemi şüpheyi doğrudan
    /// değiştirmez, bu olayı yayar; <c>Suspicion</c> dinler ([docs/08](../../../../docs/08-teknik-mimari.md#temel-ilkeler-öneri)).
    /// </summary>
    public readonly struct BrawlHappened : IGameEvent
    {
        public BrawlScale Scale { get; }

        /// <summary>Kavganın yeri (sabit metin id, ör. <c>casino</c>); bilinmiyorsa boş.</summary>
        public string LocationId { get; }

        public BrawlHappened(BrawlScale scale, string locationId)
        {
            Scale = scale;
            LocationId = locationId ?? string.Empty;
        }
    }

    /// <summary>
    /// Biri mekandan dışarı atıldı (sokakta olay). Yayıncı: <c>Fighting</c> (yalnızca host).
    /// </summary>
    public readonly struct ThrownOut : IGameEvent
    {
        /// <summary>Atılan NPC'nin kimliği; bilinmiyorsa boş.</summary>
        public string NpcId { get; }

        public ThrownOut(string npcId)
        {
            NpcId = npcId ?? string.Empty;
        }
    }

    /// <summary>
    /// Şüpheyi etkileyen, kavga dışındaki olay türleri ([docs/10](../../../../docs/10-denge.md#şüphe-suspicionconfig)
    /// tablosu). Miktarlar <c>SuspicionConfig</c>'te; burada yalnızca tür var. Sayısal değerler sabittir, değiştirilmez.
    /// </summary>
    public enum SuspicionIncidentKind
    {
        /// <summary>Sivil polis gazinoya yönlendirildi (içeriyi gördü).</summary>
        CopLedIntoCasino = 0,

        /// <summary>Sivil polis kaba şekilde kovuldu / dışarı atıldı.</summary>
        CopThrownOut = 1,

        /// <summary>Polis 4 m içindeyken aklama yükü olan makine çalışıyor (polis başına yük başına bir kez; tekrarı yayıncı önler).</summary>
        LaunderingNearCop = 2,

        /// <summary>Eşik üstü aklama yükü.</summary>
        LaunderingOverThreshold = 3,

        /// <summary>Şifresiz biri yanlışlıkla gazinoya alındı.</summary>
        UnauthorizedCasinoEntry = 4,

        /// <summary>Haksız hile suçlaması (masum müşteri).</summary>
        FalseCheatAccusation = 5,

        /// <summary>Tuzak sepetteki işaretli para aklandı.</summary>
        MarkedMoneyLaundered = 6,

        /// <summary>Sivil polis normal müşteri gibi ağırlanıp çamaşırı yıkandı (azaltır).</summary>
        CopServedAsCustomer = 7,

        /// <summary>Normal çamaşır müşterisi hizmet aldı (azaltır, günlük sınırlı).</summary>
        LaundryCustomerServed = 8,

        /// <summary>Tadilat: duvar yıkılıp oda açıldı (inşaat gürültüsü, docs/26 §3, Faz 2 öneri).</summary>
        Renovation = 9,

        /// <summary>Arkaya bakan polis açıkta bir şey gördü (örtülmemiş masa, bar, para, dolap; her biri ayrı; #164, öneri).</summary>
        InspectionExposed = 10,

        /// <summary>Arkaya bakan polis hiçbir şey bulamadı, utanıp gitti (azaltır; #164, öneri).</summary>
        InspectionClean = 11,
    }

    /// <summary>
    /// Şüpheyi etkileyen bir olay oldu. Yayıncı: olayı gören sistem (<c>Police</c>, <c>Laundry</c>, <c>Cheating</c>,
    /// <c>Door</c>…; yalnızca host). <c>Suspicion</c> dinler ve miktarı kendi ayarından okur.
    /// </summary>
    public readonly struct SuspicionIncident : IGameEvent
    {
        public SuspicionIncidentKind Kind { get; }

        public SuspicionIncident(SuspicionIncidentKind kind)
        {
            Kind = kind;
        }
    }

    /// <summary>
    /// Şüphe değişti. Yayıncı: <c>Suspicion</c> (host değiştirir; istemciler senkronla alır).
    /// </summary>
    public readonly struct SuspicionChanged : IGameEvent
    {
        /// <summary>Bar değeri, 0-100.</summary>
        public float Value { get; }

        /// <summary>Bar doluyken biriken fazla (rüşvet bunun üzerinden hesaplanır). 0 ya da pozitif.</summary>
        public float Excess { get; }

        /// <summary>Bar oyunculara görünüyor mu (4. günden itibaren).</summary>
        public bool IsRevealed { get; }

        /// <exception cref="ArgumentOutOfRangeException">Değer 0-100 dışında ya da fazla negatifse.</exception>
        public SuspicionChanged(float value, float excess, bool isRevealed)
        {
            if (value < 0f || value > 100f)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Şüphe 0-100 arasında olmalı.");
            }

            if (excess < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(excess), "Fazla negatif olamaz.");
            }

            Value = value;
            Excess = excess;
            IsRevealed = isRevealed;
        }
    }
}
