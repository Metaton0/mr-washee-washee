using System;
using System.Collections.Generic;
using FishNet;
using MrWashee.Characters;
using MrWashee.Customers;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>
    /// Canlı sokak (#191): trafik ve yayaları yürütür. Görünüş sistemi: her makinede yerel, ağa bir şey yollamaz, para ve
    /// şüpheye dokunmaz. Kamera mekanın derinindeyken uyur.
    /// </summary>
    public sealed class StreetDirector : MonoBehaviour, ILocalInteractionSource
    {
        /// <summary>Çamaşırhanedeki kavga kapıdan duyulur: herkes oraya döner.</summary>
        private static readonly Vector2 Door = new Vector2(0f, -0.4f);
        private static readonly Vector2 DoorStep = new Vector2(0f, -2.5f);

        [SerializeField] private StreetLifeConfig _config;
        [SerializeField] private StreetMap _map;
        [SerializeField] private TrafficLightView[] _signals = new TrafficLightView[0];

        private readonly Dictionary<int, StreetVehicle> _cars = new Dictionary<int, StreetVehicle>();
        private readonly List<int> _gone = new List<int>();
        private readonly List<StreetPedestrian> _walkers = new List<StreetPedestrian>();
        private readonly StreetPeople _people = new StreetPeople();
        private Stack<StreetVehicle>[] _pool;
        private readonly int[] _kindOf = new int[64]; // Aynı anda en çok 8 araç: numaralar çakışmaz.
        private Transform _moving;
        private StreetSim _sim;
        private Camera _camera;
        private CustomerDirector _customers;
        private EventBus _bus;
        private IDisposable _brawls;
        private IDisposable _gangFights;
        private float _nextScan;
        private float _nextAlarm;

        public StreetSim Sim => _sim;

        /// <summary>Kurulum scripti bağlar.</summary>
        public void Configure(StreetLifeConfig config, StreetMap map, TrafficLightView[] signals)
        {
            _config = config;
            _map = map;
            _signals = signals;
        }

        private void Start()
        {
            if (_config == null || _map == null || _config.Pedestrian == null || _config.Vehicles.Length != _config.Cars.Length)
            {
                Debug.LogError("[StreetDirector] Bağlantı eksik: MrWashee/Kurulum/Canlı Sokak çalıştır.", this);
                enabled = false;
                return;
            }

            _moving = new GameObject("Moving").transform;
            _moving.SetParent(transform, false);
            _pool = new Stack<StreetVehicle>[_config.Vehicles.Length];
            for (var i = 0; i < _pool.Length; i++)
            {
                _pool[i] = new Stack<StreetVehicle>();
            }

            _sim = _map.Build(_config, Environment.TickCount);
            _sim.Warm(_config.WarmSeconds);
            foreach (var p in _sim.Pedestrians.People)
            {
                var walker = Instantiate(_config.Pedestrian, _moving, false);
                walker.name = "Pedestrian_" + p.Id;
                walker.Begin(_config, p.Id, Greet);
                walker.gameObject.SetActive(p.IsVisible);
                _walkers.Add(walker);
            }
        }

        private void OnEnable() => LocalInteractables.Add(this);

        private void OnDisable()
        {
            LocalInteractables.Remove(this);
            Unsubscribe();
        }

        // ---- Selamlaşma (öneri, #191) ----

        /// <inheritdoc />
        public bool TryFind(Vector3 origin, Vector3 direction, float range, out IInteractable target, out Vector3 point)
        {
            target = null;
            point = default;
            if (_config == null || _config.Greetings.Length == 0)
            {
                return false;
            }

            var best = float.PositiveInfinity;
            foreach (var walker in _walkers)
            {
                if (walker.CanInteract(default) && PersonAim.TryHit(origin, direction, range, _config.AimRadius, walker.transform.position,
                        walker.View.HeadLocal.y, out var miss, out var at) && miss < best)
                {
                    best = miss;
                    target = walker;
                    point = at;
                }
            }

            return target != null;
        }

        private void Greet(StreetPedestrian walker)
        {
            walker.Say(_config.Greetings[UnityEngine.Random.Range(0, _config.Greetings.Length)], _config.GreetSeconds);
            var viewer = Camera.main;
            if (viewer != null)
            {
                _sim.Pedestrians.Greet(_sim.Pedestrians.People[walker.Index], StreetPeople.Flat(transform, viewer.transform.position), _config.GreetSeconds);
            }
        }

        private void Update()
        {
            if (Time.time >= _nextScan)
            {
                _nextScan = Time.time + _config.ScanSeconds;
                _people.Scan(transform);
                _camera = _camera != null && _camera.isActiveAndEnabled ? _camera : Camera.main;
                Listen();
            }

            var viewer = _camera != null ? StreetPeople.Flat(transform, _camera.transform.position) : (Vector2?)null;
            var awake = !viewer.HasValue || viewer.Value.y < _config.SleepDepth;
            if (_moving.gameObject.activeSelf != awake)
            {
                _moving.gameObject.SetActive(awake);
            }

            if (!awake)
            {
                return;
            }

            var dt = Mathf.Min(Time.deltaTime, _config.MaxStep);
            if (dt <= 0f)
            {
                return;
            }

            _people.Tick(transform, _config.PersonRadius, Time.deltaTime);
            if (_people.Fallen.HasValue && (_people.JustFell || Time.time >= _nextAlarm))
            {
                Alarm(_people.Fallen.Value, _people.JustFell);
            }

            _sim.Step(dt, _people.People, _people.Watchers, viewer);
            ShowCars(dt);
            ShowPeople();
            foreach (var signal in _signals)
            {
                signal.Show(_sim.Traffic.Signals, _config.Lights.signalOff);
            }
        }

        // ---- Araçlar ----

        private void ShowCars(float dt)
        {
            _gone.Clear();
            _gone.AddRange(_cars.Keys);
            var solid = OwnsPhysics();
            foreach (var car in _sim.Traffic.Cars)
            {
                if (!_cars.TryGetValue(car.Id, out var vehicle))
                {
                    vehicle = Take(car);
                    _cars.Add(car.Id, vehicle);
                }

                _gone.Remove(car.Id);
                vehicle.Apply(car, _map.RoadHeight, _config, dt);
                var stands = solid && car.Speed < 0.02f && car.Stopped > 0.3f;
                if (stands && !vehicle.Solid.enabled && !IsSomeoneTouching(car))
                {
                    vehicle.SetSolid(true);
                    LetOthersThrough(vehicle.Solid);
                }
                else if (!stands)
                {
                    vehicle.SetSolid(false);
                }
            }

            foreach (var id in _gone)
            {
                var vehicle = _cars[id];
                _cars.Remove(id);
                vehicle.SetSolid(false);
                vehicle.gameObject.SetActive(false);
                _pool[_kindOf[id % _kindOf.Length]].Push(vehicle);
            }
        }

        private StreetVehicle Take(Car car)
        {
            _kindOf[car.Id % _kindOf.Length] = car.KindIndex;
            var pool = _pool[car.KindIndex];
            var vehicle = pool.Count > 0 ? pool.Pop() : Instantiate(_config.Vehicles[car.KindIndex], _moving, false);
            vehicle.Begin(car.Id);
            vehicle.gameObject.SetActive(true);
            return vehicle;
        }

        /// <summary>
        /// Araçların yeri her makinede başka. Katı araç yalnızca kendi oyuncusunu yürüten makinede (host, tek kişilik) olur;
        /// istemcide host'la çelişip oyuncuyu geri sektirirdi.
        /// </summary>
        private static bool OwnsPhysics()
        {
            var manager = InstanceFinder.NetworkManager;
            return manager == null || manager.IsServerStarted || !manager.IsClientStarted;
        }

        private bool IsSomeoneTouching(Car car)
        {
            var heading = car.Heading;
            foreach (var person in _people.People)
            {
                var d = person.Position - car.Position;
                if (Mathf.Abs(Vector2.Dot(d, heading)) < car.Kind.length * 0.5f + person.Radius &&
                    Mathf.Abs(d.x * heading.y - d.y * heading.x) < car.Kind.width * 0.5f + person.Radius)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Host'taki araç, öteki oyuncuların ekranında orada değil: onlara çarpmaz.</summary>
        private void LetOthersThrough(Collider solid)
        {
            foreach (var player in _people.Players)
            {
                if (player != null && !player.IsOwner && player.TryGetComponent<CharacterController>(out var controller))
                {
                    Physics.IgnoreCollision(solid, controller, true);
                }
            }
        }

        // ---- Yayalar ----

        private void ShowPeople()
        {
            for (var i = 0; i < _walkers.Count; i++)
            {
                var p = _sim.Pedestrians.People[i];
                var walker = _walkers[i];
                if (walker.gameObject.activeSelf != p.IsVisible)
                {
                    walker.gameObject.SetActive(p.IsVisible);
                }

                if (!p.IsVisible)
                {
                    continue;
                }

                if (walker.NeedsLook(p))
                {
                    var set = walker.View.Set;
                    walker.SetLook(p, CharacterSet.Key(PickLook(p), p.Id + p.Generation * 2), set != null ? set.EverydayTint(p.Generation * 7 + p.Id) : Color.white);
                }

                walker.Apply(p, _map.Floors, transform, Time.time);
            }
        }

        /// <summary>Sokakta aynı görünüş mümkünse yan yana gelmez.</summary>
        private string PickLook(Pedestrian p)
        {
            var looks = _config.Looks;
            var start = p.Id * 7 + p.Generation * 4;
            for (var i = 0; i < looks.Length; i++)
            {
                var look = looks[(start + i) % looks.Length];
                if (!_walkers.Exists(w => w.gameObject.activeSelf && w.View.LookId == look))
                {
                    return look;
                }
            }

            return looks.Length > 0 ? looks[start % looks.Length] : string.Empty;
        }

        // ---- Olaylar (yalnızca dinler) ----

        private void Listen()
        {
            _customers = _customers != null ? _customers : FindFirstObjectByType<CustomerDirector>();
            var bus = _customers != null ? _customers.Bus : null; // Oturum başlayınca yol değişebilir.
            if (bus == _bus)
            {
                return;
            }

            Unsubscribe();
            _bus = bus;
            if (bus == null)
            {
                return;
            }

            _brawls = _bus.Subscribe<BrawlHappened>(OnBrawl);
            _gangFights = _bus.Subscribe<GangFightStarted>(_ => Alarm(Door, false));
        }

        private void Unsubscribe()
        {
            _brawls?.Dispose();
            _gangFights?.Dispose();
            _brawls = null;
            _gangFights = null;
            _bus = null;
        }

        private void OnBrawl(BrawlHappened e)
        {
            if (e.LocationId == BrawlAreas.CasinoId)
            {
                return; // Perdenin arkası sokaktan duyulmaz.
            }

            var street = e.LocationId == BrawlAreas.StreetId;
            Alarm(street ? _people.Fallen ?? DoorStep : Door, street);
        }

        private void Alarm(Vector2 at, bool panic)
        {
            _nextAlarm = Time.time + _config.DownAlarmSeconds;
            _sim?.Pedestrians.Alarm(at, panic);
        }
    }
}
