using System;
using MrWashee.Shared;

namespace MrWashee.UI
{
    /// <summary>
    /// Gün sonu gazetesinin (ödül ekranı, docs/27) akışı. Ödüller gelince (<see cref="DayAwardsReady"/>) açılır,
    /// hesap defterinin üstünde durur. Süre dolunca kendiliğinden kapanır. Host "Geç"e basınca
    /// <see cref="DayAwardsDismissed"/> yayınlar ve ekran herkeste kapanır; istemcinin "Geç"i yalnızca kendi ekranını kapatır.
    /// Yeni gün başlayınca (<see cref="DayStarted"/>) da kapanır. Düz C#.
    /// </summary>
    public sealed class DayAwardsFlow : IDisposable
    {
        private readonly EventBus _bus;
        private readonly float _showSeconds;
        private readonly IDisposable[] _subscriptions;

        public bool IsAuthority { get; }

        /// <summary>Açık gazete; kapalıyken <c>null</c>.</summary>
        public DayAwardsReady? Current { get; private set; }

        public bool IsOpen => Current.HasValue;

        /// <summary>Kendiliğinden kapanmaya kalan süre (sn).</summary>
        public float Remaining { get; private set; }

        public event Action<DayAwardsReady> Shown;

        public event Action Closed;

        public DayAwardsFlow(EventBus bus, float showSeconds, bool isAuthority)
        {
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _showSeconds = Math.Max(0.1f, showSeconds);
            IsAuthority = isAuthority;
            _subscriptions = new[]
            {
                bus.Subscribe<DayAwardsReady>(Open),
                bus.Subscribe<DayAwardsDismissed>(e => CloseIfDay(e.DayNumber)),
                bus.Subscribe<DayStarted>(_ => Close())
            };
        }

        /// <summary>Gerçek zaman ilerler (oyun duraklasa da; <c>Time.unscaledDeltaTime</c>).</summary>
        public void Tick(float deltaSeconds)
        {
            if (!IsOpen)
            {
                return;
            }

            Remaining -= deltaSeconds;
            if (Remaining <= 0f)
            {
                Close();
            }
        }

        /// <summary>"Geç": host herkeste kapatır, istemci yalnızca kendinde.</summary>
        public void Skip()
        {
            if (!IsOpen)
            {
                return;
            }

            if (IsAuthority)
            {
                _bus.Publish(new DayAwardsDismissed(Current.Value.DayNumber));
            }
            else
            {
                Close();
            }
        }

        private void Open(DayAwardsReady awards)
        {
            Current = awards;
            Remaining = _showSeconds;
            Shown?.Invoke(awards);
        }

        private void CloseIfDay(int dayNumber)
        {
            if (IsOpen && Current.Value.DayNumber == dayNumber)
            {
                Close();
            }
        }

        private void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            Current = null;
            Remaining = 0f;
            Closed?.Invoke();
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }
        }
    }
}
