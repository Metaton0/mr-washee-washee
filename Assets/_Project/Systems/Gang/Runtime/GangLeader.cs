using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Characters;
using UnityEngine;
using UnityEngine.AI;

namespace MrWashee.Gang
{
    /// <summary>
    /// Çetenin lideri (docs/11 "Çete"): sokaktan girer, tezgaha yürür, bir elini tezgaha dayayıp konuşur; iş bitince çıkar, haraç
    /// ödendiyse önce zarfı alır. Yürütmeyi yalnızca host yapar (NavMesh), elleri her makinede oynar. Seçim aynı prefab'daki
    /// <see cref="GangChoiceTarget"/>'tadır.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(CharacterView))]
    [DefaultExecutionOrder(-10)] // El duruşu CharacterView.LateUpdate'ten önce verilir.
    public sealed class GangLeader : NetworkBehaviour
    {
        /// <summary>Yerine bundan yakınsa varmış sayılır (m).</summary>
        private const float StandSlack = 0.06f;

        [SerializeField] private NavMeshAgent _agent;

        [Tooltip("Tezgaha dayadığı sol avucun yeri, durduğu noktaya göre (x sağ, y yukarı, z öne; m).")]
        [SerializeField] private Vector3 _palm = new Vector3(-0.21f, 1.115f, 0.42f);

        [Tooltip("Dayadığı elin parmaklarının kapanması.")]
        [SerializeField, Range(0f, 1f)] private float _curl = 0.1f;

        [Tooltip("Tezgaha eğilme (derece).")]
        [SerializeField] private float _lean = 6f;

        [Tooltip("Tezgaha dönüş hızı (derece/sn).")]
        [SerializeField, Min(1f)] private float _turnSpeed = 360f;

        [Tooltip("Zarfı alıp yürümeye başlayana kadar (sn).")]
        [SerializeField, Min(0f)] private float _takeSeconds = 0.5f;

        // Eli için: tezgahta nereye değiyor, dayalı mı.
        private readonly SyncVar<Vector3> _counter = new SyncVar<Vector3>(Vector3.zero);
        private readonly SyncVar<bool> _leans = new SyncVar<bool>(false);
        private CharacterView _view;
        private Pose _post;
        private Vector3? _exit;
        private float _pause;
        private bool _holding;

        /// <summary>Host: tezgahta, yerinde duruyor.</summary>
        public bool AtCounter => _leans.Value;

        /// <summary>Zarfa uzanan elin varma süresi (sn).</summary>
        public float TakeReachSeconds => _view != null ? _view.TouchReachSeconds : 0f;

        private void Awake()
        {
            _view = GetComponent<CharacterView>();
            _agent = _agent != null ? _agent : GetComponent<NavMeshAgent>();
        }

        /// <summary>Host: doğduktan sonra tezgahtaki yerine yürür, varınca döner ve elini dayar.</summary>
        public void WalkTo(Pose post)
        {
            _post = post;
            _exit = null;
            if (IsServerInitialized)
            {
                // Prefab'da kapalı (istemcide NavMesh yok); yürütmeyi yalnızca host yapar.
                _agent.enabled = true;
                _agent.Warp(transform.position);
            }
        }

        /// <summary>Host: çıkışa yürür; <paramref name="take"/> verilirse önce oradaki zarfı alır.</summary>
        public void Leave(Vector3 exit, Vector3? take)
        {
            _exit = exit;
            _pause = 0f;
            _leans.Value = false;
            if (take.HasValue)
            {
                _pause = _takeSeconds;
                RpcTake(take.Value);
            }
        }

        [ObserversRpc(RunLocally = true)]
        private void RpcTake(Vector3 point) => _view.Touch(point);

        private void Update()
        {
            if (!IsServerInitialized || !_agent.enabled || !_agent.isOnNavMesh || _leans.Value)
            {
                return;
            }

            if (_exit.HasValue)
            {
                _pause -= Time.deltaTime;
                Go(_exit.Value, _pause <= 0f);
                return;
            }

            var gap = _post.position - transform.position;
            gap.y = 0f;
            var there = gap.magnitude <= StandSlack || (!_agent.pathPending && _agent.hasPath && _agent.remainingDistance <= StandSlack);
            Go(_post.position, !there);
            if (!there)
            {
                return;
            }

            _agent.velocity = Vector3.zero;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, _post.rotation, _turnSpeed * Time.deltaTime);
            if (Quaternion.Angle(transform.rotation, _post.rotation) < 1f)
            {
                _counter.Value = _post.position + _post.rotation * _palm;
                _leans.Value = true;
            }
        }

        private void Go(Vector3 point, bool walk)
        {
            _agent.isStopped = !walk;
            if (walk)
            {
                _agent.SetDestination(point);
            }
        }

        private void LateUpdate()
        {
            if (_leans.Value && _view.TryGetShoulder(true, out var shoulder))
            {
                _holding = true;
                var palm = CarryPoses.Touch(transform.InverseTransformPoint(_counter.Value), Vector3.down, shoulder, _curl);
                _view.SetHandling(new SeatActing { Left = palm, Lean = _lean }, true, false);
            }
            else if (_holding)
            {
                _holding = false;
                _view.ClearHandling();
            }
        }
    }
}
