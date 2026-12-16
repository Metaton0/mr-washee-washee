using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;
using UnityEngine.AI;

namespace MrWashee.Customers
{
    /// <summary>
    /// Ağdaki müşteri kapsülü. Yürüme yalnızca host'ta (<see cref="NavMeshAgent"/>); istemci konumu
    /// <c>NetworkTransform</c>'dan, rengi <see cref="SyncVar{T}"/>'tan alır. Karar vermez: <c>CustomerDirector</c> yönetir.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class CustomerAgent : NetworkBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private Renderer _body;

        private readonly SyncVar<Color> _color = new SyncVar<Color>(Color.white);
        private NavMeshAgent _agent;
        private MaterialPropertyBlock _block;
        private Vector3 _destination;
        private float _speed = 1.4f;
        private bool _fallbackMove;

        /// <summary>Mantıktaki müşteri numarası (yalnızca host).</summary>
        public int CustomerId { get; private set; }

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.enabled = false; // İstemcide hiç açılmaz; host'ta Place ile açılır.
            _color.OnChange += (_, next, __) => ApplyColor(next);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ApplyColor(_color.Value);
        }

        /// <summary>Host, doğurmadan önce: kimlik, renk, hız.</summary>
        public void Setup(int customerId, Color color, float speed)
        {
            CustomerId = customerId;
            _color.Value = color;
            _speed = speed;
            ApplyColor(color);
        }

        /// <summary>Host, doğurduktan sonra: NavMesh üzerine koy. NavMesh yoksa düz yürür (uyarı).</summary>
        public void Place(Vector3 position)
        {
            transform.position = position;
            _destination = position;
            _agent.enabled = true;
            _agent.speed = _speed;
            if (_agent.isOnNavMesh || _agent.Warp(position))
            {
                _fallbackMove = !_agent.isOnNavMesh;
            }
            else
            {
                _fallbackMove = true;
            }

            if (_fallbackMove)
            {
                _agent.enabled = false;
            }
        }

        public bool UsesNavMesh => !_fallbackMove;

        public void MoveTo(Vector3 destination)
        {
            _destination = destination;
            if (!_fallbackMove && _agent.isOnNavMesh)
            {
                _agent.SetDestination(destination);
            }
        }

        public bool HasArrived(float distance)
        {
            if (!_fallbackMove && _agent.isOnNavMesh)
            {
                if (_agent.pathPending)
                {
                    return false;
                }

                return _agent.remainingDistance <= Mathf.Max(distance, _agent.stoppingDistance) ||
                       FlatDistance(transform.position, _destination) <= distance;
            }

            return FlatDistance(transform.position, _destination) <= distance;
        }

        /// <summary>NavMesh yoksa host her karede düz yürütür.</summary>
        public void StepFallback(float deltaTime)
        {
            if (!_fallbackMove)
            {
                return;
            }

            var target = new Vector3(_destination.x, transform.position.y, _destination.z);
            transform.position = Vector3.MoveTowards(transform.position, target, _speed * deltaTime);
            var direction = target - transform.position;
            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private void ApplyColor(Color color)
        {
            if (_body == null)
            {
                return;
            }

            if (_block == null)
            {
                _block = new MaterialPropertyBlock();
            }

            _body.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            _block.SetColor(ColorId, color);
            _body.SetPropertyBlock(_block);
        }
    }
}
