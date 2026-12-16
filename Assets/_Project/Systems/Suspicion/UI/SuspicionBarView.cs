using System;
using MrWashee.Shared;
using UnityEngine;
using UnityEngine.UI;

namespace MrWashee.Suspicion
{
    /// <summary>
    /// HUD'daki şüphe barı (greybox). <see cref="SuspicionChanged"/> olayını dinler: bar açılmadıysa (4. günden önce)
    /// gizli kalır, açıldıysa doluluk 0-100'e göre. Metin yok; başlık gerekirse prefab'da yerelleştirme tablosundan gelir.
    /// Oyun oturumu kurulunca <see cref="Bind"/> çağrılır.
    /// &gt; Öneri: görünüm geçici, görsel stil seçilince değişir.
    /// </summary>
    public sealed class SuspicionBarView : MonoBehaviour
    {
        [Tooltip("Bar açılınca görünen kök (bar + çerçeve).")]
        [SerializeField] private GameObject _root;

        [Tooltip("Doluluk gösteren Image (Image Type: Filled).")]
        [SerializeField] private Image _fill;

        private IDisposable _subscription;

        /// <summary>Olay yoluna bağlanır ve mevcut durumu hemen çizer. Tekrar çağrılırsa eski bağ kapanır.</summary>
        public void Bind(EventBus bus, SuspicionMeter meter)
        {
            if (bus == null)
            {
                throw new ArgumentNullException(nameof(bus));
            }

            if (meter == null)
            {
                throw new ArgumentNullException(nameof(meter));
            }

            Unbind();
            _subscription = bus.Subscribe<SuspicionChanged>(Render);
            Render(new SuspicionChanged(meter.Value, meter.Excess, meter.IsRevealed));
        }

        private void Awake()
        {
            if (_root != null)
            {
                _root.SetActive(false);
            }
        }

        private void Render(SuspicionChanged e)
        {
            if (_root != null)
            {
                _root.SetActive(e.IsRevealed);
            }

            if (_fill != null)
            {
                _fill.fillAmount = e.Value / SuspicionRules.MaxValue;
            }
        }

        private void Unbind()
        {
            _subscription?.Dispose();
            _subscription = null;
        }

        private void OnDestroy() => Unbind();
    }
}
