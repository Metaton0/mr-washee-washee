using System;
using System.Collections.Generic;
using FishNet;
using FishNet.Managing;
using FishNet.Object;
using MrWashee.Economy;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Orders
{
    /// <summary>
    /// Siparişleri oturuma bağlar (docs/26 §4). Oyun oturumu (<c>Session</c>) <see cref="Bind"/> çağırır. Mantık
    /// (<see cref="OrderBook"/>) yalnızca host'ta; host kuryeyi, paketi ve hırsızı doğurur (FishNet), özet
    /// (<see cref="OrdersSnapshot"/>) herkese gider (tezgah bilgisayarının ekranı).
    /// </summary>
    public sealed class OrdersController : NetworkBehaviour
    {
        [SerializeField] private OrdersConfig _config;
        [SerializeField] private OrderPackage _packagePrefab;
        [SerializeField] private OrderNpc _courierPrefab;
        [SerializeField] private OrderNpc _thiefPrefab;

        [Tooltip("Kuryenin ve hırsızın sokakta doğduğu yer.")]
        [SerializeField] private Transform _streetSpawn;

        [Tooltip("Teslim noktası: depo (docs/26 §2).")]
        [SerializeField] private Transform _dropPoint;

        [Tooltip("Sokağın uçları: hırsız buraya ulaşırsa paket kayıp.")]
        [SerializeField] private Transform[] _escapePoints = new Transform[0];

        [Tooltip("Ekranda kalan bitmiş sipariş satırı.")]
        [Min(0)][SerializeField] private int _finishedLinesShown = 3;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly Dictionary<int, OrderPackage> _packages = new Dictionary<int, OrderPackage>();
        private readonly List<OrderNpc> _npcs = new List<OrderNpc>();
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private NetworkManager _manager;
        private bool _dirty;

        public OrdersConfig Config => _config;

        /// <summary>Host'ta sipariş defteri; istemcide null.</summary>
        public OrderBook Book { get; private set; }

        /// <summary>Son özet (herkeste) ve geldiği an (<c>Time.time</c>).</summary>
        public OrdersSnapshot Snapshot { get; private set; } = OrdersSnapshot.Empty;

        public float SnapshotTime { get; private set; }

        public event Action SnapshotChanged;

        public bool IsBound { get; private set; }

        public void Bind(EventBus bus, Treasury treasury, bool isHost, RunSeed seed)
        {
            Unbind();
            IsBound = true;
            if (!isHost || _config == null || bus == null || treasury == null)
            {
                return;
            }

            Book = new OrderBook(_config.CreateCatalog(), _config.CreateRules(), bus, treasury, seed.CreateRandom("Orders"));
            Book.CourierDue += OnCourierDue;
            Book.ThiefDue += OnThiefDue;
            Book.Changed += MarkDirty;
            _subscriptions.Add(bus.Subscribe<BuildItemChanged>(Book.OnBuildItemChanged));
            _subscriptions.Add(bus.Subscribe<DayEnded>(_ => OnDayEnded()));
            _subscriptions.Add(bus.Subscribe<DayStarted>(_ => MarkDirty()));
            _dirty = true;
        }

        public void Unbind()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
            if (Book != null)
            {
                Book.CourierDue -= OnCourierDue;
                Book.ThiefDue -= OnThiefDue;
                Book.Changed -= MarkDirty;
            }

            Book = null;
            IsBound = false;
        }

        private void OnDestroy() => Unbind();

        /// <summary>Host: sipariş verir (tezgah bilgisayarı).</summary>
        public OrderPlaceResult Place(string itemId, bool insured) =>
            Book != null ? Book.TryPlace(itemId, insured, Time.time, out _) : OrderPlaceResult.UnknownItem;

        private void Update()
        {
            if (Book == null || !IsServerInitialized)
            {
                return;
            }

            Book.Tick(Time.time);
            foreach (var npc in _npcs)
            {
                if (npc != null && npc.Role == OrderNpc.NpcRole.Thief && !npc.IsCarrying
                    && _packages.TryGetValue(npc.OrderId, out var package) && package != null)
                {
                    npc.Retarget(package.transform.position);
                }
            }

            if (_dirty)
            {
                _dirty = false;
                Push();
            }
        }

        // ---- Host: NPC ve paket geri çağrıları ----

        private void OnCourierDue(Order order)
        {
            if (_courierPrefab == null || _streetSpawn == null || _dropPoint == null)
            {
                // Kurye kurulmadıysa paket doğrudan depoya gelir.
                var spot = _dropPoint != null ? _dropPoint.position : transform.position;
                SpawnPackage(order.Id, new Pose(spot + Vector3.up * 0.3f, Quaternion.identity));
                return;
            }

            SpawnNpc(_courierPrefab, order.Id, FreeDropSpot(), _streetSpawn.position);
        }

        /// <summary>Teslim noktasında paket varsa (ya da gelmekteyse) onun ilerisi.</summary>
        private Vector3 FreeDropSpot()
        {
            var taken = new List<Vector3>();
            foreach (var package in _packages.Values)
            {
                if (package != null && !package.IsHeld && !package.IsCarried)
                {
                    taken.Add(package.transform.position);
                }
            }

            foreach (var npc in _npcs)
            {
                if (npc != null && npc.DropSpot.HasValue)
                {
                    taken.Add(npc.DropSpot.Value);
                }
            }

            return DropSpots.Free(_dropPoint.position, _dropPoint.forward * _config.DropSpacing, taken);
        }

        /// <summary>Host: yerdeki paketin yeri; yoksa ya da bir elde ise <c>false</c>.</summary>
        public bool TryFindPackage(int orderId, out Vector3 position, out Quaternion rotation)
        {
            var found = _packages.TryGetValue(orderId, out var package) && package != null && !package.IsHeld && !package.IsCarried;
            position = found ? package.transform.position : default;
            rotation = found ? package.transform.rotation : Quaternion.identity;
            return found;
        }

        private void OnThiefDue(Order order)
        {
            if (_thiefPrefab == null || _streetSpawn == null || !_packages.TryGetValue(order.Id, out var package) || package == null)
            {
                Book.PickUp(order.Id); // hırsız çıkamıyorsa paket güvende sayılır
                return;
            }

            SpawnNpc(_thiefPrefab, order.Id, package.transform.position, EscapePoint(order.Id, 0));
        }

        /// <summary>Host: kurye koliyi yere koydu; elindeki görüntünün yerinde gerçek paket doğar.</summary>
        public void CourierArrived(OrderNpc courier)
        {
            if (Book == null || courier == null)
            {
                return;
            }

            if (Book.Deliver(courier.OrderId, Time.time))
            {
                SpawnPackage(courier.OrderId, courier.BoxOnGround);
            }
        }

        /// <summary>Host: hırsız pakete vardı; kimse tutmuyorsa kapar.</summary>
        public bool TrySteal(OrderNpc thief)
        {
            if (Book == null || thief == null || !_packages.TryGetValue(thief.OrderId, out var package) || package == null
                || package.IsHeld || package.IsCarried || !Book.Steal(thief.OrderId))
            {
                return false;
            }

            package.AttachTo(thief);
            return true;
        }

        /// <summary>Host: paketi taşıyan hırsız yere serildi.</summary>
        public void ThiefDropped(OrderNpc thief)
        {
            if (thief == null || !_packages.TryGetValue(thief.OrderId, out var package) || package == null)
            {
                return;
            }

            package.Detach();
            Book?.Recover(thief.OrderId);
        }

        /// <summary>Host: hırsız paketle sokağın ucuna ulaştı.</summary>
        public void ThiefEscaped(OrderNpc thief)
        {
            if (Book == null || thief == null || !Book.Escape(thief.OrderId))
            {
                return;
            }

            if (_packages.TryGetValue(thief.OrderId, out var package))
            {
                _packages.Remove(thief.OrderId);
                if (package != null)
                {
                    Despawn(package.gameObject);
                }
            }
        }

        /// <summary>Host: bir oyuncu paketi eline aldı; gelmekte olan hırsız vazgeçer.</summary>
        public void PackagePickedUp(OrderPackage package)
        {
            if (Book == null || package == null || !Book.PickUp(package.OrderId))
            {
                return;
            }

            foreach (var npc in _npcs)
            {
                if (npc != null && npc.Role == OrderNpc.NpcRole.Thief && npc.OrderId == package.OrderId && !npc.IsCarrying)
                {
                    npc.Leave();
                }
            }
        }

        /// <summary>Host: paket açıldı (E).</summary>
        public void OpenPackage(OrderPackage package)
        {
            if (Book == null || package == null || !Book.Open(package.OrderId))
            {
                return;
            }

            var item = Book.Find(package.OrderId).Item;
            RpcOpened(package.transform.position, item.Id, item.Quantity, item.Placeable, item.Uses);
            _packages.Remove(package.OrderId);
            Despawn(package.gameObject);
        }

        /// <summary>Paketten ne çıktığı ve nereye gittiği herkese görünür (oyun testi: "açtım, bir şey demedi").</summary>
        [ObserversRpc(RunLocally = true)]
        private void RpcOpened(Vector3 point, string itemId, int quantity, bool placeable, int uses)
        {
            var text = string.Format(Loc.Get(LocTables.UI, _config.OpenedKey(placeable)), Loc.Get(LocTables.UI, "orders.item." + itemId), quantity);
            if (!placeable)
            {
                // Ne işe yaradığını da söyler: "sıradaki 12 içki daha pahalı".
                text += "\n" + string.Format(Loc.Get(LocTables.UI, "orders.effect." + itemId), quantity * uses);
            }

            OrderBubble.At(point, text, _config.PackageSpeechHeight, _config);
        }

        private void OnDayEnded()
        {
            Book?.EndDay();
            for (var i = _spawned.Count - 1; i >= 0; i--)
            {
                Despawn(_spawned[i]);
            }

            _packages.Clear();
            _npcs.Clear();
        }

        // ---- Doğurma ----

        private void SpawnNpc(OrderNpc prefab, int orderId, Vector3 target, Vector3 exit)
        {
            var spawn = _streetSpawn.position;
            var npc = Instantiate(prefab, spawn, Quaternion.LookRotation(Flat(target - spawn)));
            Spawn(npc.gameObject);
            npc.Setup(this, _config, orderId, target, exit);
            _npcs.Add(npc);
        }

        private void SpawnPackage(int orderId, Pose spot)
        {
            if (_packagePrefab == null)
            {
                return;
            }

            var package = Instantiate(_packagePrefab, spot.position, spot.rotation);
            Spawn(package.gameObject);
            package.Setup(this, orderId);
            _packages[orderId] = package;
        }

        internal Vector3 EscapePoint(int orderId, int attempt)
        {
            var index = OrderRules.EscapeIndex(orderId, attempt, _escapePoints?.Length ?? 0);
            var point = index >= 0 ? _escapePoints[index] : null;
            return point != null ? point.position : _streetSpawn.position;
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-4f ? v : Vector3.forward;
        }

        private void Spawn(GameObject go)
        {
            _spawned.Add(go);
            _manager = _manager != null ? _manager : InstanceFinder.NetworkManager;
            if (_manager != null && _manager.IsServerStarted)
            {
                _manager.ServerManager.Spawn(go);
            }
        }

        /// <summary>Host: doğurduğu bir nesneyi kaldırır.</summary>
        public void Despawn(GameObject go)
        {
            if (go == null)
            {
                return;
            }

            _spawned.Remove(go);
            var npc = go.GetComponent<OrderNpc>();
            if (npc != null)
            {
                _npcs.Remove(npc);
            }

            if (_manager != null && _manager.IsServerStarted)
            {
                _manager.ServerManager.Despawn(go);
            }
            else
            {
                Destroy(go);
            }
        }

        // ---- Özet (host → herkes) ----

        private void MarkDirty() => _dirty = true;

        private void Push()
        {
            var snapshot = OrdersSnapshot.From(Book, Time.time, _finishedLinesShown);
            var count = snapshot.Lines.Count;
            var ids = new int[count];
            var items = new string[count];
            var states = new byte[count];
            var insured = new bool[count];
            var left = new float[count];
            for (var i = 0; i < count; i++)
            {
                var line = snapshot.Lines[i];
                ids[i] = line.Id;
                items[i] = line.ItemId;
                states[i] = (byte)line.State;
                insured[i] = line.Insured;
                left[i] = line.SecondsLeft;
            }

            var stockIds = new string[snapshot.Stock.Count];
            var stockCounts = new int[snapshot.Stock.Count];
            var s = 0;
            foreach (var pair in snapshot.Stock)
            {
                stockIds[s] = pair.Key;
                stockCounts[s++] = pair.Value;
            }

            RpcSnapshot(ids, items, states, insured, left, stockIds, stockCounts, snapshot.PendingPlacements);
        }

        [ObserversRpc(BufferLast = true, RunLocally = false)]
        private void RpcSnapshot(int[] ids, string[] items, byte[] states, bool[] insured, float[] left, string[] stockIds, int[] stockCounts,
            int pending)
        {
            var lines = new List<OrdersSnapshot.Line>();
            for (var i = 0; ids != null && i < ids.Length; i++)
            {
                lines.Add(new OrdersSnapshot.Line(ids[i], items[i], (OrderState)states[i], insured[i], left[i]));
            }

            var stock = new Dictionary<string, int>();
            for (var i = 0; stockIds != null && i < stockIds.Length; i++)
            {
                stock[stockIds[i]] = stockCounts[i];
            }

            Snapshot = new OrdersSnapshot(lines, stock, pending);
            SnapshotTime = Time.time;
            SnapshotChanged?.Invoke();
        }
    }
}
