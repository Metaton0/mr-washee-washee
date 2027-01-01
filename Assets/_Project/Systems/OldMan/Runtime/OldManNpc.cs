using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Characters;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace MrWashee.OldMan
{
    /// <summary>
    /// Yaşlı adam prefab'ı: kapıdan girer, tezgaha yürür, işi bitince kapıdan çıkar (yürütmeyi yalnızca host yapar, NavMesh;
    /// istemci konumu <c>NetworkTransform</c>'dan alır). Yerine varınca konuşur: söylediği cümleyi başının üstünde altyazı balonunda gösterir
    /// (docs/20: seslendirme yokken balon). Cümle anahtarı host'tan <see cref="SyncVar{T}"/> ile gelir, her oyuncu kendi
    /// dilinde görür. <b>E</b> ile konuşulur; karar <see cref="OldManDirector"/>'da (host).
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [DefaultExecutionOrder(-10)] // El duruşu CharacterView.LateUpdate'ten önce verilir.
    public sealed class OldManNpc : NetworkBehaviour, IInteractable
    {
        private enum Phase
        {
            Standing,
            WalkingIn,
            WalkingOut
        }

        /// <summary>Verilen noktaya en yakın yürünebilir yer bu kadar uzakta aranır (m).</summary>
        private const float FloorSearch = 2f;

        [SerializeField] private TMP_Text _bubble;
        [SerializeField] private string _promptKey = "player.prompt.use";

        [Header("Anahtarı verirken uzanan sağ el")]
        [Tooltip("El bu kadar uzanık kalır, sonra yürür (sn).")]
        [SerializeField, Min(0f)] private float _giveSeconds = 1.2f;

        [Tooltip("Açık avucun yeri, sağ omza göre (x sağ, y yukarı, z öne; m).")]
        [SerializeField] private Vector3 _givePalm = new Vector3(-0.06f, -0.14f, 0.38f);

        [Tooltip("Parmakların kapanması.")]
        [SerializeField, Range(0f, 1f)] private float _giveCurl = 0.2f;

        [Tooltip("Öne eğilme (derece).")]
        [SerializeField] private float _giveLean = 6f;

        private readonly SyncVar<string> _lineKey = new SyncVar<string>(string.Empty);
        private Func<PlayerId, bool> _talk;
        private Camera _camera;
        private NavMeshAgent _agent;
        private OldManConfig _config;
        private Phase _phase;
        private Pose _stand;
        private string _line = string.Empty;
        private float _walked;
        private Action _gone;
        private CharacterView _view;
        private Quaternion _giveFacing;
        private float _giving;
        private float _handOut;
        private bool _leaving;
        private Vector3? _street;

        public string PromptKey => _promptKey;

        /// <summary>Şu an gösterilen cümlenin anahtarı.</summary>
        public string LineKey => _lineKey.Value;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>(); // Prefab'da kapalı; yalnızca host'ta yürürken açılır.
            _view = GetComponent<CharacterView>();
            _lineKey.OnChange += OnLineChanged;
        }

        private void OnDestroy()
        {
            _lineKey.OnChange -= OnLineChanged;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ShowLine(_lineKey.Value);
        }

        /// <summary>Host: konuşma isteğini yöneticiye bağlar.</summary>
        public void Setup(Func<PlayerId, bool> talk, OldManConfig config)
        {
            _talk = talk;
            _config = config;
        }

        /// <summary>Host: olduğu yerden konuşacağı yere yürür. Yol yoksa doğrudan yerine geçer.</summary>
        public void WalkIn(Pose stand)
        {
            _stand = stand;
            _gone = null;
            _leaving = false;
            _giving = 0f;
            _phase = Phase.WalkingIn;
            if (!TryWalk(stand.position))
            {
                Arrive(true);
            }
        }

        /// <summary>Host: oyuncuya döner ve elini uzatır (anahtar). Gitmesi istenirse elini indirince yürür.</summary>
        public void HandOver(Vector3 receiver)
        {
            var way = receiver - transform.position;
            way.y = 0f;
            _giveFacing = way.sqrMagnitude > 0.01f ? Quaternion.LookRotation(way) : transform.rotation;
            _giving = _giveSeconds;
            RpcHandOver();
        }

        [ObserversRpc(RunLocally = true)]
        private void RpcHandOver() => _handOut = _giveSeconds;

        /// <summary>Host: susar, sokağa yürür, varınca <paramref name="gone"/> çağrılır. Yol yoksa hemen. Anahtar veriyorsa önce onu bitirir.</summary>
        public void WalkOut(Vector3? street, Action gone)
        {
            SetLine(string.Empty);
            _gone = gone;
            _street = street;
            if (_giving > 0f && _phase == Phase.Standing)
            {
                _leaving = true;
                return;
            }

            StartOut();
        }

        private void StartOut()
        {
            _leaving = false;
            _phase = Phase.WalkingOut;
            if (_street == null || !TryWalk(_street.Value))
            {
                _gone();
            }
        }

        /// <summary>Host: gösterilecek cümle. Yürüyerek gelirken söylenen cümle yerine varınca görünür.</summary>
        public void SetLine(string lineKey)
        {
            _line = lineKey ?? string.Empty;
            if (_phase != Phase.WalkingIn)
            {
                Say(_line);
            }
        }

        private void Say(string lineKey)
        {
            _lineKey.Value = lineKey;
            ShowLine(lineKey);
        }

        private bool TryWalk(Vector3 to)
        {
            _walked = 0f;
            if (!NavMesh.SamplePosition(transform.position, out var from, FloorSearch, NavMesh.AllAreas) ||
                !NavMesh.SamplePosition(to, out var goal, FloorSearch, NavMesh.AllAreas))
            {
                return false;
            }

            if (!_agent.enabled)
            {
                transform.position = from.position;
                _agent.enabled = true;
            }

            if (!_agent.isOnNavMesh)
            {
                _agent.enabled = false;
                return false;
            }

            _agent.speed = _config.WalkSpeed;
            return _agent.SetDestination(goal.position);
        }

        /// <summary>Yerinde: ajan kapanır (müşteriler onu itmez), oyunculara döner, sözüne başlar.</summary>
        private void Arrive(bool snap)
        {
            _agent.enabled = false;
            if (snap)
            {
                transform.SetPositionAndRotation(
                    NavMesh.SamplePosition(_stand.position, out var floor, FloorSearch, NavMesh.AllAreas) ? floor.position : _stand.position,
                    _stand.rotation);
            }

            _phase = Phase.Standing;
            Say(_line);
        }

        private void Update()
        {
            if (_config == null)
            {
                return; // İstemci: konum ağdan gelir.
            }

            if (_phase == Phase.Standing)
            {
                var facing = _giving > 0f ? _giveFacing : _stand.rotation;
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, _config.TurnSpeed * Time.deltaTime);
                _giving -= Time.deltaTime;
                if (_leaving && _giving <= 0f)
                {
                    StartOut();
                }

                return;
            }

            _walked += Time.deltaTime;
            var late = _walked > _config.WalkGiveUpSeconds;
            if (!late && (_agent.pathPending || _agent.remainingDistance > _agent.stoppingDistance))
            {
                return;
            }

            if (_phase == Phase.WalkingIn)
            {
                Arrive(late);
            }
            else
            {
                _gone?.Invoke();
            }
        }

        public bool CanInteract(PlayerId actor) => !string.IsNullOrEmpty(_lineKey.Value);

        public void Interact(PlayerId actor)
        {
            if (IsServerInitialized && _phase == Phase.Standing)
            {
                _talk?.Invoke(actor);
            }
        }

        private void LateUpdate()
        {
            ReachOut();
            if (_bubble == null)
            {
                return;
            }

            _camera = _camera != null ? _camera : Camera.main;
            if (_camera != null)
            {
                _bubble.transform.rotation = Quaternion.LookRotation(_bubble.transform.position - _camera.transform.position);
            }
        }

        /// <summary>Her makinede: süre dolana kadar sağ avuç açık, önde.</summary>
        private void ReachOut()
        {
            if (_handOut <= 0f || _view == null)
            {
                return;
            }

            _handOut -= Time.deltaTime;
            if (_handOut > 0f && _view.TryGetShoulder(false, out var shoulder))
            {
                var palm = CarryPoses.Touch(shoulder + _givePalm, Vector3.up, shoulder, _giveCurl);
                _view.SetHandling(new SeatActing { Right = palm, Lean = _giveLean }, false);
            }
            else
            {
                _view.ClearHandling();
            }
        }

        private void OnLineChanged(string previous, string next, bool asServer) => ShowLine(next);

        private void ShowLine(string key)
        {
            if (_bubble != null)
            {
                _bubble.text = string.IsNullOrEmpty(key) ? string.Empty : Loc.Get(LocTables.OldMan, key);
            }
        }
    }
}
