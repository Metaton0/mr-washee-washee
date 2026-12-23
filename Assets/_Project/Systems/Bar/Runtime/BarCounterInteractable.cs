using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Bar
{
    /// <summary>
    /// Bar tezgahı: barmen E'ye basınca eline bir içki alır ("E · İçki al"). Kimin elinde içki olduğu herkese
    /// <see cref="SyncVar{T}"/> ile gider (masadaki <see cref="DrinkTableSpot"/> ipucu buna bakar).
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class BarCounterInteractable : NetworkBehaviour, IInteractable
    {
        /// <summary>Elinde içki olan yok.</summary>
        public const int NoCarrier = int.MinValue;

        [SerializeField] private BarController _controller;

        [Tooltip("Etkileşim ipucunun metin anahtarı (UI tablosu).")]
        [SerializeField] private string _promptKey = "bar.prompt.take_drink";

        private readonly SyncVar<int> _carrier = new SyncVar<int>(NoCarrier);

        public string PromptKey => _promptKey;

        public BarController Controller => _controller;

        /// <summary>Kurulum scripti bağlar.</summary>
        public void Configure(BarController controller) => _controller = controller;

        /// <summary>Elinde içki taşıyan oyuncu (herkeste); yoksa <see cref="NoCarrier"/>.</summary>
        public int CarrierValue => _carrier.Value;

        public bool IsCarrying(PlayerId player) => _carrier.Value == player.Value;

        public bool CanInteract(PlayerId actor) =>
            _controller != null && !IsCarrying(actor); // Rol kilidi yok (docs/02, karar Ferhat 2026-12-19): herkes yapabilir.

        public void Interact(PlayerId actor)
        {
            var service = _controller != null ? _controller.Service : null;
            if (IsServerInitialized && service != null)
            {
                service.TakeDrink(actor);
                SyncState();
            }
        }

        private void Awake() => _carrier.OnChange += OnCarrierChanged;

        private void OnDestroy() => OnCarrierChanged(_carrier.Value, NoCarrier, false);

        /// <summary>Bardak barmenin elinde herkese görünür.</summary>
        private static void OnCarrierChanged(int previous, int next, bool asServer)
        {
            if (previous != NoCarrier)
            {
                HandItems.Set(previous, null);
            }

            if (next != NoCarrier)
            {
                HandItems.Set(next, HandItems.Drink);
            }
        }

        private void Update()
        {
            if (IsServerInitialized)
            {
                SyncState();
            }
        }

        private void SyncState()
        {
            var service = _controller != null ? _controller.Service : null;
            var carrier = NoCarrier;
            if (service != null)
            {
                foreach (var player in service.Carriers)
                {
                    carrier = player.Value;
                    break;
                }
            }

            if (_carrier.Value != carrier)
            {
                _carrier.Value = carrier;
            }
        }
    }
}
