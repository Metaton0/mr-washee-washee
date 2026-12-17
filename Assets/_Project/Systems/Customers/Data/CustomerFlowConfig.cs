using MrWashee.DayCycle;
using MrWashee.Roles;
using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>
    /// Müşteri akışının mekan ve test ayarları. Sayılar burada (öneri değerler), kodda yok.
    /// <c>Assets &gt; Create &gt; MrWashee &gt; Customers &gt; Flow Config</c>.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Customers/Flow Config", fileName = "CustomerFlowConfig")]
    public sealed class CustomerFlowConfig : ScriptableObject
    {
        [SerializeField] private CustomerArrivalConfig _arrivals;

        [Tooltip("Oyuncu sayısı ölçeği (Roles). Müşteri akışı çarpanı (docs/10).")]
        [SerializeField] private PlayerScalingConfig _playerScaling;

        [Tooltip("Günlerin açık kalma süresi buradan okunur (DayCycle).")]
        [SerializeField] private DayDefinition[] _dayDefinitions = new DayDefinition[0];

        [Tooltip("Ağda doğan müşteri (NetworkObject + CustomerAgent).")]
        [SerializeField] private CustomerAgent _customerPrefab;

        [Header("Tezgah ve sıra (öneri)")]
        [Tooltip("Sıradaki iki müşteri arası (m). Sıra tezgahtan müşteri yönünün tersine uzar.")]
        [SerializeField, Min(0.3f)] private float _queueSpacing = 0.8f;

        [Tooltip("Kapı kendi işlerken (çamaşırhaneci yok / kapı sistemi yok) tezgahtaki müşteri kaç sn sonra geçer.")]
        [SerializeField, Min(0f)] private float _selfServeDelaySeconds = 3f;

        [Header("Hedefler (öneri; Machines/Tables sistemleri gelince onlardan gelir)")]
        [Tooltip("Kullanılan makine yeri sayısı (MachineSlot_1..N). docs/10: başlangıçta 3 makine.")]
        [SerializeField, Range(0, 6)] private int _machineSlots = 3;

        [Tooltip("Kullanılan masa sayısı (TableSlot_1..N). docs/10: 3. masa 1. gün sonunda alınır.")]
        [SerializeField, Range(0, 3)] private int _tables = 2;

        [Tooltip("Masa merkezine göre koltuk yerleri (masa başına koltuk = bu listenin boyu; docs/10: 4).")]
        [SerializeField] private Vector3[] _seatOffsets =
        {
            new Vector3(-1.3f, 0f, 0f), new Vector3(1.3f, 0f, 0f), new Vector3(0f, 0f, -1.3f), new Vector3(0f, 0f, 1.3f),
        };

        [Tooltip("Makine önünde durma mesafesi (m).")]
        [SerializeField, Min(0f)] private float _machineStandOff = 0.9f;
        [Tooltip("Israrcı perde geçidinin bu kadar önünde (çamaşırhane tarafında) oyalanır (m).")]
        [SerializeField, Min(0f)] private float _curtainStandOff = 1f;

        [Tooltip("Kapının dışında doğma / çıkış noktası, kapıdan sokağa doğru (m).")]
        [SerializeField, Min(0.5f)] private float _streetDistance = 3f;

        [Tooltip("Hedefe varmış sayılma mesafesi (m).")]
        [SerializeField, Min(0.05f)] private float _arriveDistance = 0.35f;

        [Header("Sepetli NPC (docs/11; öneri)")]
        [Tooltip("Sepetli, tezgahın sağında bu kadar yanda durur (m); sıraya girmez.")]
        [SerializeField] private float _carrierSideOffset = 0.9f;

        [Tooltip("Sepeti bıraktıktan sonra tezgahta bekleme (sn).")]
        [SerializeField, Min(0f)] private float _carrierWaitSeconds = 3f;

        [Tooltip("Sepetlinin greybox rengi.")]
        [SerializeField] private Color _carrierColor = new Color(0.55f, 0.35f, 0.75f);

        [Tooltip("Sepetlinin yürüme hızı (m/sn).")]
        [SerializeField, Min(0.1f)] private float _carrierWalkSpeed = 1.3f;

        [Tooltip("Sepeti bırakırken söylediği cümle (Customers tablosu).")]
        [SerializeField] private string _carrierLineKey = "basket.carrier.line1";

        [Header("Deneme (öneri; DayCycle ağa bağlanınca kalkar)")]
        [Tooltip("Editor'de, gün başlatan bir sistem yokken mekan açılınca test günü başlasın mı?")]
        [SerializeField] private bool _startTestDayInEditor = true;

        [SerializeField, Min(1)] private int _testDay = 1;

        [Tooltip("Test günü başlamadan önce bekleme (sn).")]
        [SerializeField, Min(0f)] private float _testDayDelaySeconds = 2f;

        [Tooltip("Müşteri mantığının zaman çarpanı (yalnızca deneme; 1 = gerçek süre).")]
        [SerializeField, Min(0.1f)] private float _testTimeScale = 1f;

        [Tooltip("Gün süresi (DayDefinition) bulunamazsa açık kalma süresi (sn). docs/10: 720.")]
        [SerializeField, Min(60f)] private float _fallbackOpenSeconds = 720f;

        public CustomerArrivalConfig Arrivals => _arrivals;

        public CustomerAgent CustomerPrefab => _customerPrefab;

        public PlayerScalingConfig PlayerScaling => _playerScaling;

        /// <summary>Günün açık kalma süresi: <see cref="DayDefinition"/>'dan, yoksa yedek değer.</summary>
        public float CurtainStandOff => _curtainStandOff;

        public float OpenSecondsFor(int dayNumber)
        {
            foreach (var day in _dayDefinitions)
            {
                if (day != null && day.DayNumber == dayNumber)
                {
                    return day.OpenDurationSeconds;
                }
            }

            return _fallbackOpenSeconds;
        }

        public float QueueSpacing => _queueSpacing;

        public float SelfServeDelaySeconds => _selfServeDelaySeconds;

        public int MachineSlots => _machineSlots;

        public int Tables => _tables;

        public Vector3[] SeatOffsets => _seatOffsets;

        public float MachineStandOff => _machineStandOff;

        public float StreetDistance => _streetDistance;

        public float ArriveDistance => _arriveDistance;

        public float CarrierSideOffset => _carrierSideOffset;

        public float CarrierWaitSeconds => _carrierWaitSeconds;

        public Color CarrierColor => _carrierColor;

        public float CarrierWalkSpeed => _carrierWalkSpeed;

        public string CarrierLineKey => _carrierLineKey;

        public bool StartTestDayInEditor => _startTestDayInEditor;

        public int TestDay => _testDay;

        public float TestDayDelaySeconds => _testDayDelaySeconds;

        public float TestTimeScale => _testTimeScale;

        public float FallbackOpenSeconds => _fallbackOpenSeconds;
    }
}
