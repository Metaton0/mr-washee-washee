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

        [Header("Azaltanlar (pozitif yazılır, düşüş olarak uygulanır)")]
        [Tooltip("Her gece (gün başında).")]
        [Min(0f)][SerializeField] private float _nightlyDecay = 5f;

        [Tooltip("Sivil polis normal müşteri gibi ağırlanıp çamaşırı yıkandı.")]
        [Min(0f)][SerializeField] private float _copServedAsCustomer = 3f;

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
