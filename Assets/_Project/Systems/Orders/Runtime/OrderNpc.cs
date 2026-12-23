using FishNet.Object;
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
    /// Kurye: sokaktan teslim noktasına yürür, paketi bırakır (<see cref="OrdersController.CourierArrived"/>), çıkışa döner.
    /// Hırsız: pakete yürür, kapar (<see cref="OrdersController.TrySteal"/>), sokağın ucuna kaçar. Paketi taşırken yere serilirse paket düşer
    /// (<see cref="OrdersController.ThiefDropped"/>); kalkınca elleri boş kaçar. Paketle uca ulaşırsa kayıp (<see cref="OrdersController.ThiefEscaped"/>).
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
            Carrying,
            Leaving
        }

        [SerializeField] private NpcRole _role;
        [SerializeField] private NavMeshAgent _agent;
        [SerializeField] private string _typeId = "courier";

        private OrdersController _controller;
        private OrdersConfig _config;
        private CombatBody _body;
        private int _orderId;
        private Vector3 _target;
        private Vector3 _exit;
        private Phase _phase;
        private float _elapsed;
        private float _despawnLeft = -1f;

        public int NpcId => ObjectId;

        public string TypeId => _typeId;

        public NpcRole Role => _role;

        public int OrderId => _orderId;

        public bool IsCarrying => _phase == Phase.Carrying;

        /// <summary>Paketin taşındığı nokta (dünya).</summary>
        public Vector3 CarryPoint => transform.position + Vector3.up * (_config != null ? _config.CarryHeight : 1f) + transform.forward * 0.35f;

        /// <summary>Host: doğduktan sonra görevi verir. <paramref name="target"/> kuryede teslim noktası, hırsızda paketin yeri.</summary>
        public void Setup(OrdersController controller, OrdersConfig config, int orderId, Vector3 target, Vector3 exit)
        {
            _controller = controller;
            _config = config;
            _orderId = orderId;
            _target = target;
            _exit = exit;
            _phase = Phase.ToTarget;
            _elapsed = 0f;
            _body = GetComponent<CombatBody>();
            _agent = _agent != null ? _agent : GetComponent<NavMeshAgent>();
            if (_agent != null && IsServerInitialized)
            {
                // Prefab'da kapalı (istemcide NavMesh yok); yürütmeyi yalnızca host yapar.
                _agent.enabled = true;
                _agent.Warp(transform.position);
                _agent.speed = _role == NpcRole.Courier ? config.CourierSpeed : config.ThiefWalkSpeed;
                Go(_target);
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
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.speed = _config != null ? _config.ThiefRunSpeed : _agent.speed;
            }

            Go(_exit);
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
                if (_phase == Phase.Carrying && _body.IsDown)
                {
                    _controller.ThiefDropped(this);
                    _phase = Phase.Leaving;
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
                    if (_role == NpcRole.Thief)
                    {
                        Go(_target);
                    }

                    if (Arrived(_target))
                    {
                        Reach();
                    }
                    else if (_elapsed > _config.NpcGiveUpSeconds)
                    {
                        if (_role == NpcRole.Courier)
                        {
                            // Yolu yoksa olduğu yere bırakır: paket her durumda gelir.
                            Reach();
                        }
                        else
                        {
                            Leave();
                        }
                    }

                    break;
                case Phase.Carrying:
                    Go(_exit);
                    if (Arrived(_exit))
                    {
                        _controller.ThiefEscaped(this);
                        _phase = Phase.Idle;
                        _despawnLeft = _config.DespawnSeconds;
                    }

                    break;
                case Phase.Leaving:
                    Go(_exit);
                    if (Arrived(_exit) || _elapsed > _config.NpcGiveUpSeconds)
                    {
                        _phase = Phase.Idle;
                        _despawnLeft = _config.DespawnSeconds;
                    }

                    break;
            }
        }

        private void Reach()
        {
            if (_role == NpcRole.Courier)
            {
                _controller.CourierArrived(this);
                Leave();
                return;
            }

            if (_controller.TrySteal(this))
            {
                _phase = Phase.Carrying;
                _elapsed = 0f;
                _agent.speed = _config.ThiefRunSpeed;
                Go(_exit);
            }
            else
            {
                Leave();
            }
        }

        private bool Arrived(Vector3 point)
        {
            var flat = transform.position - point;
            flat.y = 0f;
            return flat.magnitude <= _config.ReachDistance;
        }

        private void Go(Vector3 point)
        {
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh && (_agent.destination - point).sqrMagnitude > 0.04f)
            {
                _agent.SetDestination(point);
            }
        }
    }
}
