using System;
using MrWashee.Shared;

namespace MrWashee.Venue
{
    /// <summary>
    /// Mekanın elektriği (docs/30, öneri), düz C#, yalnızca host: olay gelince kesilir; biri sigortayı kaldırınca, süre dolunca ya da
    /// gün bitince gelir.
    /// </summary>
    public sealed class PowerGrid : IDisposable
    {
        private readonly EventBus _bus;
        private readonly float _outageSeconds;
        private readonly IDisposable[] _subscriptions;
        private float _left;

        public PowerGrid(EventBus bus, float outageSeconds)
        {
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _outageSeconds = Math.Max(0f, outageSeconds);
            _subscriptions = new[]
            {
                bus.Subscribe<DayEventTriggered>(e =>
                {
                    if (string.Equals(e.EventId, RandomEventIds.PowerCut, StringComparison.Ordinal))
                    {
                        Cut();
                    }
                }),
                bus.Subscribe<DayEnded>(_ => Restore())
            };
        }

        public bool IsOn { get; private set; } = true;

        /// <summary>Kendiliğinden gelmesine kalan süre (sn).</summary>
        public float SecondsLeft => _left;

        public void Cut()
        {
            if (!IsOn || _outageSeconds <= 0f)
            {
                return;
            }

            _left = _outageSeconds;
            Set(false);
        }

        /// <summary>Sigorta kaldırıldı. Elektrik zaten varsa <c>false</c>.</summary>
        public bool Restore()
        {
            if (IsOn)
            {
                return false;
            }

            _left = 0f;
            Set(true);
            return true;
        }

        public void Tick(float deltaSeconds)
        {
            if (IsOn)
            {
                return;
            }

            _left -= deltaSeconds;
            if (_left <= 0f)
            {
                Restore();
            }
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }
        }

        private void Set(bool on)
        {
            IsOn = on;
            _bus.Publish(new PowerChanged(on));
        }
    }
}
