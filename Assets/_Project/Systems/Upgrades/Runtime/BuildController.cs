using System;
using System.Collections.Generic;
using FishNet.Object;
using MrWashee.Economy;
using MrWashee.Shared;
using MrWashee.Venue;
using UnityEngine;
using UnityEngine.AI;

namespace MrWashee.Upgrades
{
    /// <summary>
    /// Build modunu oturuma bağlar (#143, docs/26 §3). Host'ta <see cref="VenueBuild"/>'i kurar: hesap defteri onaylanınca
    /// açılır, yeni gün başlarken kapanır; açılan sipariş paketindeki yerleşebilir eşya envantere girer. Durum herkese
    /// tamponlu <c>ObserversRpc</c> ile gider (geç katılan da görür). Kalıcı değişikliği yalnızca host yapar; host'un
    /// hayaleti istemcilere ayrıca gider. Yerleşimler ve açılan odalar sahnede herkeste kurulur.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class BuildController : NetworkBehaviour
    {
        [SerializeField] private BuildConfig _config;

        [Tooltip("Build ekranı (greybox). Boş olabilir.")]
        [SerializeField] private BuildModeView _view;

        [Tooltip("Eşya ve oda seviyeleri (#156). Boşsa her şey Cozy (3) görünür, yenileme yok.")]
        [SerializeField] private ItemTierConfig _tierConfig;

        [Tooltip("Yarı saydam hayalet malzemesi (rengi hayalet geçerli/geçersize göre verilir).")]
        [SerializeField] private Material _ghostMaterial;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly Dictionary<int, BuildItemVisual> _visuals = new Dictionary<int, BuildItemVisual>();
        private readonly List<string> _rooms = new List<string>();
        private readonly List<BuildPlacement> _placements = new List<BuildPlacement>();
        private readonly List<string> _inventory = new List<string>();
        private readonly Dictionary<string, int> _clientTiers = new Dictionary<string, int>(StringComparer.Ordinal);
        private int _clientTierDefault = VenueTierState.MaxTier;
        private INavigationRebuild _navigation;
        private Transform _itemsRoot;
        private GameObject _ghost;
        private MaterialPropertyBlock _block;
        private int _openDay;
        private bool _navigationDirty;
        private bool _roomsDirty;
        private float _roomRetry;

        public BuildConfig Config => _config;

        /// <summary>Host: build mantığı; istemcide null.</summary>
        public VenueBuild Build { get; private set; }

        /// <summary>Host: eşya ve oda seviyeleri; istemcide null.</summary>
        public VenueTiers Tiers { get; private set; }

        public ItemTierConfig TierConfig => _tierConfig;

        /// <summary>Host: kayda katılım (<c>state.venue</c>).</summary>
        public VenueSaveable Saveable { get; private set; }

        /// <summary>Oturum bağlarken verilen host bilgisi.</summary>
        public new bool IsHost { get; private set; }

        public Treasury Treasury { get; private set; }

        /// <summary>Açık olduğu (biten) gün; kapalıyken 0. Herkeste.</summary>
        public int OpenDay => Build != null ? Build.OpenDay : _openDay;

        public bool IsOpen => OpenDay > 0;

        public IReadOnlyList<string> OpenRooms => Build != null ? Build.OpenRooms : _rooms;
        public IReadOnlyList<BuildPlacement> Placements => Build != null ? Build.Placements : _placements;
        public IReadOnlyList<string> Inventory => Build != null ? Build.Inventory : _inventory;

        /// <summary>Durum değişti (herkeste).</summary>
        public event Action Changed;

        /// <summary>Oturum başlarken. Tekrar çağrılırsa eski bağ kapanır.</summary>
        /// <param name="navigation">Host: oda açılınca ve yerleşim değişince yürüme yüzeyini yeniden kurar (Customers).</param>
        public void Bind(EventBus bus, Treasury treasury, bool isHost, INavigationRebuild navigation)
        {
            Unbind();
            IsHost = isHost;
            Treasury = treasury;
            _navigation = navigation;
            if (bus != null)
            {
                _subscriptions.Add(bus.Subscribe<MoneyChanged>(_ => Changed?.Invoke()));
            }

            if (isHost && bus != null && treasury != null && _config != null)
            {
                Build = new VenueBuild(_config.CreateRules(), _config.CreateItems(), _config.CreateRooms(),
                    _config.CreateBaseAreas(), _config.CreateKeepClear(), bus, treasury);
                Build.UseObstacles(new PhysicsBuildObstacles(_config));
                Build.Changed += OnBuildChanged;
                if (_tierConfig != null)
                {
                    Tiers = new VenueTiers(_tierConfig.CreateSpecs(), () => Build != null ? Build.OpenDay : 0, treasury,
                        _tierConfig.StartTier, OwnsUpgrade);
                    Tiers.Changed += OnTiersChanged;
                }

                Saveable = new VenueSaveable(Build, Tiers, _tierConfig != null ? _tierConfig.StartTier : VenueTiers.MaxTier);
                _subscriptions.Add(bus.Subscribe<DayReportConfirmed>(e => Build.Open(e.DayNumber)));
                _subscriptions.Add(bus.Subscribe<DayStarted>(_ => Build.Close()));
                _subscriptions.Add(bus.Subscribe<OrderOpened>(OnOrderOpened));
                OnBuildChanged();
                if (Tiers != null)
                {
                    OnTiersChanged();
                }
            }

            if (_view != null)
            {
                _view.Bind(this);
            }
        }

        // ---- Host işlemleri (ekran çağırır) ----

        public BuildResult CanPlace(string itemId, int x, int z, int rotation, int ignorePlacementId = 0)
        {
            if (Build != null)
            {
                return Build.CanPlace(itemId, x, z, rotation, ignorePlacementId);
            }

            return BuildResult.Closed;
        }

        public BuildResult Place(string itemId, int x, int z, int rotation) =>
            Build != null ? Build.TryPlace(itemId, x, z, rotation) : BuildResult.Closed;

        public BuildResult Move(int placementId, int x, int z, int rotation) =>
            Build != null ? Build.TryMove(placementId, x, z, rotation) : BuildResult.Closed;

        public BuildResult Sell(int placementId) =>
            Build != null ? Build.TrySell(placementId, out _) : BuildResult.Closed;

        public RoomResult OpenRoom(string roomId) => Build != null ? Build.TryOpenRoom(roomId) : RoomResult.Closed;

        public RoomResult CanOpenRoom(string roomId) => Build != null ? Build.CanOpenRoom(roomId) : RoomResult.Closed;

        public bool IsRoomOpen(string roomId)
        {
            foreach (var room in OpenRooms)
            {
                if (room == roomId)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Host: hayaleti gösterir (istemciler de görür). <paramref name="itemId"/> boşsa gizler.</summary>
        public void ShowGhost(string itemId, int x, int z, int rotation, bool valid)
        {
            DrawGhost(itemId, x, z, rotation, valid);
            if (IsHost && IsServerInitialized)
            {
                RpcGhost(itemId ?? string.Empty, x, z, rotation, valid);
            }
        }

        /// <summary>Eşyanın ya da odanın seviyesi (herkeste).</summary>
        public int TierOf(string id)
        {
            if (Tiers != null)
            {
                return Tiers.Get(id);
            }

            return id != null && _clientTiers.TryGetValue(id, out var tier) ? tier : _clientTierDefault;
        }

        private UpgradesController _upgrades;

        /// <summary>Geliştirme alındı mı? Sahnede geliştirme yoksa koşul aranmaz.</summary>
        private bool OwnsUpgrade(string upgradeId)
        {
            if (_upgrades == null)
            {
                _upgrades = FindFirstObjectByType<UpgradesController>();
            }

            return _upgrades == null || _upgrades.Owns(upgradeId);
        }

        public TierResult CanUpgradeTier(string id) => Tiers != null ? Tiers.CanUpgrade(id) : TierResult.Closed;

        public TierResult UpgradeTier(string id) => Tiers != null ? Tiers.TryUpgrade(id) : TierResult.Closed;

        /// <summary>Bir sonraki seviyenin fiyatı (config'ten; istemcide de).</summary>
        public int NextTierPrice(string id)
        {
            if (_tierConfig == null)
            {
                return 0;
            }

            var tier = TierOf(id);
            foreach (var entry in _tierConfig.Entries)
            {
                if (entry != null && entry.id == id)
                {
                    return tier == 1 ? entry.priceTo2 : tier == 2 ? entry.priceTo3 : 0;
                }
            }

            return 0;
        }

        public void HideGhost() => ShowGhost(null, 0, 0, 0, false);

        // ---- Ağ ----

        [ObserversRpc(BufferLast = true, RunLocally = false)]
        private void RpcSnapshot(int openDay, string[] rooms, int[] ids, string[] items, int[] xs, int[] zs, int[] rots, string[] inventory)
        {
            if (Build != null)
            {
                return;
            }

            _openDay = openDay;
            _rooms.Clear();
            _rooms.AddRange(rooms ?? Array.Empty<string>());
            _placements.Clear();
            var count = ids?.Length ?? 0;
            for (var i = 0; i < count; i++)
            {
                _placements.Add(new BuildPlacement(ids[i], items[i], xs[i], zs[i], rots[i]));
            }

            _inventory.Clear();
            _inventory.AddRange(inventory ?? Array.Empty<string>());
            ApplyScene();
            Changed?.Invoke();
        }

        [ObserversRpc(BufferLast = true, RunLocally = false)]
        private void RpcTiers(string[] ids, int[] tiers, int defaultTier)
        {
            if (Tiers != null)
            {
                return;
            }

            _clientTiers.Clear();
            var pairs = new List<KeyValuePair<string, int>>();
            var count = Math.Min(ids?.Length ?? 0, tiers?.Length ?? 0);
            for (var i = 0; i < count; i++)
            {
                _clientTiers[ids[i]] = tiers[i];
                pairs.Add(new KeyValuePair<string, int>(ids[i], tiers[i]));
            }

            _clientTierDefault = defaultTier;
            VenueTierState.Set(pairs, defaultTier);
            Changed?.Invoke();
        }

        private void OnTiersChanged()
        {
            VenueTierState.Set(Tiers.Tiers, Tiers.DefaultTier);
            Changed?.Invoke();
            if (!IsServerInitialized)
            {
                return;
            }

            var ids = new string[Tiers.Tiers.Count];
            var values = new int[ids.Length];
            var i = 0;
            foreach (var pair in Tiers.Tiers)
            {
                ids[i] = pair.Key;
                values[i++] = pair.Value;
            }

            RpcTiers(ids, values, Tiers.DefaultTier);
        }

        [ObserversRpc(RunLocally = false)]
        private void RpcGhost(string itemId, int x, int z, int rotation, bool valid)
        {
            if (Build == null)
            {
                DrawGhost(itemId, x, z, rotation, valid);
            }
        }

        private void OnBuildChanged()
        {
            ApplyScene();
            Changed?.Invoke();
            if (!IsServerInitialized)
            {
                return;
            }

            var placements = Build.Placements;
            var ids = new int[placements.Count];
            var items = new string[placements.Count];
            var xs = new int[placements.Count];
            var zs = new int[placements.Count];
            var rots = new int[placements.Count];
            for (var i = 0; i < placements.Count; i++)
            {
                ids[i] = placements[i].Id;
                items[i] = placements[i].ItemId;
                xs[i] = placements[i].X;
                zs[i] = placements[i].Z;
                rots[i] = placements[i].Rotation;
            }

            RpcSnapshot(Build.OpenDay, ToArray(Build.OpenRooms), ids, items, xs, zs, rots, ToArray(Build.Inventory));
        }

        private void OnOrderOpened(OrderOpened e)
        {
            if (e.Placeable)
            {
                Build.AddToInventory(e.ItemId, Math.Max(1, e.Quantity));
            }
        }

        // ---- Sahne ----

        private void ApplyScene()
        {
            _roomsDirty = true;
            ApplyRooms();
            ApplyItems();
        }

        private void ApplyItems()
        {
            if (_config == null)
            {
                return;
            }

            if (_itemsRoot == null)
            {
                _itemsRoot = new GameObject("Build_Items").transform;
                _itemsRoot.SetParent(transform, false);
                _itemsRoot.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            }

            var alive = new HashSet<int>();
            foreach (var placement in Placements)
            {
                var entry = _config.FindItem(placement.ItemId);
                if (entry == null)
                {
                    continue;
                }

                alive.Add(placement.Id);
                if (!_visuals.TryGetValue(placement.Id, out var visual) || visual == null)
                {
                    visual = BuildItemVisual.Create(_itemsRoot, placement.Id, entry);
                    _visuals[placement.Id] = visual;
                    _navigationDirty = true;
                }

                if (visual.Place(_config, entry, placement))
                {
                    _navigationDirty = true;
                }
            }

            var dead = new List<int>();
            foreach (var pair in _visuals)
            {
                if (!alive.Contains(pair.Key))
                {
                    dead.Add(pair.Key);
                }
            }

            foreach (var id in dead)
            {
                if (_visuals[id] != null)
                {
                    Destroy(_visuals[id].gameObject);
                }

                _visuals.Remove(id);
                _navigationDirty = true;
            }
        }

        /// <summary>Açılan odanın duvarını kapatır, odayı etkinleştirir. Alt sahneler sonradan yüklenebilir: bulunamazsa yeniden dener.</summary>
        private void ApplyRooms()
        {
            if (!_roomsDirty || _config == null)
            {
                return;
            }

            var missing = false;
            var opened = new List<string>();
            foreach (var room in _config.RoomEntries)
            {
                if (room == null || string.IsNullOrEmpty(room.id))
                {
                    continue;
                }

                var open = IsRoomOpen(room.id);
                var roomObject = FindSceneObject(VenueRooms.RoomObjectName(room.id));
                var wall = FindSceneObject(VenueRooms.WallObjectName(room.id));
                if (roomObject == null || wall == null)
                {
                    missing |= open;
                    continue;
                }

                if (open)
                {
                    opened.Add(room.id);
                }

                if (roomObject.activeSelf != open || wall.activeSelf == open)
                {
                    roomObject.SetActive(open);
                    wall.SetActive(!open);
                    _navigationDirty = true;
                }
            }

            VenueRoomState.Set(opened);
            _roomsDirty = missing;
        }

        private void LateUpdate()
        {
            if (_roomsDirty && Time.unscaledTime >= _roomRetry)
            {
                _roomRetry = Time.unscaledTime + 1f;
                ApplyRooms();
            }

            if (_navigationDirty && IsHost && _navigation != null)
            {
                _navigationDirty = false;
                Physics.SyncTransforms();
                _navigation.RebuildNavigation();
            }
        }

        private void DrawGhost(string itemId, int x, int z, int rotation, bool valid)
        {
            var entry = _config != null && !string.IsNullOrEmpty(itemId) ? _config.FindItem(itemId) : null;
            if (entry == null)
            {
                if (_ghost != null)
                {
                    _ghost.SetActive(false);
                }

                return;
            }

            if (_ghost == null)
            {
                _ghost = GameObject.CreatePrimitive(PrimitiveType.Cube);
                _ghost.name = "Build_Ghost";
                Destroy(_ghost.GetComponent<Collider>());
                _ghost.transform.SetParent(transform, false);
                var renderer = _ghost.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (_ghostMaterial != null)
                {
                    renderer.sharedMaterial = _ghostMaterial;
                }

                _block = new MaterialPropertyBlock();
            }

            _ghost.SetActive(true);
            BuildItemVisual.Pose(_ghost.transform, _config, entry, new BuildPlacement(0, itemId, x, z, rotation));
            var color = valid ? _config.GhostValid : _config.GhostInvalid;
            _block.SetColor("_BaseColor", color);
            _block.SetColor("_Color", color);
            _ghost.GetComponent<MeshRenderer>().SetPropertyBlock(_block);
        }

        private static GameObject FindSceneObject(string name)
        {
            foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (t.name == name && t.gameObject.scene.IsValid())
                {
                    return t.gameObject;
                }
            }

            return null;
        }

        private static string[] ToArray(IReadOnlyList<string> list)
        {
            var array = new string[list.Count];
            for (var i = 0; i < list.Count; i++)
            {
                array[i] = list[i];
            }

            return array;
        }

        private void Unbind()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
            if (Build != null)
            {
                Build.Changed -= OnBuildChanged;
            }

            if (Tiers != null)
            {
                Tiers.Changed -= OnTiersChanged;
            }

            Build = null;
            Tiers = null;
            Saveable = null;
            VenueTierState.Reset();
            VenueRoomState.Reset();
        }

        private void OnDestroy() => Unbind();
    }

    /// <summary>Hücrelerde gridin bilmediği fiziksel engel (masa, makine, tezgah, duvar) var mı? Oyuncu, NPC ve hareketli cisim sayılmaz.</summary>
    public sealed class PhysicsBuildObstacles : IBuildObstacles
    {
        private readonly BuildConfig _config;
        private readonly Collider[] _hits = new Collider[32];

        public PhysicsBuildObstacles(BuildConfig config)
        {
            _config = config;
        }

        public bool IsBlocked(CellRect cells, int ignorePlacementId)
        {
            var size = _config.CellSize;
            var height = _config.ObstacleHeight;
            var min = new Vector3(cells.MinX * size, height.x, cells.MinZ * size);
            var max = new Vector3(cells.MaxX * size, height.y, cells.MaxZ * size);
            // Hücre kenarına değen komşu duvar sayılmasın.
            var half = (max - min) * 0.5f - new Vector3(0.02f, 0f, 0.02f);
            var count = Physics.OverlapBoxNonAlloc((min + max) * 0.5f, half, _hits, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                if (Counts(_hits[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Counts(Collider hit)
        {
            if (hit == null || hit is CharacterController)
            {
                return false;
            }

            if (hit.attachedRigidbody != null && !hit.attachedRigidbody.isKinematic)
            {
                return false;
            }

            return hit.GetComponentInParent<BuildItemVisual>() == null
                   && hit.GetComponentInParent<NavMeshAgent>() == null
                   && hit.GetComponentInParent<CharacterController>() == null;
        }
    }
}
