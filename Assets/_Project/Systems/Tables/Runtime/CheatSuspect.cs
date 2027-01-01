using FishNet.Connection;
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

        [Tooltip("Elinde içki olan oyuncunun gördüğü ipucu (UI tablosu).")]
        [SerializeField] private string _servePromptKey = "bar.prompt.serve_drink";

        [Tooltip("İşareti görünce kişinin etrafında beliren seçenek (UI tablosu).")]
        [SerializeField] private string _catchKey = "tables.moment.catch";

        [Tooltip("İşaret açıkken görünen nesne (greybox: elde küçük bir küp). Boş olabilir.")]
        [SerializeField] private GameObject _signIndicator;

        [Tooltip("CCTV'den işaretliyken görünen parlak nesne (#23). Boşsa işaret nesnesinin malzemesiyle başın üstünde greybox küp kurulur.")]
        [SerializeField] private GameObject _markIndicator;

        [Tooltip("Kurulan greybox işaret küpünün yüksekliği (m).")]
        [SerializeField, Min(0f)] private float _markHeight = 2.3f;

        private readonly SyncVar<bool> _marked = new SyncVar<bool>(false);
        private readonly SyncVar<bool> _seated = new SyncVar<bool>(false);
        private readonly SyncVar<bool> _signActive = new SyncVar<bool>(false);
        private readonly SyncVar<string> _methodId = new SyncVar<string>(string.Empty);

        private CheatingController _controller;
        private NpcMoment _catch;
        private CustomerAgent _agent;

        /// <summary>İpucunu yalnızca yerel oyuncu okur: elinde içki varken (yakalanacak bir şey görmediyse) E ikramdır.</summary>
        public string PromptKey => !_marked.Value && (_catch == null || !_catch.IsRunning(Time.time)) && LocalHasDrink() ? _servePromptKey : _promptKey;

        /// <summary>Masada oturuyor mu (host'tan).</summary>
        public bool IsSeated => _seated.Value;

        /// <summary>İşaret şu an görünüyor mu (host'tan).</summary>
        public bool IsSignActive => _signActive.Value;

        /// <summary>İşaret açıkken yöntem id'si (görünüş için), değilse boş.</summary>
        public string MethodId => _methodId.Value;

        /// <summary>CCTV'den işaretli mi (host'tan). İşaretliyken masadaki herkes suçlayabilir.</summary>
        public bool IsMarked => _marked.Value;

        private void Awake()
        {
            _agent = GetComponent<CustomerAgent>();
            _catch = new NpcMoment(transform, () => _seated.Value ? _catchKey : null);
            _signActive.OnChange += (_, next, __) => ApplySign(next);
            _marked.OnChange += (_, next, __) => ApplyMark(next);
            ApplySign(false);
            ApplyMark(false);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ApplySign(_signActive.Value);
            ApplyMark(_marked.Value);
        }

        private void OnDisable() => NpcMoments.Remove(_catch);

        private bool LocalHasDrink() =>
            LocalConnection != null && HandItems.Of(LocalPlayerInfo.IdOf(LocalConnection.ClientId).Value) == HandItems.Drink;

        /// <summary>Host: bu oyuncu işareti gördü; ekranında "Yakala!" belirir (docs/11). İşaret sürdükçe süre tazelenir.</summary>
        public void OfferCatch(NetworkConnection viewer, float seconds)
        {
            if (IsServerInitialized && viewer != null && viewer.IsValid && seconds > 0f)
            {
                TargetOfferCatch(viewer, seconds);
            }
        }

        [TargetRpc]
        private void TargetOfferCatch(NetworkConnection viewer, float seconds)
        {
            _catch.Start(seconds, Time.time);
            NpcMoments.Add(_catch);
        }

        /// <summary>Yakalandı: seçenek herkesin ekranından kalkar.</summary>
        [ObserversRpc]
        private void RpcCatchOver()
        {
            _catch.Stop();
            NpcMoments.Remove(_catch);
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

        /// <summary>Host: CCTV işareti başladı / bitti.</summary>
        public void SetMarked(bool marked)
        {
            if (!IsServerInitialized)
            {
                return;
            }

            _marked.Value = marked;
            ApplyMark(marked);
        }

        /// <summary>Masada oturuyorsa ve bu oyuncu suçlayabiliyorsa (hile tespitçisi, yerine geçen barmen; rol boşsa herkes).</summary>
        public bool CanInteract(PlayerId actor)
        {
            if (!_seated.Value)
            {
                return false;
            }

            if (_marked.Value)
            {
                return true; // CCTV işareti: masadaki herkes yakalayabilir (docs/11).
            }

            return true; // Rol kilidi yok (docs/02, karar Ferhat 2026-12-19): herkes yapabilir.
        }

        public void Interact(PlayerId actor)
        {
            if (!IsServerInitialized || _controller == null || _agent == null)
            {
                return;
            }

            // Elinde içkiyle gelen ikram ediyordur; işareti gördüyse yakalar.
            if (HandItems.Of(actor.Value) == HandItems.Drink && !_controller.CanCatch(actor, _agent.CustomerId))
            {
                HandItems.TryGive(actor.Value, _agent.CustomerId);
                return;
            }

            if (_controller.Accuse(actor, _agent.CustomerId) == CheatAccusationResult.Caught)
            {
                RpcCatchOver();
            }
        }

        private void ApplySign(bool active)
        {
            if (_signIndicator != null)
            {
                _signIndicator.SetActive(active);
            }
        }

        private void ApplyMark(bool marked)
        {
            if (_markIndicator == null)
            {
                if (!marked)
                {
                    return;
                }

                _markIndicator = CreateMarkIndicator();
            }

            if (_markIndicator.activeSelf != marked)
            {
                _markIndicator.SetActive(marked);
            }
        }

        // Greybox: prefab'da işaret nesnesi yoksa başın üstünde, işaret küpünün malzemesiyle büyükçe bir küp.
        private GameObject CreateMarkIndicator()
        {
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = "CctvMark";
            Destroy(cube.GetComponent<Collider>());
            cube.transform.SetParent(transform, false);
            cube.transform.localPosition = Vector3.up * _markHeight;
            cube.transform.localScale = Vector3.one * 0.35f;
            var source = _signIndicator != null ? _signIndicator.GetComponentInChildren<Renderer>(true) : null;
            if (source != null)
            {
                cube.GetComponent<Renderer>().sharedMaterial = source.sharedMaterial;
            }

            return cube;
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
