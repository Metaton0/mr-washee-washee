using System;
using System.Collections.Generic;
using FishNet;
using FishNet.Managing;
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
    public sealed class CustomerDirector : MonoBehaviour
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
        private readonly Dictionary<int, CustomerAgent> _carrierAgents = new Dictionary<int, CustomerAgent>();

        /// <summary>Sepetlilerin müşteri numaraları buradan başlar (akıştakilerle çakışmaz).</summary>
        private const int CarrierFirstId = 100000;
        private IDisposable _drinkServed;
        private CustomerFlow _flow;
        private CustomerSpots _spots;
        private NavMeshDataInstance _navMesh;
        private RunSeed _seed;
        private IRoleService _roles;
        private float _testDayTimer = -1f;
        private bool _externalBus;
        private Pose _door;
        private Pose _curtain = new Pose(new Vector3(0f, 0f, 1000f), Quaternion.identity);

        /// <summary>Kapı sistemi (#12) buradan yönlendirir. Host hazır olana kadar <c>null</c>.</summary>
        public ICustomerDesk Desk => _flow;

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
            _dayEvent = _bus.Subscribe<DayEventTriggered>(e => _carriers?.OnDayEvent(e.DayNumber, e.EventId));
            _drinkServed = _bus.Subscribe<DrinkServed>(e => _flow?.ApplyDrink(e.CustomerId, e.MoodGain, e.PlayTimeBonus));
            _testDayTimer = -1f;
            _flow = null; // Yeni yol: akış bir sonraki karede bu yolla kurulur.
        }

        /// <summary>
        /// Host: makinelerin durumu (Machines). Bağlanınca bozuk ya da tamirdeki makineye müşteri gönderilmez.
        /// Oturum bağlayıcısı çağırır.
        /// </summary>
        public void UseMachines(ILaundryMachines machines)
        {
            _laundryMachines = machines;
            if (_flow != null)
            {
                _flow.MachineAvailable = MachineAvailable;
            }
        }

        private bool MachineAvailable(int index) =>
            _laundryMachines == null || index >= _laundryMachines.Count || _laundryMachines.IsWorking(index);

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
            _flow.StartDay(dayNumber, plan);
            Debug.Log($"[CustomerDirector] {dayNumber}. gün: {plan.Count} müşteri planlandı (akış ×{scaling:0.##}, {PlayerCount()} oyuncu).", this);
        }

        public void EndDay()
        {
            _flow?.EndDay();
            _carriers?.EndDay();
        }

        private void Awake()
        {
            _seed = RunSeed.CreateNew();
            _bus = new EventBus();
            _dayStarted = _bus.Subscribe<DayStarted>(e => StartDay(e.DayNumber));
            _dayEnded = _bus.Subscribe<DayEnded>(_ => EndDay());
            _dayEvent = _bus.Subscribe<DayEventTriggered>(e => _carriers?.OnDayEvent(e.DayNumber, e.EventId));
            _drinkServed = _bus.Subscribe<DrinkServed>(e => _flow?.ApplyDrink(e.CustomerId, e.MoodGain, e.PlayTimeBonus));
        }

        private void OnDestroy()
        {
            Unbind();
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

            TickTestDay();
            var deltaTime = Time.deltaTime * _config.TestTimeScale;
            _flow.Tick(deltaTime, SelfService());
            DriveAgents(Time.deltaTime);
            _carriers.Tick(deltaTime);
            DriveCarriers(Time.deltaTime);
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
            _spots = new CustomerSpots(ToPose(counter), _config.QueueSpacing, ToPose(door), _config.StreetDistance);
            for (var i = 1; i <= _config.MachineSlots; i++)
            {
                var slot = laundromat.Find(VenueAnchors.Numbered(VenueAnchors.MachineSlotPrefix, i));
                if (slot != null)
                {
                    _spots.AddMachine(ToPose(slot), _config.MachineStandOff);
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

            _flow = new CustomerFlow(_bus, specs,
                new CustomerFlowSettings(_config.SelfServeDelaySeconds, _spots.MachineCount, _spots.SeatCount),
                _seed.CreateRandom(SeedSystemId + "/service"));
            _flow.MachineAvailable = MachineAvailable;
            _flow.Spawned += SpawnAgent;
            _flow.Despawned += DespawnAgent;

            _carriers = new BasketCarriers(_config.CarrierWaitSeconds, CarrierFirstId);
            _carriers.Spawned += SpawnCarrier;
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
            agent.Setup(customer.Id, type != null ? type.GreyboxColor : Color.white, type != null ? type.WalkSpeed : 1.4f, customer.Type.Id);
            _manager.ServerManager.Spawn(agent.gameObject);
            agent.Place(position);
            _agents[customer.Id] = agent;
        }

        private void DespawnAgent(Customer customer)
        {
            _sentTargets.Remove(customer.Id);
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
            agent.Setup(carrier.Id, _config.CarrierColor, _config.CarrierWalkSpeed, BasketCarriers.TypeId);
            _manager.ServerManager.Spawn(agent.gameObject);
            agent.Place(position);
            _carrierAgents[carrier.Id] = agent;
            agent.MoveTo(_spots.CounterSide(_config.CarrierSideOffset));
        }

        private void HandOverBasket(BasketCarriers.Carrier carrier)
        {
            if (_carrierAgents.TryGetValue(carrier.Id, out var agent) && agent != null)
            {
                agent.Say(_config.CarrierLineKey);
            }

            _bus.Publish(new BasketCarrierArrived(carrier.Day));
        }

        private void MoveCarrier(int id, Vector3 destination)
        {
            if (_carrierAgents.TryGetValue(id, out var agent) && agent != null)
            {
                agent.Say(string.Empty);
                agent.MoveTo(destination);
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
            foreach (var carrier in new List<BasketCarriers.Carrier>(_carriers.Carriers))
            {
                if (!_carrierAgents.TryGetValue(carrier.Id, out var agent) || agent == null)
                {
                    continue;
                }

                if (agent.Suspended || carrier.Phase == BasketCarriers.Phase.AtCounter)
                {
                    continue;
                }

                agent.StepFallback(deltaTime);
                if (agent.HasArrived(_config.ArriveDistance))
                {
                    _carriers.ReportArrived(carrier.Id);
                }
            }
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
                    agent.MoveTo(_spots.PositionOf(customer.Target));
                }

                agent.StepFallback(deltaTime);
            }

            // Ayrı döngü: ReportArrived listeyi değiştirebilir.
            foreach (var customer in new List<Customer>(_flow.Customers))
            {
                if (!customer.AtTarget && _agents.TryGetValue(customer.Id, out var agent) && agent != null && !agent.Suspended &&
                    _sentTargets.TryGetValue(customer.Id, out var sent) && sent.Equals(customer.Target) &&
                    agent.HasArrived(_config.ArriveDistance))
                {
                    _flow.ReportArrived(customer.Id);
                }
            }

            // Masada oyun: koltuğa varan müşteri oturur, masaya döner, oynar (görünüş; kalkınca ayağa).
            foreach (var customer in _flow.Customers)
            {
                if (!_agents.TryGetValue(customer.Id, out var agent) || agent == null)
                {
                    continue;
                }

                var seated = !agent.Suspended && customer.AtTarget && customer.State == CustomerState.AtDestination &&
                             customer.Target.Kind == CustomerTargetKind.Seat;
                if (seated && _spots.TryGetSeatTable(customer.Target.Index, out var table))
                {
                    agent.SetSeated(true, table);
                }
                else
                {
                    agent.SetSeated(false, default);
                }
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
