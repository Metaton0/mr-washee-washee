using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;
using UnityEngine.AI;

namespace MrWashee.Venue
{
    /// <summary>
    /// <b>Sahnede yok (#203):</b> gazino girişinde artık çamaşırhanedeki perdenin aynısı var. Kod, baskın kuralı kesinleşene kadar duruyor.
    /// Depodan gazinoya açılan dönen dolap (docs/26 §2, Öneri). E ile döner; müşteri
    /// yaklaşınca kendiliğinden açılır (<see cref="CabinetLogic"/>). Açık/kapalı host'tan <see cref="SyncVar{T}"/> ile gider;
    /// kapak her makinede yerelde döner. Ses boğukluğu <see cref="IPassageState"/> üzerinden okur.
    /// </summary>
    public sealed class SecretCabinet : NetworkBehaviour, IInteractable, IPassageState
    {
        [SerializeField] private VenueLayoutConfig _config;

        [Tooltip("Dönen kapak (menteşe noktasında pivot).")]
        [SerializeField] private Transform _leaf;

        [SerializeField] private string _openPromptKey = "venue.cabinet.open";
        [SerializeField] private string _closePromptKey = "venue.cabinet.close";

        private readonly SyncVar<bool> _open = new SyncVar<bool>(false);
        private CabinetLogic _logic;
        private float _angle;
        private readonly Collider[] _nearby = new Collider[16];

        public bool IsOpen => _open.Value;

        public string PromptKey => _open.Value ? _closePromptKey : _openPromptKey;

        public bool CanInteract(PlayerId actor) => true;

        /// <summary>Host: oyuncu E'ye bastı.</summary>
        public void Interact(PlayerId actor)
        {
            if (!IsServerInitialized)
            {
                return;
            }

            Logic.Toggle();
            _open.Value = Logic.IsOpen;
        }

        private CabinetLogic Logic => _logic ??= new CabinetLogic(_config != null ? _config.NpcCloseDelay : 0f, _open.Value);

        private void Update()
        {
            if (_config == null)
            {
                return;
            }

            if (IsServerInitialized && Logic.Tick(Time.deltaTime, NpcNearby()))
            {
                _open.Value = Logic.IsOpen;
            }

            var target = _open.Value ? _config.CabinetOpenAngle : 0f;
            _angle = Mathf.MoveTowards(_angle, target, _config.CabinetTurnSpeed * Time.deltaTime);
            if (_leaf != null)
            {
                _leaf.localRotation = Quaternion.Euler(0f, _angle, 0f);
            }
        }

        private bool NpcNearby()
        {
            var count = Physics.OverlapSphereNonAlloc(transform.position, _config.NpcOpenRadius, _nearby, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var agent = _nearby[i].GetComponentInParent<NavMeshAgent>();
                if (agent != null && agent.enabled)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
