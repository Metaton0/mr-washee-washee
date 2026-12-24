using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Bar
{
    /// <summary>
    /// Bar tezgahı: barmen E'ye basınca eline bir içki alır ("E · İçki al"). Kimin elinde içki olduğu herkese
    /// <see cref="SyncHashSet{T}"/> ile gider (masadaki <see cref="DrinkTableSpot"/> ipucu buna bakar).
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class BarCounterInteractable : NetworkBehaviour, IInteractable
    {
        /// <summary>Elinde içki olan yok.</summary>
        public const int NoCarrier = int.MinValue;

        [SerializeField] private BarController _controller;

        [Tooltip("Etkileşim ipucunun metin anahtarı (UI tablosu).")]
        [SerializeField] private string _promptKey = "bar.prompt.take_drink";

        private readonly SyncHashSet<int> _carriers = new SyncHashSet<int>();
        private BarService _service;

        public string PromptKey => _promptKey;

        public BarController Controller => _controller;

        /// <summary>Kurulum scripti bağlar.</summary>
        public void Configure(BarController controller) => _controller = controller;

        /// <summary>Elinde içki taşıyan oyuncu (herkeste); yoksa <see cref="NoCarrier"/>.</summary>
        public int CarrierValue
        {
            get
            {
                foreach (var id in _carriers.Collection)
                {
                    return id;
                }

                return NoCarrier;
            }
        }

        public bool IsCarrying(PlayerId player) => _carriers.Contains(player.Value);

        public bool CanInteract(PlayerId actor) =>
            _controller != null && !IsCarrying(actor); // Rol kilidi yok (docs/02, karar Ferhat 2026-12-19): herkes yapabilir.

        public void Interact(PlayerId actor)
        {
            var service = _controller != null ? _controller.Service : null;
            if (IsServerInitialized && service != null)
            {
                BindService(service);
                service.TakeDrink(actor);
            }
        }

        private void Awake() => _carriers.OnChange += OnCarrierChanged;

        /// <inheritdoc />
        public override void OnStopServer()
        {
            if (_service != null)
            {
                _service.CarryingChanged -= SyncState;
                _service = null;
            }

            base.OnStopServer();
        }

        private void OnDestroy()
        {
            if (_service != null)
            {
                _service.CarryingChanged -= SyncState;
            }

            foreach (var id in _carriers.Collection)
            {
                HandItems.Set(id, null);
            }
        }

        private static void OnCarrierChanged(SyncHashSetOperation op, int id, bool asServer)
        {
            if (op == SyncHashSetOperation.Add)
            {
                HandItems.Set(id, HandItems.Drink);
            }
            else if (op == SyncHashSetOperation.Remove)
            {
                HandItems.Set(id, null);
            }
        }

        private void Update()
        {
            if (IsServerInitialized)
            {
                BindService(_controller != null ? _controller.Service : null);
            }
        }

        private void BindService(BarService service)
        {
            if (_service == service)
            {
                return;
            }

            if (_service != null)
            {
                _service.CarryingChanged -= SyncState;
            }

            _service = service;
            if (_service != null)
            {
                _service.CarryingChanged += SyncState;
            }

            SyncState();
        }

        private void SyncState()
        {
            if (!IsServerInitialized)
            {
                return;
            }

            BarService.SyncCarriers(_service, _carriers);
        }
    }
}
