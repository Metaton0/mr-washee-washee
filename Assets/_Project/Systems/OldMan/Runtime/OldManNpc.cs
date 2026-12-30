using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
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

        public string PromptKey => _promptKey;

        /// <summary>Şu an gösterilen cümlenin anahtarı.</summary>
        public string LineKey => _lineKey.Value;

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>(); // Prefab'da kapalı; yalnızca host'ta yürürken açılır.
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
            _phase = Phase.WalkingIn;
            if (!TryWalk(stand.position))
            {
                Arrive(true);
            }
        }

        /// <summary>Host: susar, sokağa yürür, varınca <paramref name="gone"/> çağrılır. Yol yoksa hemen.</summary>
        public void WalkOut(Vector3? street, Action gone)
        {
            SetLine(string.Empty);
            _gone = gone;
            _phase = Phase.WalkingOut;
            if (street == null || !TryWalk(street.Value))
            {
                gone();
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
                transform.rotation = Quaternion.RotateTowards(transform.rotation, _stand.rotation, _config.TurnSpeed * Time.deltaTime);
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
