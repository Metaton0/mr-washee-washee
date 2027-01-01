using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Bar
{
    /// <summary>
    /// Bar tezgahı: barmen E'ye basınca eline bir içki alır ("E · İçki al"), elinde varken geri koyar. Tezgahtan uzaktayken
    /// de bırakabilir (<see cref="HandItems.AskPutDown"/>): bardak yere düşer. Kimin elinde içki olduğu herkese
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

        [Tooltip("Elinde içki varken tezgahtaki ipucu (UI tablosu).")]
        [SerializeField] private string _returnPromptKey = "bar.prompt.return_drink";

        private readonly SyncHashSet<int> _carriers = new SyncHashSet<int>();
        private BarService _service;
        private ISessionDirectory _directory;

        /// <summary>İpucunu yalnızca yerel oyuncu okur; elinde içki varsa "geri koy" yazar.</summary>
        public string PromptKey => LocalCarries ? _returnPromptKey : _promptKey;

        private bool LocalCarries => LocalConnection != null && LocalConnection.ClientId >= 0 && IsCarrying(PlayerOf(LocalConnection));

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
            _controller != null; // Rol kilidi yok (docs/02, karar Ferhat 2026-12-19): herkes yapabilir.

        public void Interact(PlayerId actor)
        {
            var service = _controller != null ? _controller.Service : null;
            if (IsServerInitialized && service != null)
            {
                BindService(service);
                if (!service.PutDown(actor))
                {
                    service.TakeDrink(actor);
                }
            }
        }

        /// <inheritdoc />
        public override void OnStartClient()
        {
            base.OnStartClient();
            HandItems.PutDownAsked += AskPutDown;
        }

        /// <inheritdoc />
        public override void OnStopClient()
        {
            HandItems.PutDownAsked -= AskPutDown;
            base.OnStopClient();
        }

        private void AskPutDown()
        {
            if (LocalCarries)
            {
                RequestPutDown();
            }
        }

        /// <summary>Oyuncu yalnızca kendi elindekini bırakabilir: kim olduğu bağlantısından bulunur.</summary>
        [ServerRpc(RequireOwnership = false)]
        private void RequestPutDown(NetworkConnection sender = null)
        {
            var service = _controller != null ? _controller.Service : null;
            if (service == null || sender == null)
            {
                return;
            }

            BindService(service);
            var player = PlayerOf(sender);
            if (service.PutDown(player))
            {
                RpcDropped(player.Value);
            }
        }

        [ObserversRpc]
        private void RpcDropped(int player) => HandItems.NotifyDropped(player);

        private PlayerId PlayerOf(NetworkConnection connection)
        {
            _directory = _directory ?? SessionDirectoryLookup.FindDirectory();
            return SessionDirectoryLookup.Resolve(_directory, connection.ClientId);
        }

        private void Awake() => _carriers.OnChange += OnCarrierChanged;

        /// <inheritdoc />
        public override void OnStopServer()
        {
            HandItems.Giver = null;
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
                HandItems.Giver = Give;
            }

            SyncState();
        }

        /// <summary>Host: oyuncu elindeki içkiyle masadaki müşteriye bakıp E'ye bastı.</summary>
        private bool Give(int player, int customerId) => _service != null && _service.ServeTo(new PlayerId(player), customerId);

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
