using MrWashee.DayCycle;
using MrWashee.Roles;
using System;
using MrWashee.Shared;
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
        /// <summary>Müşterinin kendi kendine söylediği cümleler.</summary>
        [Serializable]
        public struct MomentLines
        {
            public CustomerMoment Moment;

            [Tooltip("Customers tablosu; biri rastgele seçilir.")]
            public string[] Keys;
        }

        /// <summary>Bir rastgele olayın getirdiği müşteriler (docs/30).</summary>
        [Serializable]
        public struct EventGuests
        {
            [Tooltip("Gün olayının id'si (Shared.RandomEventIds).")]
            public string EventId;

            public CustomerTypeDefinition Type;

            [Tooltip("5 oyuncudaki sayı.")]
            [Min(1)] public int Count;

            [Tooltip("İlk ve son gelenin arası (sn).")]
            [Min(0f)] public float Seconds;

            [Tooltip("Sayı oyuncu sayısıyla ölçeklensin mi (ünlü hep tektir).")]
            public bool Scaled;
        }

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

        [Tooltip("Sıra bu kadar kişide bir yanında geri kıvrılır (düz uzarsa makinelere girer) ve satırlar arası (m).")]
        [SerializeField, Min(1)] private int _queueRow = 6;

        [SerializeField, Min(0.3f)] private float _queueRowGap = 0.85f;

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

        [Tooltip("Makinenin merkezine göre: müşterinin durduğu yer ve makinenin ön yüzü (m). Aradaki fark kol mesafesidir.")]
        [SerializeField, Min(0f)] private float _machineStandOff = 0.84f;

        [SerializeField, Min(0f)] private float _machineFrontOffset = 0.4f;

        [Tooltip("Israrcı perde geçidinin bu kadar önünde (çamaşırhane tarafında) oyalanır (m).")]
        [SerializeField, Min(0f)] private float _curtainStandOff = 1f;

        [Tooltip("Kapının dışında doğma / çıkış noktası, kapıdan sokağa doğru (m).")]
        [SerializeField, Min(0.5f)] private float _streetDistance = 3f;

        [Tooltip("Hedefe varmış sayılma mesafesi (m).")]
        [SerializeField, Min(0.05f)] private float _arriveDistance = 0.35f;

        [Header("Sepetli NPC (docs/11; öneri)")]
        [Tooltip("Sepetli, tezgahın sağında (eksi: solunda) bu kadar yanda durur (m); sıraya girmez.")]
        [SerializeField] private float _carrierSideOffset = -1.1f;

        [Tooltip("Sepeti koyduğu yer: durduğu yerden öne, zeminden yukarı (m).")]
        [SerializeField] private Vector2 _carrierBasketReach = new Vector2(0.7f, 1.11f);

        [Tooltip("Sepeti bıraktıktan sonra tezgahta bekleme (sn).")]
        [SerializeField, Min(0f)] private float _carrierWaitSeconds = 3f;

        [Tooltip("Sepetlinin greybox rengi.")]
        [SerializeField] private Color _carrierColor = new Color(0.55f, 0.35f, 0.75f);

        [Tooltip("Sepetlinin yürüme hızı (m/sn).")]
        [SerializeField, Min(0.1f)] private float _carrierWalkSpeed = 1.3f;

        [Tooltip("Sepeti bırakırken söylediği cümle (Customers tablosu).")]
        [SerializeField] private string _carrierLineKey = "basket.carrier.line1";

        [Header("Karşılama süresi (docs/10, öneri)")]
        [Tooltip("Tezgahtaki müşteride seçenek çarkının bir turu (sn). 0 = süre yok.")]
        [SerializeField, Min(0f)] private float _greetSeconds = 8f;

        [Tooltip("Aynı süre, çamaşırhaneci için (sn).")]
        [SerializeField, Min(0f)] private float _greetSecondsLaundromat = 12f;

        [Tooltip("Tur seçim yapılmadan dolunca müşterinin mutluluk kaybı.")]
        [SerializeField, Range(0f, 100f)] private float _greetMissMoodLoss = 3f;

        [Header("Hile suçlaması (docs/11)")]
        [Tooltip("Masum biri hileci diye suçlanınca aynı masadakilerin mutluluk kaybı.")]
        [SerializeField, Range(0f, 100f)] private float _falseAccusationMoodLoss = 10f;

        [Header("Alışkanlıklar (öneri, oyun testi)")]
        [SerializeField] private CustomerHabits _habits;

        [Tooltip("Yanlışlıkla giren müşteri perdenin bu kadar arkasında durur (m).")]
        [SerializeField, Min(0f)] private float _exploreDepth = 1.6f;

        [Tooltip("Makinesinin önünde yere oturan, ayakları makineye girmesin diye bu kadar geride oturur (m).")]
        [SerializeField, Min(0f)] private float _floorSitBack = 0.45f;

        [Tooltip("Tezgahtaki müşteri, bu kadar yakınındaki oyuncuya döner (m). 0 = hep tezgaha bakar.")]
        [SerializeField, Min(0f)] private float _facePlayerDistance = 2.6f;

        [Tooltip("Kendi kendine söylediği cümleler ve ekranda kalma süresi (sn).")]
        [SerializeField] private MomentLines[] _momentLines = Array.Empty<MomentLines>();

        [SerializeField, Min(0.5f)] private float _momentSeconds = 4f;

        [Header("Konuşma (öneri, #191)")]
        [Tooltip("E ile müşteriyle konuşma. Boşsa konuşulmaz.")]
        [SerializeField] private SmallTalkConfig _smallTalk;

        [Header("Rastgele olaylar (docs/30; öneri)")]
        [Tooltip("Olay gelince kapıya kimler, kaç kişi ve ne kadar süreye yayılarak gelir.")]
        [SerializeField] private EventGuests[] _eventGuests = Array.Empty<EventGuests>();

        [Tooltip("Elektrik yokken söylenenler (Customers tablosu).")]
        [SerializeField] private string[] _darkLines = Array.Empty<string>();

        [Tooltip("Karanlıkta her bu kadar saniyede (x) herkesin keyfi bu kadar (y) düşer.")]
        [SerializeField] private Vector2 _darkMoodLoss = new Vector2(10f, 3f);

        [Tooltip("Işık gidince söylenen müşterilerin oranı.")]
        [SerializeField, Range(0f, 1f)] private float _darkSpeakers = 0.6f;

        [Header("Sivil polis (docs/11; öneri)")]
        [Tooltip("Polisin müşteri tipi (id: cop). Doğru yeri makine: çamaşırını yıkatıp gider.")]
        [SerializeField] private CustomerTypeDefinition _copType;

        [Tooltip("Polisler günün açık süresinin bu oranları arasına eşit aralıkla dağılır.")]
        [SerializeField] private Vector2 _copArrivalWindow = new Vector2(0.15f, 0.7f);

        [Tooltip("Kılık id'si → greybox renk (kılık yalnızca görünüş).")]
        [SerializeField] private DisguiseColor[] _disguises =
        {
            new DisguiseColor("retired_uncle", new Color(0.55f, 0.5f, 0.4f)),
            new DisguiseColor("student", new Color(0.3f, 0.65f, 0.45f)),
            new DisguiseColor("housewife", new Color(0.85f, 0.55f, 0.6f)),
            new DisguiseColor("courier", new Color(0.95f, 0.6f, 0.15f)),
            new DisguiseColor("suit_clerk", new Color(0.25f, 0.27f, 0.35f)),
            new DisguiseColor("tracksuit_youth", new Color(0.2f, 0.35f, 0.8f)),
        };

        [Tooltip("Perdeye bakış: kaç sn'de bir, kaç sn sürer.")]
        [SerializeField] private Vector2 _copGlance = new Vector2(7f, 2.5f);

        [Tooltip("Tezgah altına bakış: kaç sn'de bir, kaç sn sürer.")]
        [SerializeField] private Vector2 _copPeek = new Vector2(8f, 2.5f);

        [Tooltip("Polisin tezgahta söylediği işaret cümlesi ne kadar görünür (sn).")]
        [SerializeField, Min(0f)] private float _copLineSeconds = 6f;

        [Tooltip("Fazla soru / fiyatı bilmemek cümleleri (Customers tablosu).")]
        [SerializeField] private string _copQuestionsLine = "cop.sign.questions";

        [SerializeField] private string _copPriceLine = "cop.sign.price";

        [Tooltip("Editor'de bu gün polis planı gelmezse bir deneme polisi gelir (0 = kapalı). Suspicion'ın planı bağlanınca gerek kalmaz.")]
        [SerializeField, Min(0)] private int _testCopDay = 4;

        [Tooltip("Deneme polisinin kılığı ve işaretleri (4. gün senaryosu gibi 3 işaret).")]
        [SerializeField] private string _testCopDisguise = "retired_uncle";

        [SerializeField] private string[] _testCopSigns = { "police_boots", "curtain_glance", "too_many_questions" };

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

        public float GreetMissMoodLoss => _greetMissMoodLoss;

        /// <summary>Bu roldeki oyuncu karşılama seçeneklerini kaç saniye görür.</summary>
        public float GreetSecondsFor(RoleId role) => role == RoleId.Laundromat ? _greetSecondsLaundromat : _greetSeconds;

        public float FalseAccusationMoodLoss => _falseAccusationMoodLoss;

        public CustomerHabits Habits => _habits;

        public float ExploreDepth => _exploreDepth;

        public float FloorSitBack => _floorSitBack;

        public float FacePlayerDistance => _facePlayerDistance;

        public float MomentSeconds => _momentSeconds;

        public string[] LinesFor(CustomerMoment moment)
        {
            foreach (var row in _momentLines)
            {
                if (row.Moment == moment)
                {
                    return row.Keys ?? Array.Empty<string>();
                }
            }

            return Array.Empty<string>();
        }

        public SmallTalkConfig SmallTalk => _smallTalk;

        public EventGuests[] Guests => _eventGuests;

        public string[] DarkLines => _darkLines;

        public float DarkMoodSeconds => _darkMoodLoss.x;

        public float DarkMoodLoss => _darkMoodLoss.y;

        public float DarkSpeakers => _darkSpeakers;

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

        public int QueueRow => _queueRow;

        public float QueueRowGap => _queueRowGap;

        public float SelfServeDelaySeconds => _selfServeDelaySeconds;

        public int MachineSlots => _machineSlots;

        public int Tables => _tables;

        public Vector3[] SeatOffsets => _seatOffsets;

        public float MachineStandOff => _machineStandOff;

        public float MachineFrontOffset => _machineFrontOffset;

        public float StreetDistance => _streetDistance;

        public float ArriveDistance => _arriveDistance;

        public float CarrierSideOffset => _carrierSideOffset;

        public Vector2 CarrierBasketReach => _carrierBasketReach;

        public float CarrierWaitSeconds => _carrierWaitSeconds;

        public Color CarrierColor => _carrierColor;

        public float CarrierWalkSpeed => _carrierWalkSpeed;

        public string CarrierLineKey => _carrierLineKey;

        public CustomerTypeDefinition CopType => _copType;

        public Vector2 CopArrivalWindow => _copArrivalWindow;

        public float CopGlanceInterval => _copGlance.x;

        public float CopGlanceSeconds => _copGlance.y;

        public float CopPeekInterval => _copPeek.x;

        public float CopPeekSeconds => _copPeek.y;

        public float CopLineSeconds => _copLineSeconds;

        public string CopQuestionsLine => _copQuestionsLine;

        public string CopPriceLine => _copPriceLine;

        public int TestCopDay => _testCopDay;

        public string TestCopDisguise => _testCopDisguise;

        public string[] TestCopSigns => _testCopSigns;

        /// <summary>Kılığın greybox rengi; bilinmeyen kılıkta <paramref name="fallback"/>.</summary>
        public Color DisguiseColorFor(string disguiseId, Color fallback)
        {
            foreach (var d in _disguises)
            {
                if (string.Equals(d.Id, disguiseId, StringComparison.Ordinal))
                {
                    return d.Color;
                }
            }

            return fallback;
        }

        public bool StartTestDayInEditor => _startTestDayInEditor;

        public int TestDay => _testDay;

        public float TestDayDelaySeconds => _testDayDelaySeconds;

        public float TestTimeScale => _testTimeScale;

        public float FallbackOpenSeconds => _fallbackOpenSeconds;
    }

    [Serializable]
    public struct DisguiseColor
    {
        public string Id;
        public Color Color;

        public DisguiseColor(string id, Color color)
        {
            Id = id;
            Color = color;
        }
    }
}
