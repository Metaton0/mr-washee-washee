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
        }

        /// <summary>Bu oyunun kılık ve geçerli işaretleri.</summary>
        public CopRoster Roster => _roster;

        public void Dispose() => _subscription.Dispose();

        private void OnDayStarted(DayStarted e)
        {
            var random = _seed.CreateRandom("Suspicion/cops/day" + e.DayNumber);
            var visits = CopPlanner.Plan(_rules, _roster, e.DayNumber, _meter.Level, _frequencyMultiplier(), random);
            _bus.Publish(new CopVisitsPlanned(e.DayNumber, visits));
        }
    }
}
