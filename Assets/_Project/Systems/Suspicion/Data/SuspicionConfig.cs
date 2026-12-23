using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Suspicion
{
    /// <summary>
    /// Şüphe sayıları ([docs/10](../../../../../docs/10-denge.md#şüphe-suspicionconfig)). Başlangıç değerleri
    /// docs/10 tablosundan; denge ayarı burada yapılır, kodda sayı yoktur. Rüşvet ve sivil polis sıklığı
    /// kendi görevlerinde (#19) eklenir.
    /// </summary>
    [CreateAssetMenu(fileName = "SuspicionConfig", menuName = "MrWashee/Suspicion/Suspicion Config")]
    public sealed class SuspicionConfig : ScriptableObject
    {
        [Header("Görünürlük")]
        [Tooltip("Barın açıldığı gün (docs/10: 4. gün, onaylı). Öncesinde şüphe arkada sayılır.")]
        [Min(1)][SerializeField] private int _revealDay = 4;

        [Header("Artıranlar")]
        [Tooltip("Büyük arbede (çete kavgası).")]
        [Min(0f)][SerializeField] private float _majorBrawl = 25f;

        [Tooltip("Sivil polis gazinoya yönlendirildi (içeriyi gördü).")]
        [Min(0f)][SerializeField] private float _copLedIntoCasino = 20f;

        [Tooltip("Sivil polis kaba şekilde kovuldu / dışarı atıldı.")]
        [Min(0f)][SerializeField] private float _copThrownOut = 8f;

        [Tooltip("Polis 4 m içindeyken aklama yükü olan makine çalışıyor (polis başına yük başına bir kez).")]
        [Min(0f)][SerializeField] private float _launderingNearCop = 5f;

        [Tooltip("Eşik üstü aklama yükü.")]
        [Min(0f)][SerializeField] private float _launderingOverThreshold = 4f;

        [Tooltip("Şifresiz biri yanlışlıkla gazinoya alındı.")]
        [Min(0f)][SerializeField] private float _unauthorizedCasinoEntry = 3f;

        [Tooltip("Biri dışarı atıldı (sokakta olay).")]
        [Min(0f)][SerializeField] private float _thrownOut = 2f;

        [Tooltip("Haksız hile suçlaması (masum müşteri).")]
        [Min(0f)][SerializeField] private float _falseCheatAccusation = 2f;

        [Tooltip("Tuzak sepetteki işaretli para aklandı.")]
        [Min(0f)][SerializeField] private float _markedMoneyLaundered = 10f;

        [Tooltip("Tadilat: duvar yıkılıp oda açıldı (docs/26 §3, Faz 2 öneri).")]
        [Min(0f)][SerializeField] private float _renovation = 10f;

        [Header("Azaltanlar (pozitif yazılır, düşüş olarak uygulanır)")]
        [Tooltip("Her gece (gün başında).")]
        [Min(0f)][SerializeField] private float _nightlyDecay = 5f;

        [Tooltip("Sivil polis normal müşteri gibi ağırlanıp çamaşırı yıkandı.")]
        [Min(0f)][SerializeField] private float _copServedAsCustomer = 3f;

        [Header("Arkaya bakan polis (#164, öneri)")]
        [Tooltip("Açıkta gördüğü her şey için artış.")]
        [Min(0f)][SerializeField] private float _inspectionExposed = 4f;

        [Tooltip("Hiçbir şey bulamayınca azalma.")]
        [Min(0f)][SerializeField] private float _inspectionClean = 8f;

        [Tooltip("Şüphe durumuna göre (Sakin, Göz var, Takip, Sıcak, Dolu) günün ilk polisinin arkaya bakmak isteme olasılığı. " +
                 "İlk polis gününün senaryolu ziyareti her zaman ister.")]
        [SerializeField] private float[] _copInspectChance = { 0f, 0.35f, 0.6f, 0.8f, 1f };

        [Tooltip("Normal çamaşır müşterisi hizmet aldı.")]
        [Min(0f)][SerializeField] private float _laundryCustomerServed = 0.5f;

        [Tooltip("Normal müşteri düşüşünün günlük üst sınırı.")]
        [Min(0f)][SerializeField] private float _laundryCustomerDailyCap = 6f;

        [Header("Eşikler (docs/10)")]
        [Tooltip("Göz var: bu değerden itibaren.")]
        [Range(1f, 99f)][SerializeField] private float _watchedFrom = 20f;

        [Tooltip("Takip: bu değerden itibaren.")]
        [Range(1f, 99f)][SerializeField] private float _tailedFrom = 50f;

        [Tooltip("Sıcak: bu değerden itibaren. 100 = dolu.")]
        [Range(1f, 99f)][SerializeField] private float _hotFrom = 80f;

        /// <summary>Ayarları düz C# kurallarına çevirir (mantık Unity'siz test edilir).</summary>
        [Header("Rüşvet ve baskın (docs/10)")]
        [Tooltip("Taban rüşvet, ₺ (bribeBase). docs/10: 250.")]
        [Min(0)][SerializeField] private int _bribeBase = 250;

        [Tooltip("Fazlanın her puanı için ek rüşvet, ₺ (bribePerExcess). docs/10: 5.")]
        [Min(0)][SerializeField] private int _bribePerExcess = 5;

        [Tooltip("Fazla 0 ve şüphe bunun altındaysa rüşvet dönemi biter. docs/10: 80.")]
        [Range(1f, 100f)][SerializeField] private float _bribeEndsBelow = 80f;

        [Header("Sivil polis (docs/11)")]
        [Tooltip("Kılık id'leri (yalnızca görünüş). Her oyunda seed'le 'Kılık / oyun' kadarı seçilir.")]
        [SerializeField] private string[] _copDisguiseIds =
        {
            "retired_uncle", "student", "housewife", "courier", "suit_clerk", "tracksuit_youth",
        };

        [Tooltip("Polisi ele veren işaret id'leri (havuz). Her oyunda 'Geçerli işaret / oyun' kadarı seçilir.")]
        [SerializeField] private string[] _copSignIds =
        {
            "empty_bag", "clean_laundry", "police_boots", "radio_static",
            "curtain_glance", "too_many_questions", "unknown_price", "counter_peek",
        };

        [Min(1)][SerializeField] private int _copDisguisesPerRun = 3;
        [Min(1)][SerializeField] private int _copValidSignsPerRun = 5;
        [Min(1)][SerializeField] private int _copSignsPerCop = 2;

        [Tooltip("4. günün senaryolu ilk polisinin işaret sayısı (öğretici). docs/11: 3.")]
        [Min(1)][SerializeField] private int _copScriptedSigns = 3;

        [Tooltip("Günlük sivil polis (5 oyuncu), sırasıyla Sakin, Göz var, Takip, Sıcak, Dolu. docs/10: 0, 1, 2, 3, 3.")]
        [SerializeField] private int[] _copsPerLevel = { 0, 1, 2, 3, 3 };

        [Tooltip("Sıcak/Dolu durumda polisin şifreyi bilme olasılığı. docs/11: 0,5.")]
        [Range(0f, 1f)][SerializeField] private float _copPasswordChanceWhenHot = 0.5f;

        public int BribeBase => _bribeBase;

        public int BribePerExcess => _bribePerExcess;

        /// <summary>Rüşvet kuralları. <paramref name="baseMultiplier"/>: oyuncu sayısına göre taban çarpanı (Roles <c>PlayerScaling.ExtortionBase</c>).</summary>
        public BribeRules CreateBribeRules(float baseMultiplier = 1f) =>
            new BribeRules(_bribeBase, _bribePerExcess, _bribeEndsBelow, _revealDay, baseMultiplier);

        /// <summary>Sivil polis kuralları; ilk polis günü barın açıldığı gün.</summary>
        public CopRules CreateCopRules() =>
            new CopRules(_copDisguiseIds, _copSignIds, _copDisguisesPerRun, _copValidSignsPerRun, _copSignsPerCop,
                _copScriptedSigns, _copsPerLevel, _copPasswordChanceWhenHot, _revealDay, _copInspectChance);

        public SuspicionRules CreateRules()
        {
            var deltas = new float[System.Enum.GetValues(typeof(SuspicionIncidentKind)).Length];
            deltas[(int)SuspicionIncidentKind.CopLedIntoCasino] = _copLedIntoCasino;
            deltas[(int)SuspicionIncidentKind.CopThrownOut] = _copThrownOut;
            deltas[(int)SuspicionIncidentKind.LaunderingNearCop] = _launderingNearCop;
            deltas[(int)SuspicionIncidentKind.LaunderingOverThreshold] = _launderingOverThreshold;
            deltas[(int)SuspicionIncidentKind.UnauthorizedCasinoEntry] = _unauthorizedCasinoEntry;
            deltas[(int)SuspicionIncidentKind.FalseCheatAccusation] = _falseCheatAccusation;
            deltas[(int)SuspicionIncidentKind.MarkedMoneyLaundered] = _markedMoneyLaundered;
            deltas[(int)SuspicionIncidentKind.CopServedAsCustomer] = -_copServedAsCustomer;
            deltas[(int)SuspicionIncidentKind.LaundryCustomerServed] = -_laundryCustomerServed;
            deltas[(int)SuspicionIncidentKind.Renovation] = _renovation;
            deltas[(int)SuspicionIncidentKind.InspectionExposed] = _inspectionExposed;
            deltas[(int)SuspicionIncidentKind.InspectionClean] = -_inspectionClean;

            return new SuspicionRules(
                _revealDay,
                _majorBrawl,
                _thrownOut,
                _nightlyDecay,
                _laundryCustomerDailyCap,
                deltas,
                _watchedFrom,
                _tailedFrom,
                _hotFrom);
        }

        /// <summary>Yeni bir şüphe barı kurar. <paramref name="isAuthority"/>: yalnızca host true.</summary>
        public SuspicionMeter CreateMeter(EventBus bus, bool isAuthority) =>
            new SuspicionMeter(CreateRules(), bus, isAuthority);
    }
}
