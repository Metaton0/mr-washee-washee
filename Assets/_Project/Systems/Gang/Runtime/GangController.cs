using System;
using System.Collections.Generic;
using FishNet;
using FishNet.Managing;
using MrWashee.Economy;
using MrWashee.Player;
using MrWashee.Shared;
using UnityEngine;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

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

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private readonly List<GangMember> _members = new List<GangMember>();
        private readonly List<PlayerId> _players = new List<PlayerId>();
        private NetworkManager _manager;
        private GangChoiceTarget _leader;
        private GangChoiceTarget _pay;
        private IRoleService _roles;
        private float _despawnLeft = -1f;

        /// <summary>Host'ta çete mantığı; istemcide null.</summary>
        public GangDirector Director { get; private set; }

        /// <summary>Host'ta kayıt kaynağı (Save sistemine verilir); istemcide null.</summary>
        public GangSaveable Saveable { get; private set; }

        /// <summary>Host'ta kavgada makine devirme (docs/11); istemcide null.</summary>
        public GangWrecking Wrecking { get; private set; }

        private IKnockableMachines _machines;
        private readonly List<Transform> _machineSlots = new List<Transform>();

        /// <summary>Host: devrilebilecek makineler (oturum bağlar; Machines). <see cref="Bind"/>'dan önce ya da sonra çağrılabilir.</summary>
        public void UseMachines(IKnockableMachines machines)
        {
            _machines = machines;
            if (Wrecking != null)
            {
                Wrecking.Machines = machines;
            }
        }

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
            Wrecking = new GangWrecking(_config.WreckSettings, bus) { Machines = _machines };
            _subscriptions.Add(bus.Subscribe<GangArrived>(OnArrived));
            _subscriptions.Add(bus.Subscribe<GangFightStarted>(_ => OnFightStarted()));
            _subscriptions.Add(bus.Subscribe<GangResolved>(OnResolved));
        }

        private void Update()
        {
            Director?.Tick(Time.deltaTime);
            Wrecking?.Tick(Time.deltaTime);
            if (_despawnLeft >= 0f)
            {
                _despawnLeft -= Time.deltaTime;
                if (_despawnLeft < 0f)
                {
                    DespawnAll();
                }
            }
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
            Wrecking?.Dispose();
            Wrecking = null;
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

        /// <summary>
        /// Makinenin yeri: <c>MachineSlot_N</c> (makine sırası N-1). Mekan alt sahnelerdedir, o yüzden yüklü bütün sahnelere
        /// bakılır. Bulunamazsa <c>null</c>.
        /// </summary>
        private Pose? MachinePose(int machineIndex)
        {
            if (_machineSlots.Count == 0)
            {
                FindMachineSlots();
            }

            return machineIndex >= 0 && machineIndex < _machineSlots.Count && _machineSlots[machineIndex] != null
                ? new Pose(_machineSlots[machineIndex].position, _machineSlots[machineIndex].rotation)
                : (Pose?)null;
        }

        private void FindMachineSlots()
        {
            _machineSlots.Clear();
            var prefix = _config != null ? _config.MachineSlotPrefix : null;
            if (string.IsNullOrEmpty(prefix))
            {
                return;
            }

            var byNumber = new SortedDictionary<int, Transform>();
            for (var s = 0; s < UnitySceneManager.sceneCount; s++)
            {
                var scene = UnitySceneManager.GetSceneAt(s);
                if (!scene.isLoaded)
                {
                    continue;
                }

                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name.StartsWith(prefix, StringComparison.Ordinal)
                            && int.TryParse(t.name.Substring(prefix.Length), out var number) && number >= 1
                            && !byNumber.ContainsKey(number))
                        {
                            byNumber[number] = t;
                        }
                    }
                }
            }

            foreach (var pair in byNumber)
            {
                while (_machineSlots.Count < pair.Key - 1)
                {
                    _machineSlots.Add(null);
                }

                _machineSlots.Add(pair.Value);
            }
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
                member.SetWrecking(Wrecking, MachinePose);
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
