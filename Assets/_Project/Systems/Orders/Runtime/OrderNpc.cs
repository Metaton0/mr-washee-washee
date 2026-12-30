using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Combat;
using MrWashee.Shared;
using UnityEngine;
using UnityEngine.AI;

namespace MrWashee.Orders
{
    /// <summary>
    /// Kurye ya da hırsız (greybox, docs/26 §4). Yürütmeyi yalnızca host yapar (NavMesh). Vurulması, yere serilmesi ve
    /// tutulması <c>Combat</c>'ın bedenidir (aynı prefab'da <see cref="CombatBody"/>); kimliğini <see cref="INpcIdentity"/> verir.
    /// </summary>
    /// <remarks>
    /// Kurye: koliyi iki eliyle sokaktan teslim noktasına taşır, önüne bırakır (<see cref="OrdersController.CourierArrived"/>), çıkışa döner.
    /// Yolda yere serilirse koli düşer; kalkınca gidip alır, yoluna devam eder.
    /// Hırsız: pakete yürür, eğilip kapar (<see cref="OrdersController.TrySteal"/>), sokağın ucuna kaçar. Paketi taşırken yere serilirse paket düşer
    /// (<see cref="OrdersController.ThiefDropped"/>); kalkınca elleri boş kaçar. Paketle uca ulaşırsa kayıp (<see cref="OrdersController.ThiefEscaped"/>).
    /// Ellerini her makinede <see cref="OrderHands"/> oynatır.
    /// </remarks>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class OrderNpc : NetworkBehaviour, INpcIdentity
    {
        public enum NpcRole : byte
        {
            Courier,
            Thief
        }

        private enum Phase
        {
            Idle,
            ToTarget,

            /// <summary>Paketin önünde: eğilip bırakıyor ya da kaldırıyor.</summary>
            Handling,
            Carrying,
            Leaving
        }

        /// <summary>Durduğu yer bundan az şaşarsa varmış sayılır (m).</summary>
        private const float StandSlack = 0.05f;

        [SerializeField] private NpcRole _role;
        [SerializeField] private NavMeshAgent _agent;
        [SerializeField] private string _typeId = "courier";

        // Eller için (OrderHands): koliyle ne yapıyor, koli yerde nerede.
        private readonly SyncVar<Vector3> _boxSpot = new SyncVar<Vector3>(Vector3.zero);
        private readonly SyncVar<Quaternion> _boxTurn = new SyncVar<Quaternion>(Quaternion.identity);
        private readonly SyncVar<byte> _act = new SyncVar<byte>((byte)BoxAct.None);

        private OrdersController _controller;
        private OrdersConfig _config;
        private OrderHands _hands;
        private CombatBody _body;
        private int _orderId;
        private Vector3 _target;
        private Vector3 _exit;
        private int _escapeAttempt;
        private Phase _phase;
        private bool _hasPackage;
        private float _elapsed;
        private float _handled;
        private float _pause;
        private float _despawnLeft = -1f;

        public int NpcId => ObjectId;

        public string TypeId => _typeId;

        public NpcRole Role => _role;

        public int OrderId => _orderId;

        /// <summary>Host: hırsız paketi kaptı mı.</summary>
        public bool IsCarrying => _hasPackage;

        /// <summary>Host: kuryenin paketi bırakacağı yer; bıraktıysa <c>null</c>.</summary>
        public Vector3? DropSpot => _role == NpcRole.Courier && _phase != Phase.Leaving && _phase != Phase.Idle ? _target : (Vector3?)null;

        /// <summary>Koliyle ne yapıyor (her makinede).</summary>
        public BoxAct Act => (BoxAct)_act.Value;

        /// <summary>Kolinin yerdeki ortası: bırakılacağı ya da alındığı yer (dünya).</summary>
        public Pose BoxOnGround => new Pose(_boxSpot.Value, _boxTurn.Value);

        /// <summary>Host: doğduktan sonra görevi verir. <paramref name="target"/> kuryede teslim noktası, hırsızda paketin yeri.</summary>
        public void Setup(OrdersController controller, OrdersConfig config, int orderId, Vector3 target, Vector3 exit)
        {
            _controller = controller;
            _config = config;
            _orderId = orderId;
            _target = target;
            _exit = exit;
            _escapeAttempt = 0;
            _phase = Phase.ToTarget;
            _elapsed = 0f;
            _body = GetComponent<CombatBody>();
            _hands = GetComponent<OrderHands>();
            _act.Value = (byte)(_role == NpcRole.Courier ? BoxAct.Carry : BoxAct.None);
            _agent = _agent != null ? _agent : GetComponent<NavMeshAgent>();
            if (_agent != null && IsServerInitialized)
            {
                // Prefab'da kapalı (istemcide NavMesh yok); yürütmeyi yalnızca host yapar.
                _agent.enabled = true;
                _agent.Warp(transform.position);
                _agent.speed = _role == NpcRole.Courier ? config.CourierSpeed : config.ThiefWalkSpeed;
                _agent.stoppingDistance = 0f;
                Go(StandSpot);
            }
        }

        /// <summary>Host: hırsızın hedefi değişti (paket kıpırdadı).</summary>
        public void Retarget(Vector3 target)
        {
            if (_phase == Phase.ToTarget)
            {
                _target = target;
            }
        }

        /// <summary>Host: işi kalmadı (ör. paket alındı), çıkışa yürü.</summary>
        public void Leave()
        {
            if (_phase == Phase.Leaving)
            {
                return;
            }

            _phase = Phase.Leaving;
            _elapsed = 0f;
            _act.Value = (byte)BoxAct.None;
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
                _agent.speed = _config == null ? _agent.speed : _role == NpcRole.Courier ? _config.CourierSpeed : _config.ThiefRunSpeed;
            }
        }

        private void Update()
        {
            if (!IsServerInitialized || _controller == null || _config == null || _agent == null)
            {
                return;
            }

            if (_despawnLeft >= 0f)
            {
                _despawnLeft -= Time.deltaTime;
                if (_despawnLeft < 0f)
                {
                    _controller.Despawn(gameObject);
                }

                return;
            }

            var down = _body != null && (_body.IsDown || _body.State != CombatState.Standing);
            if (down)
            {
                if (_body.IsDown)
                {
                    Interrupt();
                }

                return;
            }

            if (!_agent.enabled || !_agent.isOnNavMesh)
            {
                return;
            }

            _elapsed += Time.deltaTime;
            switch (_phase)
            {
                case Phase.ToTarget:
                    if (AtBox())
                    {
                        Stop();
                        if (TurnTo(Goal))
                        {
                            BeginHandling();
                        }
                    }
                    else if (_elapsed > _config.NpcGiveUpSeconds)
                    {
                        if (Act == BoxAct.Dropped)
                        {
                            // Düşürdüğü koliye ulaşamıyor: paket orada kalır.
                            _controller.CourierArrived(this);
                            Leave();
                        }
                        else if (_role == NpcRole.Courier)
                        {
                            // Yolu yoksa olduğu yere bırakır: paket her durumda gelir.
                            _target = OpenSpot();
                            _elapsed = 0f;
                        }
                        else
                        {
                            Leave();
                        }
                    }
                    else
                    {
                        _agent.isStopped = false;
                        Go(StandSpot);
                    }

                    break;
                case Phase.Handling:
                    TickHandling();
                    break;
                case Phase.Carrying:
                    if (Arrived(_exit))
                    {
                        _controller.ThiefEscaped(this);
                        _hasPackage = false;
                        _act.Value = (byte)BoxAct.None;
                        _phase = Phase.Idle;
                        _despawnLeft = 0f; // Koliyle birlikte gider; eli boş sokakta dikilmesin.
                    }
                    else if (_elapsed > _config.NpcGiveUpSeconds)
                    {
                        _elapsed = 0f;
                        _exit = _controller.EscapePoint(_orderId, ++_escapeAttempt);
                        _agent.SetDestination(_exit);
                    }
                    else
                    {
                        Go(_exit);
                    }

                    break;
                case Phase.Leaving:
                    _pause -= Time.deltaTime;
                    if (_pause > 0f)
                    {
                        break; // Doğruluyor.
                    }

                    Go(_exit);
                    if (Arrived(_exit) || _elapsed > _config.NpcGiveUpSeconds)
                    {
                        _phase = Phase.Idle;
                        _despawnLeft = _config.DespawnSeconds;
                    }

                    break;
            }
        }

        /// <summary>Yürüdüğü koli yeri: teslim noktası ya da paket; kurye düşürdüyse kolinin yattığı yer.</summary>
        private Vector3 Goal => Act == BoxAct.Dropped ? _boxSpot.Value : _target;

        /// <summary>Paketin önünde duracağı yer.</summary>
        private Vector3 StandSpot => Goal + Flat(transform.position - Goal).normalized * _config.BoxDistance;

        /// <summary>Pakete uzanacağı yerde mi: tam önünde ya da yolun çıktığı en yakın yerde.</summary>
        private bool AtBox()
        {
            var gap = Flat(transform.position - Goal).magnitude;
            return gap <= _config.BoxDistance + StandSlack
                || (gap <= _config.ReachDistance && !_agent.pathPending && _agent.remainingDistance <= StandSlack);
        }

        private void BeginHandling()
        {
            var putDown = _role == NpcRole.Courier && Act != BoxAct.Dropped;
            var spot = _target;
            var turn = _hands.Box.rotation;
            if (putDown)
            {
                spot = OnFloor(spot);
            }
            else if (_role == NpcRole.Courier)
            {
                spot = _boxSpot.Value;
                turn = _boxTurn.Value;
            }
            else if (!_controller.TryFindPackage(_orderId, out spot, out turn))
            {
                Leave();
                return;
            }

            _boxSpot.Value = spot;
            _boxTurn.Value = turn;
            _act.Value = (byte)(putDown ? BoxAct.PutDown : BoxAct.PickUp);
            _handled = 0f;
            _phase = Phase.Handling;
        }

        private void TickHandling()
        {
            _handled += Time.deltaTime;
            if (_role == NpcRole.Thief && !_hasPackage && _handled >= _hands.Moves.GrabSeconds)
            {
                _hasPackage = _controller.TrySteal(this);
                if (!_hasPackage)
                {
                    Leave(); // Eli varmadan biri aldı.
                    return;
                }
            }

            if (_handled < _hands.Moves.SecondsOf(Act))
            {
                return;
            }

            if (Act == BoxAct.PutDown)
            {
                _controller.CourierArrived(this);
                SayDelivered();
                Leave();
                _pause = _hands.Moves.RiseSeconds;
                return;
            }

            _act.Value = (byte)BoxAct.Carry;
            _elapsed = 0f;
            _agent.isStopped = false;
            if (_role == NpcRole.Courier)
            {
                _phase = Phase.ToTarget; // Düşürdüğünü aldı, yoluna devam eder.
                return;
            }

            _phase = Phase.Carrying;
            _agent.speed = _config.ThiefRunSpeed;
        }

        private void SayDelivered()
        {
            var lines = _config.CourierLines;
            if (lines.Count > 0)
            {
                RpcSay(lines[Random.Range(0, lines.Count)]);
            }
        }

        [ObserversRpc(RunLocally = true)]
        private void RpcSay(string lineKey)
        {
            var config = _config != null ? _config : FindFirstObjectByType<OrdersController>()?.Config;
            if (config != null)
            {
                OrderBubble.Over(gameObject, Loc.Get(LocTables.Dialogue, lineKey), config.CourierSpeechHeight, config);
            }
        }

        /// <summary>Yere serildi: taşıdığı paket düşer; işi yarım kaldıysa kalkınca baştan yapar.</summary>
        private void Interrupt()
        {
            if (_hasPackage)
            {
                _hasPackage = false;
                _controller.ThiefDropped(this);
                Leave();
            }
            else if (_role == NpcRole.Courier && Act != BoxAct.None && Act != BoxAct.Dropped)
            {
                var box = _hands.Box;
                _boxSpot.Value = OnFloor(box.position);
                _boxTurn.Value = Quaternion.Euler(0f, box.rotation.eulerAngles.y, 0f);
                _act.Value = (byte)BoxAct.Dropped;
                _phase = Phase.ToTarget;
                _elapsed = 0f;
            }
            else if (_phase == Phase.Handling)
            {
                _act.Value = (byte)BoxAct.None;
                _phase = Phase.ToTarget;
            }
        }

        /// <summary>Koli burada yere konunca ortası.</summary>
        private Vector3 OnFloor(Vector3 spot) => new Vector3(spot.x, _hands.Floor + _hands.Moves.Size.y * 0.5f, spot.z);

        private void Stop()
        {
            _agent.isStopped = true;
            _agent.velocity = Vector3.zero;
        }

        private bool TurnTo(Vector3 point)
        {
            var to = Flat(point - transform.position);
            if (to.sqrMagnitude < 0.0001f)
            {
                return true;
            }

            var look = Quaternion.LookRotation(to);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, look, _config.TurnSpeed * Time.deltaTime);
            return Quaternion.Angle(transform.rotation, look) < 1f;
        }

        /// <summary>Yanındaki ilk açık yer (önce önü): paket duvarın içine konmaz.</summary>
        private Vector3 OpenSpot()
        {
            var ahead = transform.forward * _config.BoxDistance;
            for (var turn = 0f; turn < 360f; turn += 45f)
            {
                var spot = transform.position + Quaternion.Euler(0f, turn, 0f) * ahead;
                if (!_agent.Raycast(spot, out _))
                {
                    return spot;
                }
            }

            return transform.position + ahead;
        }

        private bool Arrived(Vector3 point) => Flat(transform.position - point).magnitude <= _config.ReachDistance;

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

        private void Go(Vector3 point)
        {
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh && (_agent.destination - point).sqrMagnitude > 0.04f)
            {
                _agent.SetDestination(point);
            }
        }
    }
}
