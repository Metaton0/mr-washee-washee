using System;
using MrWashee.Shared;

namespace MrWashee.Suspicion
{
    /// <summary>
    /// Her gün başında sivil polis planını yayınlar (<see cref="CopVisitsPlanned"/>, yalnızca host).
    /// Şüphe durumu gece düşüşünden sonraki değerdir: <see cref="SuspicionMeter"/> bundan önce kurulmalı
    /// (olay yolu dinleyicileri kayıt sırasıyla çağırır).
    /// </summary>
    public sealed class CopDirector : IDisposable
    {
        private readonly CopRules _rules;
        private readonly CopRoster _roster;
        private readonly SuspicionMeter _meter;
        private readonly EventBus _bus;
        private readonly RunSeed _seed;
        private readonly Func<float> _frequencyMultiplier;
        private readonly IDisposable _subscription;
        private readonly IDisposable _events;

        public CopDirector(CopRules rules, SuspicionMeter meter, EventBus bus, RunSeed seed, Func<float> frequencyMultiplier = null)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _meter = meter ?? throw new ArgumentNullException(nameof(meter));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            if (!meter.IsAuthority)
            {
                throw new InvalidOperationException("Polis planı yalnızca host'ta kurulur.");
            }

            _seed = seed;
            _frequencyMultiplier = frequencyMultiplier ?? (() => 1f);
            _roster = CopRoster.Create(rules, seed);
            _subscription = _bus.Subscribe<DayStarted>(OnDayStarted);
            _events = _bus.Subscribe<DayEventTriggered>(OnDayEvent);
        }

        /// <summary>Bu oyunun kılık ve geçerli işaretleri.</summary>
        public CopRoster Roster => _roster;

        public void Dispose()
        {
            _subscription.Dispose();
            _events.Dispose();
        }

        /// <summary>
        /// Rastgele olaylar (docs/30, öneri): habersiz denetçi arkaya da bakar; bakkalın ihbarı plan dışı bir polis getirir.
        /// Gün sürerken yeni bir <see cref="CopVisitsPlanned"/> ile gelir, günün planına eklenir.
        /// </summary>
        private void OnDayEvent(DayEventTriggered e)
        {
            var inspects = string.Equals(e.EventId, RandomEventIds.Inspector, StringComparison.Ordinal);
            if (e.DayNumber < _rules.FirstDay || (!inspects && !string.Equals(e.EventId, RandomEventIds.GrocerTip, StringComparison.Ordinal)))
            {
                return;
            }

            var random = _seed.CreateRandom("Suspicion/cops/" + e.EventId + "/day" + e.DayNumber);
            _bus.Publish(new CopVisitsPlanned(e.DayNumber, new[] { CopPlanner.Extra(_rules, _roster, inspects, random) }));
        }

        private void OnDayStarted(DayStarted e)
        {
            var random = _seed.CreateRandom("Suspicion/cops/day" + e.DayNumber);
            var visits = CopPlanner.Plan(_rules, _roster, e.DayNumber, _meter.Level, _frequencyMultiplier(), random);
            _bus.Publish(new CopVisitsPlanned(e.DayNumber, visits));
        }
    }
}
