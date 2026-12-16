using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Baskets
{
    /// <summary>
    /// Tezgahtaki sepet (greybox): E → açılış başlar. Açılış sırasında yavaşça büyür (herkes görsün), açılınca içeriğe
    /// göre renk alır. Görünüm geçici; görsel stil seçilince değişir.
    /// </summary>
    /// <remarks>Öneri: Sepeti tezgahtaki herhangi bir oyuncu açabilir (docs/11'de kim açar yazmıyor).</remarks>
    public sealed class BasketInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private Renderer _renderer;
        [SerializeField] private string _promptKey = "player.prompt.use";
        [SerializeField] private Color _laundryColor = new Color(0.55f, 0.75f, 0.95f);
        [SerializeField] private Color _moneyColor = new Color(0.3f, 0.8f, 0.35f);

        [Tooltip("Açılış sırasında ulaşılan ölçek çarpanı.")]
        [Min(1f)] [SerializeField] private float _openingScale = 1.25f;

        private BasketsController _controller;
        private int _basketId;
        private Vector3 _baseScale;
        private float _openingDuration;
        private float _openingElapsed = -1f;

        public string PromptKey => _promptKey;

        public void Setup(BasketsController controller, int basketId)
        {
            _controller = controller;
            _basketId = basketId;
            _baseScale = transform.localScale;
        }

        public bool CanInteract(PlayerId actor) =>
            _controller != null && _controller.Counter != null && _controller.Counter.CanOpen(_basketId);

        public void Interact(PlayerId actor)
        {
            if (CanInteract(actor))
            {
                _controller.Counter.TryOpen(_basketId);
            }
        }

        public void ShowOpening(float durationSeconds)
        {
            _openingDuration = Mathf.Max(0.01f, durationSeconds);
            _openingElapsed = 0f;
        }

        public void ShowContent(BasketContent content)
        {
            _openingElapsed = -1f;
            transform.localScale = _baseScale;
            if (_renderer != null)
            {
                // İşaretli para da para gibi görünür (docs/11); fark kasiyer incelemesinde.
                _renderer.material.color = content == BasketContent.Laundry ? _laundryColor : _moneyColor;
            }
        }

        private void Update()
        {
            if (_openingElapsed < 0f)
            {
                return;
            }

            _openingElapsed += Time.deltaTime;
            var t = Mathf.Clamp01(_openingElapsed / _openingDuration);
            transform.localScale = _baseScale * Mathf.Lerp(1f, _openingScale, Mathf.Sin(t * Mathf.PI));
        }
    }
}
