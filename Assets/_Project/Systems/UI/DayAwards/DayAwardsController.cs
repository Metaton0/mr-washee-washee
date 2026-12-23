using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>
    /// Gün sonu gazetesini oturuma bağlar: <see cref="DayAwardsFlow"/> (mantık) ↔ <see cref="DayAwardsView"/>.
    /// Oyun oturumu kurulunca <see cref="Bind"/> çağrılır.
    /// </summary>
    public sealed class DayAwardsController : MonoBehaviour
    {
        [Tooltip("Süreler (gösterme, basılma) buradan okunur.")]
        [SerializeField] private DayReportConfig _config;
        [SerializeField] private DayAwardsView _view;

        public DayAwardsFlow Flow { get; private set; }

        /// <summary>Oturum başlarken. Tekrar çağrılırsa eski bağ kapanır.</summary>
        public void Bind(EventBus bus, bool isHost)
        {
            Unbind();
            Flow = new DayAwardsFlow(bus, _config.AwardsShowSeconds, isHost);
            Flow.Shown += awards => _view.Show(awards, _config.AwardsPrintSeconds);
            Flow.Closed += _view.Hide;
            _view.SkipButton.onClick.AddListener(OnSkip);
            _view.PhotoButton.onClick.AddListener(OnPhoto);
        }

        public void OnSkip() => Flow?.Skip();

        public void OnPhoto()
        {
            var path = _view.SavePhoto();
            Debug.Log("[DayAwards] Fotoğraf: " + path, this);
        }

        private void Update() => Flow?.Tick(Time.unscaledDeltaTime);

        private void Unbind()
        {
            if (Flow == null)
            {
                return;
            }

            _view.SkipButton.onClick.RemoveListener(OnSkip);
            _view.PhotoButton.onClick.RemoveListener(OnPhoto);
            Flow.Dispose();
            Flow = null;
            _view.Hide();
        }

        private void OnDestroy() => Unbind();
    }
}
