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
    /// Çeteyi sahneye bağlar. Host'ta <see cref="GangDirector"/>'ı kurar; çete gelince lideri ve çetecileri sokakta doğurur
    /// (ağ nesneleri): lider tezgaha, çeteciler kapı içine yürür. Lider varınca söze başlar, para zarfı tezgaha konur. Cümleleri
    /// balona yazar, karşılaşma bitince çeteyi çıkarıp kaldırır. Karar vermez.
    /// </summary>
    public sealed class GangController : MonoBehaviour
    {
        public const string LineDemand = "gang.leader.demand";
        public const string LineFight = "gang.leader.fight";
        public const string LinePaid = "gang.leader.paid";
        public const string LineTook = "gang.leader.took";
        public const string LineBeaten = "gang.leader.beaten";

        [SerializeField] private GangConfig _config;
        [Tooltip("Lider: GangChoiceTarget (Refuse, \"Defol\") + GangLeader + balon.")]
        [SerializeField] private GangChoiceTarget _leaderPrefab;
        [Tooltip("Tezgaha konan para zarfı: GangChoiceTarget (Pay, \"Öde\").")]
        [SerializeField] private GangChoiceTarget _payPrefab;
        [Tooltip("Çeteci: GangMember + Combat'ın CombatBody'si.")]
        [SerializeField] private GangMember _memberPrefab;
        [Tooltip("Liderin durduğu yer (tezgah önü, çamaşırhaneci karşısında).")]
        [SerializeField] private Transform _leaderSpot;
        [Tooltip("Zarfın durduğu yer (tezgah üstü).")]
        [SerializeField] private Transform _paySpot;
        [Tooltip("Çetecilerin beklediği yerler (kapı içi). Az ise sırayla tekrar kullanılır.")]
        [SerializeField] private Transform[] _memberSpots = new Transform[0];
        [Tooltip("Çetenin geldiği ve çıkıp gittiği yer (kapı dışı).")]
        [SerializeField] private Transform _exitSpot;

        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private readonly List<GangMember> _members = new List<GangMember>();
        private readonly List<PlayerId> _players = new List<PlayerId>();
        private NetworkManager _manager;
        private GangChoiceTarget _leader;
        private GangChoiceTarget _pay;
        private GangLeader _leaderBody;
        private IRoleService _roles;
        private int _demand;
        private float _despawnLeft = -1f;
        private float _walkLeft = -1f;
        private float _takeLeft = -1f;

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
            if (_walkLeft < 0f)
            {
                Director?.Tick(Time.deltaTime); // Karar süresi lider söze başlayınca işler.
            }

            Wrecking?.Tick(Time.deltaTime);
            if (_walkLeft >= 0f)
            {
                _walkLeft -= Time.deltaTime;
                if (_walkLeft < 0f || _leaderBody == null || _leaderBody.AtCounter)
                {
                    Demand();
                }
            }

            if (_takeLeft >= 0f)
            {
                _takeLeft -= Time.deltaTime;
                if (_takeLeft < 0f)
                {
                    RemoveEnvelope();
                }
            }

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
            _demand = e.Demand;
            var leaderSpot = PoseOf(_leaderSpot);
            _leader = SpawnChoice(_leaderPrefab, Entrance(0, leaderSpot));
            _leaderBody = _leader != null ? _leader.GetComponent<GangLeader>() : null;
            _leaderBody?.WalkTo(leaderSpot);
            _walkLeft = _config.LeaderWalkSeconds;

            for (var i = 0; i < e.MemberCount && _memberPrefab != null; i++)
            {
                var post = PoseOf(_memberSpots.Length > 0 ? _memberSpots[i % _memberSpots.Length] : null);
                var at = Entrance(i + 1, post);
                var member = Instantiate(_memberPrefab, at.position, at.rotation);
                Spawn(member.gameObject);
                member.Setup(Director, _config, IsBrawler);
                member.SetPost(post);
                member.SetWrecking(Wrecking, MachinePose);
                if (_exitSpot != null)
                {
                    member.SetThrownExit(_exitSpot.position);
                }

                _members.Add(member);
            }
        }

        /// <summary>Sokaktaki yeri: lider ortada, çeteciler iki yanında; gideceği yere bakar.</summary>
        private Pose Entrance(int index, Pose post)
        {
            var side = (index + 1) / 2 * (index % 2 == 0 ? 1f : -1f);
            var door = PoseOf(_exitSpot);
            var at = door.position + door.rotation * Vector3.right * (side * _config.EntranceGap);
            var way = post.position - at;
            way.y = 0f;
            return new Pose(at, way.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(way) : post.rotation);
        }

        private Pose PoseOf(Transform spot)
        {
            spot = spot != null ? spot : transform;
            return new Pose(spot.position, spot.rotation);
        }

        /// <summary>Lider tezgahta: haracı söyler, zarf tezgaha konur, seçim açılır.</summary>
        private void Demand()
        {
            _walkLeft = -1f;
            _pay = SpawnChoice(_payPrefab, PoseOf(_paySpot != null ? _paySpot : _leaderSpot));
            _pay?.SetOpen(true);
            _leader?.SetOpen(true);
            _leader?.SetLine(LineDemand, _demand);
        }

        private void RemoveEnvelope()
        {
            _takeLeft = -1f;
            if (_pay != null)
            {
                Despawn(_pay.gameObject);
                _pay = null;
            }
        }

        private void OnFightStarted()
        {
            _walkLeft = -1f;
            _leader?.SetOpen(false);
            _leader?.SetLine(LineFight, Director != null ? Director.LossTake : 0);
            RemoveEnvelope();
        }

        private void OnResolved(GangResolved e)
        {
            _walkLeft = -1f;
            _leader?.SetOpen(false);
            _pay?.SetOpen(false);
            var line = e.Outcome == GangOutcome.Paid ? LinePaid : e.Outcome == GangOutcome.FightLost ? LineTook : LineBeaten;
            _leader?.SetLine(line, e.AmountTaken);

            var exit = PoseOf(_exitSpot).position;
            if (_leaderBody != null)
            {
                _leaderBody.Leave(exit, _pay != null ? _pay.transform.position : (Vector3?)null);
                _takeLeft = _leaderBody.TakeReachSeconds;
            }

            foreach (var member in _members)
            {
                if (member != null)
                {
                    member.Leave(exit);
                }
            }

            _despawnLeft = _config.LeaveSeconds;
        }

        private GangChoiceTarget SpawnChoice(GangChoiceTarget prefab, Pose at)
        {
            if (prefab == null)
            {
                return null;
            }

            var target = Instantiate(prefab, at.position, at.rotation);
            target.Setup(Choose);
            Spawn(target.gameObject);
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
            _despawnLeft = _walkLeft = _takeLeft = -1f;
            for (var i = _spawned.Count - 1; i >= 0; i--)
            {
                Despawn(_spawned[i]);
            }

            _spawned.Clear();
            _members.Clear();
            _leader = null;
            _leaderBody = null;
            _pay = null;
        }
    }
}
