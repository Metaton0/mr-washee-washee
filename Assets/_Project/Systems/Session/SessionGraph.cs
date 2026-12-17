using System;
using System.Collections.Generic;
using MrWashee.DayCycle;
using MrWashee.Economy;
using MrWashee.Shared;
using MrWashee.Suspicion;

namespace MrWashee.Session
{
    /// <summary>
    /// Bir oyun oturumunun ortak parçaları: tek olay yolu, tek kasa, tek şüphe ölçeri, tek gün döngüsü ve tohum.
    /// Host'ta yetkili (durumu değiştirir), istemcide yalnızca host'un anlık görüntülerini uygular. Düz C#;
    /// Unity tarafı (<c>VenueSession</c>) bunu kurar, sistemlere dağıtır ve ağdan taşır.
    /// </summary>
    public sealed class SessionGraph : IDisposable
    {
        private readonly DayPlanBook _plans;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        public SessionGraph(EventBus bus, bool isHost, RunSeed seed, Treasury treasury, SuspicionMeter suspicion,
            DayCycleController days, DayPlanBook plans)
        {
            Bus = bus ?? throw new ArgumentNullException(nameof(bus));
            Treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            Suspicion = suspicion ?? throw new ArgumentNullException(nameof(suspicion));
            Days = days ?? throw new ArgumentNullException(nameof(days));
            _plans = plans ?? throw new ArgumentNullException(nameof(plans));
            IsHost = isHost;
            Seed = seed;

            _subscriptions.Add(bus.Subscribe<DayEnded>(_ => AwaitingReport = true));
            _subscriptions.Add(bus.Subscribe<DayReportConfirmed>(_ => AwaitingReport = false));
            _subscriptions.Add(bus.Subscribe<DayStarted>(_ => AwaitingReport = false));
        }

        public EventBus Bus { get; }

        public bool IsHost { get; }

        public RunSeed Seed { get; }

        public Treasury Treasury { get; }

        public SuspicionMeter Suspicion { get; }

        public DayCycleController Days { get; }

        /// <summary>Gün bitti, hesap defteri host'un "Devam"ını bekliyor (yeni gün o zamana kadar açılmaz).</summary>
        public bool AwaitingReport { get; private set; }

        public bool DayRunning => Days.Phase == DayPhase.InProgress;

        /// <summary>Yeni gün açılabilir mi (gün sürmüyor ve önceki günün hesabı onaylandı).</summary>
        public bool CanStartDay => !DayRunning && !AwaitingReport;

        /// <summary>
        /// Host için oturumu kurar. <paramref name="lastCompletedDay"/>: devam edilen oyunda kayıttaki günden bir önceki.
        /// </summary>
        public static SessionGraph CreateHost(EventBus bus, RunSeed seed, EconomyConfig economy, SuspicionConfig suspicion,
            DayPlanBook plans, PlayerId hostPlayer, int lastCompletedDay)
        {
            Require(economy, suspicion);
            return new SessionGraph(bus, true, seed, economy.CreateTreasury(bus, true), suspicion.CreateMeter(bus, true),
                new DayCycleController(bus, true, hostPlayer, lastCompletedDay), plans);
        }

        /// <summary>İstemci için: kasa, şüphe ve gün host'tan gelen anlık görüntülerle güncellenir.</summary>
        public static SessionGraph CreateClient(EventBus bus, RunSeed seed, EconomyConfig economy, SuspicionConfig suspicion,
            DayPlanBook plans)
        {
            Require(economy, suspicion);
            return new SessionGraph(bus, false, seed, economy.CreateTreasury(bus, false), suspicion.CreateMeter(bus, false),
                new DayCycleController(bus, false, default), plans);
        }

        /// <summary>Host: sıradaki günü açar (<c>DayStarted</c>). Açılamıyorsa false.</summary>
        public bool StartNextDay()
        {
            if (!IsHost || !CanStartDay)
            {
                return false;
            }

            Days.StartDay(_plans.PlanFor(Days.DayNumber + 1));
            return true;
        }

        /// <summary>Host: "Günü bitir" isteği. Host isterse gün biter; istemci isterse host'un onayını bekler.</summary>
        public bool RequestEndDay(PlayerId requester) => IsHost && DayRunning && Days.RequestEndDay(requester);

        public void Tick(float deltaSeconds)
        {
            if (IsHost && deltaSeconds > 0f)
            {
                Days.Tick(deltaSeconds);
            }
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
            Suspicion.Dispose();
        }

        private static void Require(EconomyConfig economy, SuspicionConfig suspicion)
        {
            if (economy == null)
            {
                throw new ArgumentNullException(nameof(economy));
            }

            if (suspicion == null)
            {
                throw new ArgumentNullException(nameof(suspicion));
            }
        }
    }
}
