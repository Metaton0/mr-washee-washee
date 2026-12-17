using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;
using UnityEngine.AI;

namespace MrWashee.Customers
{
    /// <summary>
    /// Ağdaki müşteri kapsülü. Yürüme yalnızca host'ta (<see cref="NavMeshAgent"/>); istemci konumu
    /// <c>NetworkTransform</c>'dan, rengi <see cref="SyncVar{T}"/>'tan alır. Karar vermez: <c>CustomerDirector</c> yönetir.
    /// Kavga (<c>Combat</c>) yürümeyi <see cref="Suspend"/> ile durdurur, <see cref="Shove"/> ile iter, <see cref="Resume"/> ile sürdürür.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class CustomerAgent : NetworkBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Tooltip("Renk verilecek gövde. Boşsa alt nesnelerdeki tüm Renderer'lar boyanır.")]
        [SerializeField] private Renderer _body;

        private readonly SyncVar<Color> _color = new SyncVar<Color>(Color.white);
        private readonly SyncVar<bool> _seated = new SyncVar<bool>(false);
        private readonly SyncVar<float> _tableDistance = new SyncVar<float>(1f);
        private CustomerSeatPose _seatPose;
        private NavMeshAgent _agent;
        private MaterialPropertyBlock _block;
        private Vector3 _destination;
        private float _speed = 1.4f;
        private bool _fallbackMove;

        /// <summary>Mantıktaki müşteri numarası (yalnızca host).</summary>
        public int CustomerId { get; private set; }

        /// <summary>Müşteri tipinin sabit metin id'si (yalnızca host).</summary>
        public string TypeId { get; private set; }

        /// <summary>Kavga yüzünden yürümüyor (sendeliyor / yerde). Director bu sırada hedef vermez.</summary>
        public bool Suspended { get; private set; }

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.enabled = false; // İstemcide hiç açılmaz; host'ta Place ile açılır.
            _color.OnChange += (_, next, __) => ApplyColor(next);
            _seatPose = GetComponent<CustomerSeatPose>();
            if (_seatPose == null)
            {
                _seatPose = gameObject.AddComponent<CustomerSeatPose>();
            }

            _seated.OnChange += (_, next, __) => _seatPose.SetSeated(next, _tableDistance.Value);
        }

        /// <summary>Masada oturup oynuyor mu (herkeste, host'tan).</summary>
        public bool IsSeated => _seated.Value;

        /// <summary>
        /// Host: koltuğa vardı ve oyunda (<paramref name="seated"/>) ya da kalktı. Otururken masaya (<paramref name="table"/>)
        /// döner; oturma pozu ve oyun görünüşü herkeste <see cref="CustomerSeatPose"/>'tan.
        /// </summary>
        public void SetSeated(bool seated, Vector3 table)
        {
            var distance = 1f;
            if (seated)
            {
                var look = table - transform.position;
                look.y = 0f;
                distance = look.magnitude;
                if (look.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.LookRotation(look);
                }
            }

            if (_agent.enabled)
            {
                _agent.updateRotation = !seated;
            }

            if (_seated.Value == seated)
            {
                return;
            }

            if (IsServerInitialized)
            {
                _tableDistance.Value = distance;
                _seated.Value = seated;
            }

            _seatPose.SetSeated(seated, distance);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ApplyColor(_color.Value);
            _seatPose.SetSeated(_seated.Value, _tableDistance.Value);
        }

        /// <summary>Host, doğurmadan önce: kimlik, renk, hız.</summary>
        public void Setup(int customerId, Color color, float speed, string typeId = null)
        {
            CustomerId = customerId;
            TypeId = typeId;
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

        /// <summary>Host: yürümeyi durdurur (sendeleme: <paramref name="keepAgent"/> = true; ragdoll: false, ajan kapanır).</summary>
        public void Suspend(bool keepAgent)
        {
            // Oturan müşteri vurulunca önce ayağa: ragdoll oturma pozundan değil kendi pozundan başlasın.
            SetSeated(false, default);
            Suspended = true;
            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
            }

            if (!keepAgent)
            {
                _agent.enabled = false;
            }
        }

        /// <summary>Host: itme (sendeleme). NavMesh üzerindeyse duvardan geçmez.</summary>
        public void Shove(Vector3 delta)
        {
            delta.y = 0f;
            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.Move(delta);
            }
            else
            {
                transform.position += delta;
            }
        }

        /// <summary>Host: verilen yerden (kalktığı yer) son hedefine yürümeyi sürdürür.</summary>
        public void Resume(Vector3 position)
        {
            var destination = _destination;
            Suspended = false;
            if (NavMesh.SamplePosition(position, out var hit, 2f, NavMesh.AllAreas))
            {
                position = hit.position;
            }

            Place(position);
            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
            }

            MoveTo(destination);
        }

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
            if (_block == null)
            {
                _block = new MaterialPropertyBlock();
            }

            if (_body != null)
            {
                Paint(_body, color);
                return;
            }

            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                Paint(r, color);
            }
        }

        private void Paint(Renderer r, Color color)
        {
            r.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            _block.SetColor(ColorId, color);
            r.SetPropertyBlock(_block);
        }
    }
}
