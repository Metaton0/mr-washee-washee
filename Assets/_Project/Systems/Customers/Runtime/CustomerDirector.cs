using System;
using System.Collections.Generic;
using FishNet;
using FishNet.Managing;
using MrWashee.Characters;
using MrWashee.Shared;
using MrWashee.Venue;
using UnityEngine;
using UnityEngine.AI;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

namespace MrWashee.Customers
{
    /// <summary>
    /// Müşteri akışını sahneye bağlar (yalnızca host): gün başlayınca planı üretir, müşteriyi kapıda doğurur,
    /// NavMesh'le yürütür, çıkışta kaldırır. Mantık <see cref="CustomerFlow"/>'da. <c>Venue</c> sahnesinde durur.
    /// </summary>
    public sealed class CustomerDirector : MonoBehaviour, INavigationRebuild
    {
        private const string SeedSystemId = "Customers";

        [SerializeField] private CustomerFlowConfig _config;

        [Tooltip("NavMesh kurulacak alan (dünya). Varsayılan: çamaşırhane + sokak + gazino odası.")]
        [SerializeField] private Bounds _navigationBounds = new Bounds(new Vector3(0f, 1.5f, 7f), new Vector3(30f, 8f, 30f));

        [SerializeField, Min(0.1f)] private float _agentRadius = 0.3f;

        private readonly Dictionary<int, CustomerAgent> _agents = new Dictionary<int, CustomerAgent>();
        private readonly Dictionary<int, CustomerTarget> _sentTargets = new Dictionary<int, CustomerTarget>();
        private readonly Dictionary<string, CustomerTypeDefinition> _types = new Dictionary<string, CustomerTypeDefinition>();
        private NetworkManager _manager;
        private EventBus _bus;
        private IDisposable _dayStarted;
        private IDisposable _dayEnded;
        private IDisposable _dayEvent;
        private BasketCarriers _carriers;
        private CopVisits _cops;
        private int _copPlanDay;
        private IReadOnlyList<CopVisitSpec> _copPlan;
        private float _testCopTimer = -1f;
        private readonly Dictionary<int, CopBehaviour> _copBehaviour = new Dictionary<int, CopBehaviour>();

        /// <summary>Polisin işaret davranışının zamanlayıcıları (host).</summary>
        private sealed class CopBehaviour
        {
            public float GlanceTimer;
            public float PeekTimer;
            public float LineTimer = -1f;
            public bool Spoke;
        }
        private readonly List<Customer> _arrivalChecks = new List<Customer>();
        private readonly List<BasketCarriers.Carrier> _carrierChecks = new List<BasketCarriers.Carrier>();
        private readonly Dictionary<int, CustomerAgent> _carrierAgents = new Dictionary<int, CustomerAgent>();

        /// <summary>Sepetlilerin müşteri numaraları buradan başlar (akıştakilerle çakışmaz).</summary>
        private const int CarrierFirstId = 100000;
        private IDisposable _drinkServed;
        private IDisposable _alarmStarted;
        private IDisposable _alarmEnded;
        private IDisposable _powerChanged;
        private bool _dark;
        private float _darkTimer;
        private IDisposable _propBroken;
        private CustomerFlow _flow;
        private CustomerSpots _spots;
        private NavMeshDataInstance _navMesh;
        private RunSeed _seed;
        private IRoleService _roles;
        private readonly SmallTalk _talk = new SmallTalk();
        private readonly System.Random _talkRandom = new System.Random();
        private readonly List<int> _talkEnded = new List<int>();
        private float _testDayTimer = -1f;
        private bool _externalBus;
        private Pose _door;
        private Pose _curtain = new Pose(new Vector3(0f, 0f, 1000f), Quaternion.identity);

        /// <summary>Kapı sistemi (#12) buradan yönlendirir. Host hazır olana kadar <c>null</c>.</summary>
        public ICustomerDesk Desk => _flow;

        private IVenueMoodBonus _moodBonus;
        private Transform _extraTable;
        private IInspectionSite _inspectionSite;
        private InspectionTour _tour;
        private bool _alarm;

        /// <summary>Host: arkaya bakan polisin gezeceği yer (Alarm). Bağlanmazsa polisler sıradan ziyaret yapar.</summary>
        public void UseInspection(IInspectionSite site)
        {
            _inspectionSite = site;
            CreateTour();
        }

        private void CreateTour()
        {
            _tour = null;
            if (_flow == null || _inspectionSite == null)
            {
                return;
            }

            _tour = new InspectionTour(_flow, _inspectionSite);
            _tour.Said += OnInspectorSaid;
            _spots.InspectorSide = -_config.CarrierSideOffset;
            _spots.InspectionPoint = _inspectionSite.PointAt;
        }

        private void OnInspectorSaid(int customerId, string line)
        {
            if (_agents.TryGetValue(customerId, out var agent) && agent != null)
            {
                agent.Say(line);
            }

            if (_copBehaviour.TryGetValue(customerId, out var cop))
            {
                cop.LineTimer = -1f; // İşaret cümlesinin sayacı bu balonu kapatmasın.
            }
        }

        /// <summary>Alarm: masadakiler numarasına göre donar, masanın altına girer ya da çamaşır katlar.</summary>
        private void DriveInspection(float deltaTime)
        {
            _flow.CasinoPaused = _alarm;
            foreach (var customer in _flow.Customers)
            {
                if (_agents.TryGetValue(customer.Id, out var agent) && agent != null)
                {
                    agent.SetPanic(_alarm && agent.IsSeated ? PanicActs.For(customer.Id) : PanicAct.None);
                }
            }

            if (_tour == null)
            {
                return;
            }

            _tour.Tick(deltaTime);
            if (_tour.TryGetLook(out var inspector, out var point) && _agents.TryGetValue(inspector, out var cop) && cop != null && !cop.Suspended)
            {
                var look = _inspectionSite.FocusAt(point) - cop.transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.01f)
                {
                    cop.transform.rotation = Quaternion.RotateTowards(cop.transform.rotation, Quaternion.LookRotation(look), 360f * deltaTime);
                }
            }
        }

        private void OnAlarmEnded(AlarmEnded e)
        {
            _alarm = false;
            _flow?.LowerCasinoMood(e.MoodLoss);
        }

        /// <summary>Host: yeni müşterinin baz mutluluk artışı (yerleştirilmiş dekor, Upgrades). Oturum bağlar.</summary>
        public void UseMoodBonus(IVenueMoodBonus bonus) => _moodBonus = bonus;

        /// <summary>Müşteri olaylarının yayınlandığı olay yolu.</summary>
        public EventBus Bus => _bus;

        public CustomerFlow Flow => _flow;

        /// <summary>Kavga: sersem müşteri kapıdan atıldı (yalnızca host).</summary>
        public bool ThrowOut(int customerId) => _flow != null && _flow.ThrowOut(customerId);

        /// <summary>Kavga: müşteri dövüldü (yalnızca host). Sıradan müşteri küsüp çıkar, ısrarcı geri gelir.</summary>
        public bool ReportAssaulted(int customerId) => _flow != null && _flow.ReportAssaulted(customerId);

        /// <summary>Kapının konumu ve içeri bakan yönü (dışarı atma bölgesi için). Akış kurulmadıysa false.</summary>
        public bool TryGetDoor(out Pose door)
        {
            door = _door;
            return _flow != null;
        }

        /// <summary>Perde geçidi (ileri yönü gazinoya bakar). Kavganın nerede olduğunu ayırmak için.</summary>
        public Pose Curtain => _curtain;

        /// <summary>
        /// Oyunun olay yoluna bağlan: <c>DayStarted</c>/<c>DayEnded</c> dinlenir, müşteri olayları oraya yayınlanır.
        /// &gt; Öneri: ortak olay yolunu veren sistem (DayCycle ağ bağlaması) gelince o çağırır; o zamana kadar
        /// director kendi yolunu kullanır ve Editor'de test günü başlatır.
        /// </summary>
        private ILaundryMachines _laundryMachines;
        private readonly Dictionary<int, float> _tableLines = new Dictionary<int, float>();
        private readonly Dictionary<int, float> _tableLineEnds = new Dictionary<int, float>();

        public void Bind(EventBus bus, RunSeed? seed = null)
        {
            if (bus == null || bus == _bus)
            {
                return;
            }

            Unbind();
            _flow?.EndDay();
            _externalBus = true;
            _bus = bus;
            _seed = seed ?? _seed;
            _dayStarted = _bus.Subscribe<DayStarted>(e => StartDay(e.DayNumber));
            _dayEnded = _bus.Subscribe<DayEnded>(_ => EndDay());
            _dayEvent = _bus.Subscribe<DayEventTriggered>(OnDayEvent);
            _drinkServed = _bus.Subscribe<DrinkServed>(OnDrinkServed);
            _alarmStarted = _bus.Subscribe<AlarmStarted>(_ => _alarm = true);
            _alarmEnded = _bus.Subscribe<AlarmEnded>(OnAlarmEnded);
            _powerChanged = _bus.Subscribe<PowerChanged>(OnPowerChanged);
            _propBroken = _bus.Subscribe<PropBroken>(OnPropBroken);
            _testDayTimer = -1f;
            _flow = null; // Yeni yol: akış bir sonraki karede bu yolla kurulur.
        }

        /// <summary>
        /// Host: makinelerin durumu (Machines). Bağlanınca dolu, bozuk ya da tamirdeki makineye müşteri gönderilmez.
        /// Oturum bağlayıcısı çağırır.
        /// </summary>
        public void UseMachines(ILaundryMachines machines) => _laundryMachines = machines;

        public void StartDay(int dayNumber)
        {
            if (_flow == null || _config == null || _config.Arrivals == null)
            {
                return;
            }

            var scaling = _config.PlayerScaling != null ? _config.PlayerScaling.For(PlayerCount()).CustomerFlow : 1f;
            var open = _config.OpenSecondsFor(dayNumber);
            var random = _seed.CreateRandom(SeedSystemId + "/day" + dayNumber);
            var plan = ArrivalPlanner.Build(_config.Arrivals.CountsFor(dayNumber), scaling,
                _config.Arrivals.FirstArrivalSeconds, open * _config.Arrivals.LastArrivalFraction, random);
            _spots.ResetFurniture();
            _flow.StartDay(dayNumber, plan);
            _cops?.EndDay();
            if (_copPlan != null && _copPlanDay == dayNumber)
            {
                ApplyCopPlan();
            }

#if UNITY_EDITOR
            _testCopTimer = _config.TestCopDay == dayNumber && _copPlanDay != dayNumber ? 1f : -1f;
#endif
            Debug.Log($"[CustomerDirector] {dayNumber}. gün: {plan.Count} müşteri planlandı (akış ×{scaling:0.##}, {PlayerCount()} oyuncu).", this);
        }

        public void EndDay()
        {
            _tour?.Stop();
            _alarm = false;
            _dark = false;
            _flow?.EndDay();
            _carriers?.EndDay();
            _cops?.EndDay();
            _copBehaviour.Clear();
            _copPlan = null;
            _testCopTimer = -1f;
        }

        /// <summary>
        /// Host: günün sivil polisleri (Suspicion'ın polis planından; docs/11). Gün başlamadan gelirse gün başında
        /// uygulanır. Polisler günün açık süresinin <c>CopArrivalWindow</c> aralığına eşit dağılır.
        /// </summary>
        public void PlanCops(int dayNumber, IReadOnlyList<CopVisitSpec> visits)
        {
            if (_flow != null && _cops != null && _flow.DayRunning && _flow.DayNumber == dayNumber && _copPlanDay == dayNumber && _copPlan == null)
            {
                // Günün planı uygulanmıştı: bu, gün içinde gelen plan dışı ziyaret (rastgele olay, docs/30).
                _flow.AddArrivals(_cops.AddNow(visits, _flow.Elapsed));
                return;
            }

            _copPlanDay = dayNumber;
            _copPlan = visits ?? Array.Empty<CopVisitSpec>();
            _testCopTimer = -1f;
            if (_flow != null && _flow.DayRunning && _flow.DayNumber == dayNumber)
            {
                ApplyCopPlan();
            }
        }

        private void ApplyCopPlan()
        {
            if (_cops == null || _copPlan == null || _copPlan.Count == 0)
            {
                _copPlan = null;
                return;
            }

            var open = _config.OpenSecondsFor(_copPlanDay);
            var window = _config.CopArrivalWindow;
            var first = Mathf.Max(_flow.Elapsed, open * window.x);
            _flow.AddArrivals(_cops.Plan(_copPlan, first, Mathf.Max(first, open * window.y)));
            Debug.Log($"[CustomerDirector] {_copPlanDay}. gün: {_copPlan.Count} sivil polis planlandı.", this);
            _copPlan = null;
        }

        /// <summary>Editor: polis planı gelmediyse deneme polisi (4. gün senaryosu gibi).</summary>
        private void TickTestCop()
        {
            if (_testCopTimer < 0f)
            {
                return;
            }

            _testCopTimer -= Time.deltaTime;
            if (_testCopTimer < 0f && _flow.DayRunning)
            {
                Debug.Log("[CustomerDirector] Polis planı gelmedi; deneme polisi geliyor.", this);
                PlanCops(_flow.DayNumber, new[] { new CopVisitSpec(_config.TestCopDisguise, _config.TestCopSigns, false) });
            }
        }

        private void OnDrinkServed(DrinkServed e)
        {
            if (_flow != null && _flow.ApplyDrink(e.CustomerId, e.MoodGain, e.PlayTimeBonus) &&
                _agents.TryGetValue(e.CustomerId, out var agent) && agent != null)
            {
                agent.SetDrinks(e.DrinkNumber);
            }
        }

        private void Awake()
        {
            _seed = RunSeed.CreateNew();
            _bus = new EventBus();
            _dayStarted = _bus.Subscribe<DayStarted>(e => StartDay(e.DayNumber));
            _dayEnded = _bus.Subscribe<DayEnded>(_ => EndDay());
            _dayEvent = _bus.Subscribe<DayEventTriggered>(OnDayEvent);
            _drinkServed = _bus.Subscribe<DrinkServed>(OnDrinkServed);
        }

        /// <summary>
        /// Mekanın şekli değişti (ör. duvar yıkıldı, #143): NavMesh'i aynı sınırla yeniden kurar. Yolda olan müşteri yeni yüzeye oturur.
        /// </summary>
        public bool RebuildNavigation()
        {
            var built = RuntimeNavMesh.Build(_navigationBounds, _agentRadius, ref _navMesh);
            if (!built)
            {
                Debug.LogWarning("[CustomerDirector] NavMesh yeniden kurulamadı.", this);
            }

            return built;
        }

        private void OnDestroy()
        {
            Unbind();
            _cops?.Dispose();
            if (_navMesh.valid)
            {
                _navMesh.Remove();
            }
        }

        private void Unbind()
        {
            _dayStarted?.Dispose();
            _dayEnded?.Dispose();
            _dayEvent?.Dispose();
            _drinkServed?.Dispose();
            _alarmStarted?.Dispose();
            _alarmEnded?.Dispose();
            _powerChanged?.Dispose();
            _propBroken?.Dispose();
            _propBroken = null;
            _alarmStarted = null;
            _alarmEnded = null;
            _powerChanged = null;
            _drinkServed = null;
            _dayStarted = null;
            _dayEnded = null;
            _dayEvent = null;
        }

        private void Update()
        {
            _manager = _manager != null ? _manager : InstanceFinder.NetworkManager;
            if (_manager == null || !_manager.IsServerStarted || _config == null)
            {
                return;
            }

            if (_flow == null && !TryCreateFlow())
            {
                return; // Alt sahneler henüz yüklenmedi.
            }

            if (_extraTable != null && _moodBonus is IUpgradeState upgrades && upgrades.Owns(UpgradeIds.CasinoTable3))
            {
                _spots.AddTable(_extraTable.position, _config.SeatOffsets);
                _flow.ExpandSeats(_spots.SeatCount);
                _extraTable = null;
            }

            TickTestDay();
            TickTestCop();
            var deltaTime = Time.deltaTime * _config.TestTimeScale;
            _flow.Tick(deltaTime, SelfService());
            DriveAgents(Time.deltaTime);
            _carriers.Tick(deltaTime);
            DriveCarriers(Time.deltaTime);
            DriveCops(deltaTime);
            DriveInspection(deltaTime);
            DriveTableLines(deltaTime);
            DriveTalk(deltaTime);
            DriveDark(deltaTime);
        }

        private bool TryCreateFlow()
        {
            var laundromat = FindAnchors(VenueAnchors.CounterCustomer);
            var backRoom = FindAnchors(VenueAnchors.Numbered(VenueAnchors.TableSlotPrefix, 1));
            if (laundromat == null || backRoom == null)
            {
                return false;
            }

            var door = laundromat.Find(VenueAnchors.EntranceDoor);
            _door = ToPose(door);
            var counter = laundromat.Find(VenueAnchors.CounterCustomer);
            _spots = new CustomerSpots(ToPose(counter), _config.QueueSpacing, ToPose(door), _config.StreetDistance,
                _config.QueueRow, _config.QueueRowGap);
            for (var i = 1; i <= _config.MachineSlots; i++)
            {
                var slot = laundromat.Find(VenueAnchors.Numbered(VenueAnchors.MachineSlotPrefix, i));
                if (slot != null)
                {
                    _spots.AddMachine(ToPose(slot), _config.MachineStandOff, _config.MachineFrontOffset);
                }
            }

            for (var i = 1; i <= _config.Tables; i++)
            {
                var table = backRoom.Find(VenueAnchors.Numbered(VenueAnchors.TableSlotPrefix, i));
                if (table != null)
                {
                    _spots.AddTable(table.position, _config.SeatOffsets);
                }
            }

            _extraTable = backRoom.Find(VenueAnchors.Numbered(VenueAnchors.TableSlotPrefix, _config.Tables + 1));

            var curtain = laundromat.Find(VenueAnchors.CurtainPassage);
            if (curtain != null)
            {
                _spots.SetCurtain(ToPose(curtain), _config.CurtainStandOff);
                _curtain = ToPose(curtain);
            }

            if (!RuntimeNavMesh.Build(_navigationBounds, _agentRadius, ref _navMesh))
            {
                Debug.LogWarning("[CustomerDirector] NavMesh kurulamadı; müşteriler düz yürüyecek.", this);
            }

            _types.Clear();
            var specs = new List<CustomerTypeSpec>();
            if (_config.Arrivals != null)
            {
                foreach (var type in _config.Arrivals.Types)
                {
                    _types[type.Id] = type;
                    specs.Add(type.ToSpec());
                }
            }

            foreach (var guests in _config.Guests)
            {
                if (guests.Type != null && !_types.ContainsKey(guests.Type.Id))
                {
                    _types[guests.Type.Id] = guests.Type;
                    specs.Add(guests.Type.ToSpec());
                }
            }

            if (_config.CopType != null && !_types.ContainsKey(_config.CopType.Id))
            {
                _types[_config.CopType.Id] = _config.CopType;
                specs.Add(_config.CopType.ToSpec());
            }

            _cops?.Dispose();
            _cops = new CopVisits(_bus);

            _flow = new CustomerFlow(_bus, specs,
                new CustomerFlowSettings(_config.SelfServeDelaySeconds, _spots.MachineCount, _spots.SeatCount),
                _seed.CreateRandom(SeedSystemId + "/service"));
            _flow.BindServices(() => _laundryMachines, () => _moodBonus, _cops);
            _flow.Spawned += SpawnAgent;
            _flow.Despawned += DespawnAgent;
            CreateTour();

            _carriers = new BasketCarriers(_config.CarrierWaitSeconds, CarrierFirstId,
                _config.CustomerPrefab != null ? _config.CustomerPrefab.PutBasketSeconds : 0f);
            _carriers.Spawned += SpawnCarrier;
            _carriers.PuttingDown += PutBasket;
            _carriers.HandedOver += HandOverBasket;
            _carriers.Leaving += c => MoveCarrier(c.Id, _spots.Street);
            _carriers.Gone += DespawnCarrier;

#if UNITY_EDITOR
            if (_config.StartTestDayInEditor && !_externalBus)
            {
                _testDayTimer = _config.TestDayDelaySeconds;
            }
#endif
            return true;
        }

        private void TickTestDay()
        {
            if (_testDayTimer < 0f)
            {
                return;
            }

            _testDayTimer -= Time.deltaTime;
            if (_testDayTimer < 0f && !_flow.DayRunning)
            {
                Debug.Log($"[CustomerDirector] Editor test günü başlıyor ({_config.TestDay}. gün, zaman ×{_config.TestTimeScale}).", this);
                _bus.Publish(new DayStarted(_config.TestDay));
            }
        }

        private bool SelfService()
        {
            if (!_flow.ExternalRouting)
            {
                return true;
            }

            _roles = _roles ?? FindRoles();
            return _roles == null || !_roles.TryGetPlayer(RoleId.Laundromat, out _);
        }

        private void SpawnAgent(Customer customer)
        {
            if (_config.CustomerPrefab == null)
            {
                Debug.LogError("[CustomerDirector] Müşteri prefab'ı atanmamış.", this);
                return;
            }

            var position = _spots.Street;
            var agent = Instantiate(_config.CustomerPrefab, position, Quaternion.identity);
            UnitySceneManager.MoveGameObjectToScene(agent.gameObject, gameObject.scene);
            _types.TryGetValue(customer.Type.Id, out var type);
            var color = type != null ? type.GreyboxColor : Color.white;
            var look = type != null && !string.IsNullOrEmpty(type.LookId) ? type.LookId
                : agent.Looks != null ? agent.Looks.EverydayLook(customer.Id, _seed.Value) : string.Empty;
            if (agent.Looks != null && (type == null || string.IsNullOrEmpty(type.LookId)))
            {
                // Tipin rengi kimin şifreli olduğunu ele verirdi; sıradan müşteri karışık renk giyer.
                color = agent.Looks.EverydayTint(customer.Id);
            }

            if (_cops != null && _cops.TryGetVisit(customer.Id, out var visit))
            {
                // Kılık yalnızca görünüş: rengi kılıktan, işaretler ayrıca çizilir.
                color = _config.DisguiseColorFor(visit.DisguiseId, color);
                look = CharacterSet.Key(visit.DisguiseId, customer.Id); // Aynı kılık hep aynı renkte gelse polis tanınırdı.
                agent.SetCopSigns(string.Join(",", visit.SignIds));
                _copBehaviour[customer.Id] = new CopBehaviour();
                if (visit.Inspects)
                {
                    _tour?.Watch(customer.Id);
                }
            }

            agent.SetLook(look);
            agent.Setup(customer.Id, color, type != null ? type.WalkSpeed : 1.4f, customer.Type.Id);
            _manager.ServerManager.Spawn(agent.gameObject);
            agent.Place(position);
            _agents[customer.Id] = agent;
            if (agent.TryGetComponent<CustomerTalk>(out var talk))
            {
                talk.Bind(OnTalk);
            }
        }

        // ---- Rastgele olaylar (docs/30, öneri) ----

        private void OnDayEvent(DayEventTriggered e)
        {
            _carriers?.OnDayEvent(e.DayNumber, e.EventId);
            if (_flow == null || !_flow.DayRunning)
            {
                return;
            }

            var scaling = _config.PlayerScaling != null ? _config.PlayerScaling.For(PlayerCount()).CustomerFlow : 1f;
            foreach (var guests in _config.Guests)
            {
                if (guests.Type != null && string.Equals(guests.EventId, e.EventId, StringComparison.Ordinal))
                {
                    var count = guests.Scaled ? ArrivalPlanner.ScaledCount(guests.Count, scaling) : guests.Count;
                    _flow.AddArrivals(ArrivalPlanner.Group(guests.Type.Id, count, _flow.Elapsed, guests.Seconds));
                }
            }
        }

        private void OnPowerChanged(PowerChanged e)
        {
            _dark = !e.IsOn;
            _darkTimer = 0f;
            if (!_dark || _flow == null || _config.SmallTalk == null || _config.DarkLines.Length == 0)
            {
                return;
            }

            foreach (var customer in _flow.Customers)
            {
                if (_talkRandom.NextDouble() < _config.DarkSpeakers && _agents.TryGetValue(customer.Id, out var agent) && agent != null
                    && TopicOf(customer, agent) != TalkTopic.None)
                {
                    agent.Say(_config.DarkLines[_talk.Begin(customer.Id, _config.DarkLines.Length, _config.SmallTalk.LineSeconds, _talkRandom, out _)]);
                }
            }
        }

        private void DriveDark(float deltaTime)
        {
            if (!_dark || _config.DarkMoodSeconds <= 0f)
            {
                return;
            }

            _darkTimer += deltaTime;
            while (_darkTimer >= _config.DarkMoodSeconds)
            {
                _darkTimer -= _config.DarkMoodSeconds;
                _flow.LowerEveryonesMood(_config.DarkMoodLoss);
            }
        }

        // ---- Konuşma (öneri, #191) ----

        private TalkTopic TopicOf(Customer customer, CustomerAgent agent)
        {
            var busy = agent.Suspended || (_copBehaviour.TryGetValue(customer.Id, out var cop) && cop.LineTimer >= 0f);
            var waiting = _flow.WaitingCustomer;
            return busy ? TalkTopic.None
                : SmallTalk.TopicFor(customer, waiting != null && waiting.Id == customer.Id, _config.SmallTalk.UpsetBelow);
        }

        private void OnTalk(int customerId, PlayerId actor)
        {
            var customer = _flow?.Get(customerId);
            if (_config.SmallTalk == null || customer == null || _talk.IsSpeaking(customerId) || !_agents.TryGetValue(customerId, out var agent) || agent == null)
            {
                return;
            }

            var topic = TopicOf(customer, agent);
            var lines = _config.SmallTalk.LinesFor(topic);
            if (lines.Length == 0)
            {
                return;
            }

            var line = _talk.Begin(customerId, lines.Length, _config.SmallTalk.LineSeconds, _talkRandom, out var firstTime);
            if (firstTime)
            {
                _flow.Cheer(customerId, _config.SmallTalk.MoodGain);
            }

            agent.Say(lines[line]);
            if (topic != TalkTopic.AtMachine) // Makinedekinin elleri işte; sırtını dönmeden konuşur.
            {
                agent.TurnToTalk(NearestPlayer(agent.transform.position));
            }
        }

        /// <summary>En yakın oyuncuya yön: konuşan odur (E'nin erişimi kısa).</summary>
        private Vector3? NearestPlayer(Vector3 from)
        {
            Vector3? best = null;
            foreach (var client in _manager.ServerManager.Clients.Values)
            {
                if (client.FirstObject == null)
                {
                    continue;
                }

                var way = client.FirstObject.transform.position - from;
                way.y = 0f;
                if (way.sqrMagnitude > 0.01f && (!best.HasValue || way.sqrMagnitude < best.Value.sqrMagnitude))
                {
                    best = way;
                }
            }

            return best;
        }

        private void DriveTalk(float deltaTime)
        {
            if (_config.SmallTalk == null)
            {
                return;
            }

            _talk.Tick(deltaTime, _talkEnded);
            foreach (var id in _talkEnded)
            {
                EndTalk(id);
            }

            foreach (var customer in _flow.Customers)
            {
                if (!_agents.TryGetValue(customer.Id, out var agent) || agent == null || !agent.TryGetComponent<CustomerTalk>(out var talk))
                {
                    continue;
                }

                var topic = TopicOf(customer, agent);
                var speaking = _talk.IsSpeaking(customer.Id);
                if (speaking && topic == TalkTopic.None)
                {
                    // Tezgaha geldi, masaya oturdu ya da yere serildi: söz yarım kalır, balon gerçek işine kalır.
                    _talk.Stop(customer.Id);
                    EndTalk(customer.Id);
                    speaking = false;
                }

                talk.SetOpen(!speaking && topic != TalkTopic.None);
            }
        }

        private void EndTalk(int customerId)
        {
            if (!_agents.TryGetValue(customerId, out var agent) || agent == null)
            {
                return;
            }

            agent.TurnToTalk(null);
            if (!_copBehaviour.TryGetValue(customerId, out var cop) || cop.LineTimer < 0f)
            {
                agent.Say(string.Empty);
            }
        }

        /// <summary>
        /// Host: polislerin hareket ve replik işaretleri (docs/11). Perdeye bakış: beklerken ara ara perdeye döner.
        /// Tezgah altı: tezgahta beklerken ara ara öne eğilir. Fazla soru / fiyatı bilmemek: tezgaha varınca söyler.
        /// </summary>
        private void DriveCops(float deltaTime)
        {
            if (_copBehaviour.Count == 0)
            {
                return;
            }

            var waiting = _flow.WaitingCustomer;
            foreach (var customer in _flow.Customers)
            {
                if (!_copBehaviour.TryGetValue(customer.Id, out var cop) || !_agents.TryGetValue(customer.Id, out var agent) ||
                    agent == null || agent.Suspended)
                {
                    continue;
                }

                var signs = agent.CopSignIds;
                var atCounter = waiting != null && waiting.Id == customer.Id;
                var standing = customer.AtTarget &&
                               (customer.State == CustomerState.InQueue || customer.State == CustomerState.AtDestination);

                Vector3? glance = null;
                if (CopSigns.Has(signs, CopSigns.CurtainGlance) && standing)
                {
                    cop.GlanceTimer += deltaTime;
                    var cycle = _config.CopGlanceInterval + _config.CopGlanceSeconds;
                    if (cop.GlanceTimer >= cycle)
                    {
                        cop.GlanceTimer -= cycle;
                    }

                    if (cop.GlanceTimer >= _config.CopGlanceInterval)
                    {
                        var look = _curtain.position - agent.transform.position;
                        look.y = 0f;
                        glance = look.sqrMagnitude > 0.01f && look.sqrMagnitude < 2500f ? look : (Vector3?)null;
                    }
                }

                agent.Glance(glance); // Bakış bitince işine (tezgaha, makineye) geri döner.

                var peek = false;
                if (CopSigns.Has(signs, CopSigns.CounterPeek) && atCounter)
                {
                    cop.PeekTimer += deltaTime;
                    var cycle = _config.CopPeekInterval + _config.CopPeekSeconds;
                    if (cop.PeekTimer >= cycle)
                    {
                        cop.PeekTimer -= cycle;
                    }

                    peek = cop.PeekTimer >= _config.CopPeekInterval;
                }

                agent.SetPeeking(peek);

                if (atCounter && !cop.Spoke)
                {
                    cop.Spoke = true;
                    var line = CopSigns.Has(signs, CopSigns.TooManyQuestions) ? _config.CopQuestionsLine
                        : CopSigns.Has(signs, CopSigns.UnknownPrice) ? _config.CopPriceLine : null;
                    if (!string.IsNullOrEmpty(line))
                    {
                        agent.Say(line);
                        cop.LineTimer = _config.CopLineSeconds;
                    }
                }

                if (cop.LineTimer >= 0f)
                {
                    cop.LineTimer -= deltaTime;
                    if (cop.LineTimer < 0f || customer.State == CustomerState.Leaving)
                    {
                        cop.LineTimer = -1f;
                        agent.Say(string.Empty);
                    }
                }
            }
        }

        /// <summary>Host: masada bir şey isteyen misafir (obur) ara ara cümlesini söyler (öneri, #159).</summary>
        private void DriveTableLines(float deltaTime)
        {
            foreach (var customer in _flow.Customers)
            {
                if (!_types.TryGetValue(customer.Type.Id, out var type) || type.TableLineKeys.Length == 0 ||
                    !_agents.TryGetValue(customer.Id, out var agent) || agent == null)
                {
                    continue;
                }

                if (customer.State != CustomerState.AtDestination)
                {
                    if (_tableLines.Remove(customer.Id))
                    {
                        agent.Say(string.Empty);
                    }

                    continue;
                }

                if (!_tableLines.TryGetValue(customer.Id, out var left))
                {
                    left = type.TableLineSeconds * 1.5f;
                }

                var before = left;
                left -= deltaTime;
                if (left <= 0f)
                {
                    agent.Say(type.TableLineKeys[UnityEngine.Random.Range(0, type.TableLineKeys.Length)]);
                    // Sayaç yeni aralığı ve cümlenin görünme süresini birlikte sayar; ara değere inince cümle kapanır.
                    left = UnityEngine.Random.Range(type.TableLineInterval.x, type.TableLineInterval.y) + type.TableLineSeconds;
                    _tableLineEnds[customer.Id] = left - type.TableLineSeconds;
                }
                else if (_tableLineEnds.TryGetValue(customer.Id, out var end) && before > end && left <= end)
                {
                    agent.Say(string.Empty);
                }

                _tableLines[customer.Id] = left;
            }
        }

        private void DespawnAgent(Customer customer)
        {
            _talk.Forget(customer.Id);
            _tableLines.Remove(customer.Id);
            _tableLineEnds.Remove(customer.Id);
            _sentTargets.Remove(customer.Id);
            _copBehaviour.Remove(customer.Id);
            if (_agents.TryGetValue(customer.Id, out var agent))
            {
                _agents.Remove(customer.Id);
                if (agent != null && agent.IsSpawned)
                {
                    _manager.ServerManager.Despawn(agent.gameObject);
                }
            }
        }

        private void SpawnCarrier(BasketCarriers.Carrier carrier)
        {
            if (_config.CustomerPrefab == null)
            {
                Debug.LogError("[CustomerDirector] Müşteri prefab'ı atanmamış.", this);
                return;
            }

            var position = _spots.Street;
            var agent = Instantiate(_config.CustomerPrefab, position, Quaternion.identity);
            UnitySceneManager.MoveGameObjectToScene(agent.gameObject, gameObject.scene);
            agent.SetLook(agent.Looks != null ? agent.Looks.EverydayLook(carrier.Id, _seed.Value) : string.Empty);
            agent.Setup(carrier.Id, _config.CarrierColor, _config.CarrierWalkSpeed, BasketCarriers.TypeId);
            _manager.ServerManager.Spawn(agent.gameObject);
            agent.Place(position);
            _carrierAgents[carrier.Id] = agent;
            agent.SetStand(StandAct.CarryBasket);
            agent.MoveTo(_spots.CounterSide(_config.CarrierSideOffset), _spots.CounterFacing);
        }

        private void PutBasket(BasketCarriers.Carrier carrier)
        {
            if (_carrierAgents.TryGetValue(carrier.Id, out var agent) && agent != null)
            {
                agent.SetStand(StandAct.PutBasket, _spots.CounterTop(_config.CarrierSideOffset, _config.CarrierBasketReach));
            }
        }

        private void HandOverBasket(BasketCarriers.Carrier carrier)
        {
            var taken = false;
            using (_bus.Subscribe<BasketDelivered>(_ => taken = true))
            {
                _bus.Publish(new BasketCarrierArrived(carrier.Day));
            }

            if (!_carrierAgents.TryGetValue(carrier.Id, out var agent) || agent == null)
            {
                return;
            }

            agent.Say(_config.CarrierLineKey);
            if (taken)
            {
                agent.SetStand(StandAct.None); // Tezgahta artık gerçek sepet (Baskets) duruyor.
            }
        }

        private void MoveCarrier(int id, Vector3 destination)
        {
            if (_carrierAgents.TryGetValue(id, out var agent) && agent != null)
            {
                agent.Say(string.Empty);
                agent.MoveTo(destination);
                if (agent.Stand == StandAct.PutBasket)
                {
                    agent.SetStand(StandAct.CarryBasket); // Sepeti alan sistem yok: geri götürür, tezgahtan yok olmaz.
                }
            }
        }

        private void DespawnCarrier(BasketCarriers.Carrier carrier)
        {
            if (_carrierAgents.TryGetValue(carrier.Id, out var agent))
            {
                _carrierAgents.Remove(carrier.Id);
                if (agent != null && agent.IsSpawned)
                {
                    _manager.ServerManager.Despawn(agent.gameObject);
                }
            }
        }

        /// <summary>Sepetliler: düz yürüme adımı ve varış bildirimi (kavgada sendeleyen beklenir).</summary>
        private void DriveCarriers(float deltaTime)
        {
            _carrierChecks.Clear();
            _carrierChecks.AddRange(_carriers.Carriers);
            foreach (var carrier in _carrierChecks)
            {
                if (!_carrierAgents.TryGetValue(carrier.Id, out var agent) || agent == null)
                {
                    continue;
                }

                if (agent.Suspended)
                {
                    _carriers.Interrupt(carrier.Id);
                    continue;
                }

                if (carrier.Phase == BasketCarriers.Phase.AtCounter || carrier.Phase == BasketCarriers.Phase.PuttingDown)
                {
                    continue;
                }

                if (carrier.Phase == BasketCarriers.Phase.ToCounter)
                {
                    agent.SetStand(StandAct.CarryBasket);
                }

                agent.StepFallback(deltaTime);
                if (agent.HasArrived(_config.ArriveDistance))
                {
                    _carriers.ReportArrived(carrier.Id);
                }
            }
        }

        private void OnPropBroken(PropBroken prop)
        {
            int? occupant = null;
            if (prop.TypeId == "chair")
            {
                foreach (var pair in _agents)
                {
                    if (pair.Value != null && pair.Value.UsesChair(prop.PropId))
                    {
                        occupant = pair.Key;
                        break;
                    }
                }
            }

            _spots?.OnFurnitureBroken(prop, occupant);
        }

        private void DriveAgents(float deltaTime)
        {
            foreach (var customer in _flow.Customers)
            {
                if (!_agents.TryGetValue(customer.Id, out var agent) || agent == null)
                {
                    continue;
                }

                if (agent.Suspended)
                {
                    continue;
                }

                if (!_sentTargets.TryGetValue(customer.Id, out var sent) || !sent.Equals(customer.Target))
                {
                    _sentTargets[customer.Id] = customer.Target;
                    agent.MoveTo(_spots.PositionOf(customer.Target), _spots.FacingOf(customer.Target));
                }

                agent.StepFallback(deltaTime);
            }

            // Ayrı döngü: ReportArrived listeyi değiştirebilir.
            _arrivalChecks.Clear();
            _arrivalChecks.AddRange(_flow.Customers);
            foreach (var customer in _arrivalChecks)
            {
                if (!customer.AtTarget && _agents.TryGetValue(customer.Id, out var agent) && agent != null && !agent.Suspended &&
                    _sentTargets.TryGetValue(customer.Id, out var sent) && sent.Equals(customer.Target) &&
                    agent.HasArrived(_config.ArriveDistance))
                {
                    _flow.ReportArrived(customer.Id);
                }
            }

            // Yerine varan: koltukta oturur ve oynar, makinede çalışır (görünüş; kalkınca, ayrılınca biter).
            foreach (var customer in _flow.Customers)
            {
                if (!_agents.TryGetValue(customer.Id, out var agent) || agent == null)
                {
                    continue;
                }

                var busy = !agent.Suspended && customer.AtTarget && customer.State == CustomerState.AtDestination;
                if (busy && customer.Target.Kind == CustomerTargetKind.Seat && _spots.TryGetSeatTable(customer.Target.Index, out var table) &&
                    _spots.CanSit(customer.Id, table))
                {
                    agent.SetSeated(true, table, _spots.PositionOf(customer.Target));
                }
                else
                {
                    agent.SetSeated(false, default, default);
                }

                var working = busy && customer.Target.Kind == CustomerTargetKind.Machine;
                agent.SetStand(working ? StandAct.Machine : StandAct.None, working ? _spots.MachineFront(customer.Target.Index) : default);
            }
        }

        private int PlayerCount()
        {
            var directory = SessionDirectoryLookup.FindDirectory();
            if (directory != null && directory.PlayerCount > 0)
            {
                return directory.PlayerCount;
            }

            return _manager != null ? Math.Max(1, _manager.ServerManager.Clients.Count) : 1;
        }

        private static IRoleService FindRoles()
        {
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (behaviour is IRoleService roles)
                {
                    return roles;
                }
            }

            return null;
        }

        /// <summary>Yüklü sahnelerde, çocuğu <paramref name="childName"/> olan bir <c>Anchors</c> nesnesi.</summary>
        private static Transform FindAnchors(string childName)
        {
            for (var s = 0; s < UnitySceneManager.sceneCount; s++)
            {
                var scene = UnitySceneManager.GetSceneAt(s);
                if (!scene.isLoaded)
                {
                    continue;
                }

                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var anchors in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (anchors.name == VenueAnchors.Root && anchors.Find(childName) != null)
                        {
                            return anchors;
                        }
                    }
                }
            }

            return null;
        }

        private static Pose ToPose(Transform t) => new Pose(t.position, t.rotation);
    }
}
