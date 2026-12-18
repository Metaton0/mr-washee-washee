using System;
using MrWashee.Shared;

namespace MrWashee.Suspicion
{
    /// <summary>
    /// Baskın (kaybetme) ekranının akışı (düz C#). <see cref="VenueRaided"/> gelince açılır ve bir daha kapanmaz;
    /// oyuncu ana menüye döner. Kayda ne olacağı açık soru (docs/07): şimdilik kayıt silinmez, son gün sonu kaydı kalır.
    /// </summary>
    public sealed class RaidScreenFlow : IDisposable
    {
        private readonly IDisposable _subscription;

        public RaidScreenFlow(EventBus bus)
        {
            if (bus == null)
            {
                throw new ArgumentNullException(nameof(bus));
            }

            _subscription = bus.Subscribe<VenueRaided>(OnRaided);
        }

        public bool IsShown { get; private set; }

        public int DayNumber { get; private set; }

        public int Bribe { get; private set; }

        public event Action Shown;

        public void Dispose() => _subscription.Dispose();

        private void OnRaided(VenueRaided e)
        {
            if (IsShown)
            {
                return;
            }

            IsShown = true;
            DayNumber = e.DayNumber;
            Bribe = e.Bribe;
            Shown?.Invoke();
        }
    }
}
