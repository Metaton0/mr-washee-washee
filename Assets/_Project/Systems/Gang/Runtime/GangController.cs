using System;
using System.Collections.Generic;
using FishNet;
using FishNet.Managing;
using MrWashee.Customers;
using MrWashee.Economy;
using MrWashee.Player;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Gang
{
    /// <summary>
    /// Çeteyi sahneye bağlar. Host'ta <see cref="GangDirector"/>'ı kurar; çete gelince lideri ve para zarfını tezgaha,
    /// çetecileri kapıya doğurur (ağ nesneleri), cümleleri balona yazar, karşılaşma bitince çeteyi çıkarıp kaldırır. Karar vermez.
    /// </summary>
    public sealed class GangController : MonoBehaviour
    {
        public const string LineDemand = "gang.leader.demand";
        public const string LineFight = "gang.leader.fight";
        public const string LinePaid = "gang.leader.paid";
        public const string LineTook = "gang.leader.took";
        public const string LineBeaten = "gang.leader.beaten";

        [SerializeField] private GangConfig _config;
        [Tooltip("Lider: GangChoiceTarget (Refuse, \"Defol\") + balon.")]
        [SerializeField] private GangChoiceTarget _leaderPrefab;
        [Tooltip("Tezgaha konan para zarfı: GangChoiceTarget (Pay, \"Öde\").")]
        [SerializeField] private GangChoiceTarget _payPrefab;
        [Tooltip("Çeteci: GangMember + Combat'ın CombatBody'si.")]
        [SerializeField] private GangMember _memberPrefab;
        [Tooltip("Liderin durduğu yer (tezgah önü, çamaşırhaneci karşısında).")]
        [SerializeField] private Transform _leaderSpot;
        [Tooltip("Zarfın durduğu yer (tezgah üstü).")]
        [SerializeField] private Transform _paySpot;
        [Tooltip("Çetecilerin doğduğu yerler (kapı içi). Az ise sırayla tekrar kullanılır.")]
        [SerializeField] private Transform[] _memberSpots = new Transform[0];
        [Tooltip("Çetenin çıkıp gittiği yer (kapı dışı).")]
        [SerializeField] private Transform _exitSpot;

        [Tooltip("Oturum bağlayıcısı Bind çağırmadıysa (ör. Mekanı gez) host kendi bağlanır: olay yolu CustomerDirector'dan, kasa bundan.")]
        [SerializeField] private EconomyConfig _economy;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private readonly List<GangMember> _members = new List<GangMember>();
        private readonly List<PlayerId> _players = new List<PlayerId>();
        private NetworkManager _manager;
        private GangChoiceTarget _leader;
        private GangChoiceTarget _pay;
        private IRoleService _roles;
        private float _despawnLeft = -1f;
        private float _autoBindTimer;

        /// <summary>Host'ta çete mantığı; istemcide null.</summary>
        public GangDirector Director { get; private set; }

        /// <summary>Host'ta kayıt kaynağı (Save sistemine verilir); istemcide null.</summary>
        public GangSaveable Saveable { get; private set; }

        /// <summary>Oturuma bağlar. Yalnızca host'ta mantık kurulur. <paramref name="roles"/> kavgacıyı bulmak için (yoksa herkes eşit).</summary>
        public void Bind(EventBus bus, Treasury treasury, IRoleService roles, bool isHost)
        {
            if (bus == null)
            {
                throw new ArgumentNullException(nameof(bus));
            }

            Unbind();
            if (!isHost || _config == null || treasury == null)
            {
                return;
            }

            _roles = roles;
            Director = _config.CreateDirector(bus, treasury, CurrentPlayers);
            Saveable = new GangSaveable(Director);
            _subscriptions.Add(bus.Subscribe<GangArrived>(OnArrived));
            _subscriptions.Add(bus.Subscribe<GangFightStarted>(_ => OnFightStarted()));
            _subscriptions.Add(bus.Subscribe<GangResolved>(OnResolved));
        }

        private void Update()
        {
            if (Director == null)
            {
                TryAutoBind();
            }

            Director?.Tick(Time.deltaTime);
            if (_despawnLeft >= 0f)
            {
                _despawnLeft -= Time.deltaTime;
                if (_despawnLeft < 0f)
                {
                    DespawnAll();
                }
            }
        }

        private void TryAutoBind()
        {
            _autoBindTimer -= Time.unscaledDeltaTime;
            if (_autoBindTimer > 0f || _economy == null)
            {
                return;
            }

            _autoBindTimer = 1f;
            _manager = _manager != null ? _manager : InstanceFinder.NetworkManager;
            var customers = FindFirstObjectByType<CustomerDirector>();
            if (_manager == null || !_manager.IsServerStarted || customers == null || customers.Bus == null)
            {
                return;
            }

            IRoleService roles = null;
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (behaviour is IRoleService found)
                {
                    roles = found;
                    break;
                }
            }

            Bind(customers.Bus, _economy.CreateTreasury(customers.Bus, true), roles, true);
        }

        private void OnDestroy() => Unbind();

        private void Unbind()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
            DespawnAll();
            Director?.Dispose();
            Director = null;
            Saveable = null;
            _roles = null;
        }

        private IReadOnlyCollection<PlayerId> CurrentPlayers()
        {
            _players.Clear();
            foreach (var avatar in FindObjectsByType<PlayerAvatar>(FindObjectsSortMode.None))
            {
                if (!_players.Contains(avatar.Id))
                {
                    _players.Add(avatar.Id);
                }
            }

            return _players;
        }

        private bool IsBrawler(PlayerId player) => _roles != null && _roles.GetRole(player) == RoleId.Brawler;

        private bool Choose(GangChoice choice, PlayerId actor) =>
            Director != null && (choice == GangChoice.Pay ? Director.Pay(actor) : Director.Refuse(actor));

        private void OnArrived(GangArrived e)
        {
            DespawnAll();
            _leader = SpawnChoice(_leaderPrefab, _leaderSpot);
            _pay = SpawnChoice(_payPrefab, _paySpot != null ? _paySpot : _leaderSpot);
            _leader?.SetLine(LineDemand, e.Demand);

            for (var i = 0; i < e.MemberCount && _memberPrefab != null; i++)
            {
                var spot = _memberSpots.Length > 0 ? _memberSpots[i % _memberSpots.Length] : transform;
                var member = Instantiate(_memberPrefab, spot.position, spot.rotation);
                Spawn(member.gameObject);
                member.Setup(Director, _config, IsBrawler);
                if (_exitSpot != null)
                {
                    member.SetThrownExit(_exitSpot.position);
                }

                _members.Add(member);
            }
        }

        private void OnFightStarted()
        {
            _leader?.SetOpen(false);
            _leader?.SetLine(LineFight, Director != null ? Director.LossTake : 0);
            if (_pay != null)
            {
                Despawn(_pay.gameObject);
                _pay = null;
            }
        }

        private void OnResolved(GangResolved e)
        {
            _leader?.SetOpen(false);
            _pay?.SetOpen(false);
            var line = e.Outcome == GangOutcome.Paid ? LinePaid : e.Outcome == GangOutcome.FightLost ? LineTook : LineBeaten;
            _leader?.SetLine(line, e.AmountTaken);

            var exit = _exitSpot != null ? _exitSpot.position : transform.position;
            foreach (var member in _members)
            {
                if (member != null)
                {
                    member.Leave(exit);
                }
            }

            _despawnLeft = _config.LeaveSeconds;
        }

        private GangChoiceTarget SpawnChoice(GangChoiceTarget prefab, Transform spot)
        {
            if (prefab == null)
            {
                return null;
            }

            spot = spot != null ? spot : transform;
            var target = Instantiate(prefab, spot.position, spot.rotation);
            target.Setup(Choose);
            Spawn(target.gameObject);
            target.SetOpen(true);
            return target;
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

        private void Despawn(GameObject go)
        {
            if (go == null)
            {
                return;
            }

            _spawned.Remove(go);
            if (_manager != null && _manager.IsServerStarted)
            {
                _manager.ServerManager.Despawn(go);
            }
            else if (Application.isPlaying)
            {
                Destroy(go);
            }
            else
            {
                DestroyImmediate(go);
            }
        }

        private void DespawnAll()
        {
            _despawnLeft = -1f;
            for (var i = _spawned.Count - 1; i >= 0; i--)
            {
                Despawn(_spawned[i]);
            }

            _spawned.Clear();
            _members.Clear();
            _leader = null;
            _pay = null;
        }
    }
}
