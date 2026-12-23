using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.DayCycle
{
    /// <summary>
    /// Host: gün boyunca olayları sayar (<see cref="DayStats"/>), gün bitince ödülleri hesaplayıp
    /// <see cref="DayAwardsReady"/> yayınlar (docs/27). İstemcide kurulmaz; ödüller oturumdan RPC ile gelir. Düz C#.
    /// </summary>
    public sealed class DayAwardsTracker : IDisposable
    {
        private readonly EventBus _bus;
        private readonly AwardSettings _settings;
        private readonly Func<IReadOnlyCollection<PlayerId>> _roster;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        public DayStats Stats { get; } = new DayStats();

        /// <summary>Son hesaplanan ekran; gün bitmeden <c>null</c>.</summary>
        public DayAwards Last { get; private set; }

        /// <param name="roster">Oturumdaki oyuncular (Sakin kalan ödülü hiç olay yaşamayanı da bilmeli). <c>null</c> olabilir.</param>
        public DayAwardsTracker(EventBus bus, AwardSettings settings, Func<IReadOnlyCollection<PlayerId>> roster)
        {
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _roster = roster;

            _subscriptions.Add(bus.Subscribe<DayStarted>(_ => Stats.Reset()));
            _subscriptions.Add(bus.Subscribe<DayEnded>(OnDayEnded));
            _subscriptions.Add(bus.Subscribe<PropBroken>(_ => Stats.PropsBrokenTotal++));
            _subscriptions.Add(bus.Subscribe<PropBrokenBy>(OnPropBrokenBy));
            _subscriptions.Add(bus.Subscribe<NpcKnockedDownBy>(e => Stats.For(e.Player).KnockDowns++));
            _subscriptions.Add(bus.Subscribe<NpcThrownOutBy>(e => Stats.For(e.Player).ThrownOut++));
            _subscriptions.Add(bus.Subscribe<CheaterCaught>(OnCheaterCaught));
            _subscriptions.Add(bus.Subscribe<CheatAccused>(OnCheatAccused));
            _subscriptions.Add(bus.Subscribe<MachineRepaired>(e => Stats.For(e.RepairedBy).MachineRepairs++));
            _subscriptions.Add(bus.Subscribe<BrawlHappened>(_ => Stats.Brawls++));
            _subscriptions.Add(bus.Subscribe<GangResolved>(e => Stats.Gang = e.Outcome));
            _subscriptions.Add(bus.Subscribe<VenueRaided>(_ => Stats.Raided = true));
        }

        private void OnPropBrokenBy(PropBrokenBy e)
        {
            var p = Stats.For(e.Player);
            p.PropsBroken++;
            p.RepairCost += Math.Max(0, e.RepairCost);
        }

        private void OnCheaterCaught(CheaterCaught e)
        {
            Stats.CheatersCaughtTotal++;
            Stats.For(e.CaughtBy).CheatersCaught++;
        }

        private void OnCheatAccused(CheatAccused e)
        {
            if (e.Result == CheatAccusationResult.FalseAccusation)
            {
                Stats.For(e.Accuser).FalseAccusations++;
            }
        }

        private void OnDayEnded(DayEnded e)
        {
            Last = AwardCalculator.Calculate(Stats, _roster?.Invoke(), _settings);
            _bus.Publish(new DayAwardsReady(e.DayNumber, Last.HeadlineKey, Last.Awards));
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }
    }
}
