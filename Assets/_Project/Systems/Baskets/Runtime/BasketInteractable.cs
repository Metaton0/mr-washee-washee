using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Baskets
{
    /// <summary>
    /// Tezgahtaki sepet (greybox, ağ nesnesi): E → açılış başlar. Açılış sırasında yavaşça büyür (herkes görsün), açılınca
    /// içeriğe göre renk alır. Görünüm geçici; görsel stil seçilince değişir.
    /// </summary>
    /// <remarks>
    /// Oyuncunun etkileşimi (<c>PlayerInteractor</c>) <see cref="NetworkObject"/> üzerindeki <see cref="IInteractable"/>'ı bulur
    /// ve odağı istemcide seçer: bu yüzden sepet host'ta doğan bir ağ nesnesidir, durumu (kapalı / açılıyor / açık: çamaşır ya da para)
    /// host'tan <see cref="SyncVar{T}"/> ile gelir. Açma kararı host'ta, <see cref="BasketCounter"/>'da.
    /// Öneri: Sepeti tezgahtaki herhangi bir oyuncu açabilir (docs/11'de kim açar yazmıyor).
    /// </remarks>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class BasketInteractable : NetworkBehaviour, IInteractable
    {
        // Görünüm tek değerde: durum ile içerik ayrı SyncVar olsaydı istemcide sırayla gelip yanlış renk verebilirdi.
        // İşaretli para istemciye "para" diye gider; tuzak bilgisi yalnızca host'ta (docs/11: dışarıdan aynı görünür).
        private const byte Closed = 0;
        private const byte Opening = 1;
        private const byte OpenedLaundry = 2;
        private const byte OpenedMoney = 3;

        [SerializeField] private Renderer _renderer;

        [Tooltip("Sepetten para çıkınca görünen desteler (boş olabilir).")]
        [SerializeField] private GameObject _moneyContent;

        [Tooltip("Para çıkınca kapanan çamaşırlı görünüş; altında boş sepet kalır (boş olabilir).")]
        [SerializeField] private GameObject _laundryContent;
        [SerializeField] private string _promptKey = "player.prompt.use";
        [SerializeField] private Color _laundryColor = new Color(0.55f, 0.75f, 0.95f);
        [SerializeField] private Color _moneyColor = new Color(0.3f, 0.8f, 0.35f);

        [Tooltip("Açılış sırasında ulaşılan ölçek çarpanı.")]
        [Min(1f)] [SerializeField] private float _openingScale = 1.25f;

        private readonly SyncVar<byte> _state = new SyncVar<byte>(Closed);
        private readonly SyncVar<float> _openSeconds = new SyncVar<float>(1f);

        private BasketsController _controller;
        private int _basketId;
        private Vector3 _baseScale;
        private float _openingElapsed = -1f;
        private MaterialPropertyBlock _block;

        public string PromptKey => _promptKey;

        /// <summary>Host'ta bu sepetin numarası.</summary>
        public int BasketId => _basketId;

        /// <summary>Host'tan gelen durum: henüz açılmadı.</summary>
        public bool IsClosed => _state.Value == Closed;

        private void Awake()
        {
            _baseScale = transform.localScale;
            _state.OnChange += OnStateChanged;
        }

        private void OnDestroy() => _state.OnChange -= OnStateChanged;

        public override void OnStartClient()
        {
            base.OnStartClient();
            ApplyState(_state.Value, animate: false);
        }

        /// <summary>Host: sepeti mantıktaki numarasına bağlar.</summary>
        public void Setup(BasketsController controller, int basketId)
        {
            _controller = controller;
            _basketId = basketId;
        }

        public bool CanInteract(PlayerId actor) => _state.Value == Closed;

        public void Interact(PlayerId actor)
        {
            var counter = _controller != null ? _controller.Counter : null;
            if (IsServerInitialized && counter != null && counter.CanOpen(_basketId))
            {
                counter.TryOpen(_basketId);
            }
        }

        /// <summary>Host: açılış başladı.</summary>
        public void ShowOpening(float durationSeconds)
        {
            _openSeconds.Value = Mathf.Max(0.01f, durationSeconds);
            _state.Value = Opening;
            ApplyState(Opening, animate: true);
        }

        /// <summary>Host: içerik ortaya çıktı.</summary>
        public void ShowContent(BasketContent content)
        {
            var view = content == BasketContent.Laundry ? OpenedLaundry : OpenedMoney;
            _state.Value = view;
            ApplyState(view, animate: false);
        }

        private void OnStateChanged(byte previous, byte next, bool asServer) => ApplyState(next, animate: true);

        private void ApplyState(byte state, bool animate)
        {
            if (state == Opening)
            {
                _openingElapsed = animate ? 0f : -1f;
                return;
            }

            _openingElapsed = -1f;
            transform.localScale = _baseScale;
            if (_moneyContent != null)
            {
                _moneyContent.SetActive(state == OpenedMoney);
            }

            if (_laundryContent != null)
            {
                _laundryContent.SetActive(state != OpenedMoney);
            }

            if ((state == OpenedLaundry || state == OpenedMoney) && _renderer != null)
            {
                // İşaretli para da para gibi görünür (docs/11); fark kasiyer incelemesinde.
                var color = state == OpenedLaundry ? _laundryColor : _moneyColor;
                _block ??= new MaterialPropertyBlock();
                _renderer.GetPropertyBlock(_block);
                _block.SetColor("_BaseColor", color);
                _block.SetColor("_Color", color);
                _renderer.SetPropertyBlock(_block);
            }
        }

        private void Update()
        {
            if (_openingElapsed < 0f)
            {
                return;
            }

            _openingElapsed += Time.deltaTime;
            var t = Mathf.Clamp01(_openingElapsed / Mathf.Max(0.01f, _openSeconds.Value));
            transform.localScale = _baseScale * Mathf.Lerp(1f, _openingScale, Mathf.Sin(t * Mathf.PI));
            if (t >= 1f)
            {
                _openingElapsed = -1f;
                transform.localScale = _baseScale;
            }
        }
    }
}
