using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Customers;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Tables
{
    /// <summary>
    /// Müşteri prefab'ının köküne konur: masada oturan müşteriye bakıp E → "hileci" diye suçlama (host karar verir,
    /// <see cref="TableCheating.Accuse"/>). Oturma ve işaret durumu host'tan <see cref="SyncVar{T}"/> ile gelir:
    /// işaret açıkken işaret nesnesi görünür (greybox; görsel stil seçilince yöntem id'sine göre animasyon).
    /// </summary>
    [RequireComponent(typeof(CustomerAgent))]
    public sealed class CheatSuspect : NetworkBehaviour, IInteractable
    {
        [SerializeField] private string _promptKey = "tables.prompt.accuse";

        [Tooltip("İşaret açıkken görünen nesne (greybox: elde küçük bir küp). Boş olabilir.")]
        [SerializeField] private GameObject _signIndicator;

        private readonly SyncVar<bool> _seated = new SyncVar<bool>(false);
        private readonly SyncVar<bool> _signActive = new SyncVar<bool>(false);
        private readonly SyncVar<string> _methodId = new SyncVar<string>(string.Empty);

        private CheatingController _controller;
        private CustomerAgent _agent;

        public string PromptKey => _promptKey;

        /// <summary>Masada oturuyor mu (host'tan).</summary>
        public bool IsSeated => _seated.Value;

        /// <summary>İşaret şu an görünüyor mu (host'tan).</summary>
        public bool IsSignActive => _signActive.Value;

        /// <summary>İşaret açıkken yöntem id'si (görünüş için), değilse boş.</summary>
        public string MethodId => _methodId.Value;

        private void Awake()
        {
            _agent = GetComponent<CustomerAgent>();
            _signActive.OnChange += (_, next, __) => ApplySign(next);
            ApplySign(false);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ApplySign(_signActive.Value);
        }

        /// <summary>Host: denetleyiciye bağlar.</summary>
        public void Bind(CheatingController controller) => _controller = controller;

        /// <summary>Host: masaya oturdu / kalktı.</summary>
        public void SetSeated(bool seated)
        {
            if (IsServerInitialized)
            {
                _seated.Value = seated;
            }
        }

        /// <summary>Host: işaret açıldı / kapandı.</summary>
        public void SetSign(bool active, string methodId)
        {
            if (!IsServerInitialized)
            {
                return;
            }

            _methodId.Value = active ? methodId ?? string.Empty : string.Empty;
            _signActive.Value = active;
            ApplySign(active);
        }

        /// <summary>Masada oturuyorsa ve bu oyuncu suçlayabiliyorsa (hile tespitçisi, yerine geçen barmen; rol boşsa herkes).</summary>
        public bool CanInteract(PlayerId actor)
        {
            if (!_seated.Value)
            {
                return false;
            }

            var controller = _controller != null ? _controller : FindController();
            var roles = controller != null ? controller.Roles : null;
            return roles == null || roles.CanActAs(actor, RoleId.CheatSpotter) || !roles.TryGetPlayer(RoleId.CheatSpotter, out _);
        }

        public void Interact(PlayerId actor)
        {
            if (IsServerInitialized && _controller != null && _agent != null)
            {
                _controller.Accuse(actor, _agent.CustomerId);
            }
        }

        private void ApplySign(bool active)
        {
            if (_signIndicator != null)
            {
                _signIndicator.SetActive(active);
            }
        }

        private static CheatingController _cachedController;

        // İstemcide denetleyici bağlanmaz (mantık host'ta); rolleri sormak için sahnedekini bir kez bulur.
        private static CheatingController FindController()
        {
            if (_cachedController == null)
            {
                _cachedController = FindFirstObjectByType<CheatingController>();
            }

            return _cachedController;
        }
    }
}
