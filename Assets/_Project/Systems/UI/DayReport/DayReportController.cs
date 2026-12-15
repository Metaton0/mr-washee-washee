using MrWashee.Economy;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>
    /// Gün sonu hesap ekranını oturuma bağlar: <see cref="DayReportFlow"/> (mantık) ↔ <see cref="DayReportView"/>.
    /// Oyun oturumu kurulunca <see cref="Bind"/> çağrılır (olay yolu, kasa, host mu).
    /// </summary>
    public sealed class DayReportController : MonoBehaviour
    {
        [SerializeField] private DayReportConfig _config;
        [SerializeField] private DayReportView _view;

        public DayReportFlow Flow { get; private set; }

        /// <summary>Oturum başlarken: gün olaylarını dinlemeye başlar. Tekrar çağrılırsa eski bağ kapanır.</summary>
        public void Bind(EventBus bus, Treasury treasury, bool isHost)
        {
            Unbind();
            Flow = new DayReportFlow(bus, treasury.CreateSnapshot, _config.CreateLayout(), isHost);
            Flow.Shown += report => _view.Show(report, Flow.IsAuthority);
            Flow.Closed += _view.Hide;
            _view.ContinueButton.onClick.AddListener(OnContinue);
        }

        /// <summary>"Devam" düğmesi (yalnızca host'ta görünür).</summary>
        public void OnContinue() => Flow?.Confirm();

        private void Unbind()
        {
            if (Flow == null)
            {
                return;
            }

            _view.ContinueButton.onClick.RemoveListener(OnContinue);
            Flow.Dispose();
            Flow = null;
            _view.Hide();
        }

        private void OnDestroy() => Unbind();
    }
}
