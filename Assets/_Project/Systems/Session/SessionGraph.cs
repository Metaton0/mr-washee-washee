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
        private RandomEvents _randomEvents;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        /// <summary>Host: kırılan eşyaların tamir bedeli (docs/13). İstemcide null.</summary>
        private RepairPayment _repairs;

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
            // Baskın: oyun biter (docs/04). Gün sayacı durur, yeni gün açılmaz; istemcide olay ağdan gelir.
            _subscriptions.Add(bus.Subscribe<VenueRaided>(_ => IsRaided = true));
        }

        /// <summary>Host: polis rüşveti ve baskın (Suspicion, #19). İstemcide null.</summary>
        public PoliceBribe Police { get; private set; }

        /// <summary>Host: günlük sivil polis planı (Suspicion, #19). İstemcide null.</summary>
        public CopDirector Cops { get; private set; }

        /// <summary>Rüşvet ödenemedi, mekan kapandı (oyun bitti).</summary>
        public bool IsRaided { get; private set; }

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
        public bool CanStartDay => !DayRunning && !AwaitingReport && !IsRaided;

        /// <summary>
        /// Host için oturumu kurar. <paramref name="lastCompletedDay"/>: devam edilen oyunda kayıttaki günden bir önceki.
        /// </summary>
        /// <param name="bribeMultiplier">O anki oyuncu sayısının rüşvet tabanı çarpanı (Roles <c>ExtortionBase</c>); null = ×1.</param>
        /// <param name="randomEvents">Günlere tohumdan eklenen olaylar (docs/30, öneri); null = yalnızca gün tanımındakiler.</param>
        /// <param name="copFrequency">O anki oyuncu sayısının olay sıklığı çarpanı (Roles <c>IncidentFrequency</c>); null = ×1.</param>
        public static SessionGraph CreateHost(EventBus bus, RunSeed seed, EconomyConfig economy, SuspicionConfig suspicion,
            DayPlanBook plans, PlayerId hostPlayer, int lastCompletedDay, Func<float> bribeMultiplier = null,
            Func<float> copFrequency = null, RandomEvents randomEvents = null)
        {
            Require(economy, suspicion);
            var treasury = economy.CreateTreasury(bus, true);
            var meter = suspicion.CreateMeter(bus, true);
            // Sıra önemli (olay yolu kayıt sırasıyla çağırır): şüphe ölçeri gece düşüşünü yapar, sonra rüşvet alınır,
            // sonra polis planı düşmüş şüpheyle yapılır; gün döngüsü en son.
            var police = new PoliceBribe(suspicion.CreateBribeRules(), meter, treasury, bus, bribeMultiplier);
            var cops = new CopDirector(suspicion.CreateCopRules(), meter, bus, seed, copFrequency);
            var graph = new SessionGraph(bus, true, seed, treasury, meter,
                new DayCycleController(bus, true, hostPlayer, lastCompletedDay), plans);
            graph.Police = police;
            graph.Cops = cops;
            graph._randomEvents = randomEvents;
            graph._repairs = new RepairPayment(bus, treasury);
            // Yeni hesap "Devam" ile başlar: akşamki harcama ve sabahki rüşvet ertesi günün defterinde görünür.
            graph._subscriptions.Add(bus.Subscribe<DayReportConfirmed>(_ => treasury.ResetLedger()));
            return graph;
        }

        /// <summary>İstemci için: kasa, şüphe ve gün host'tan gelen anlık görüntülerle güncellenir.</summary>
        public static SessionGraph CreateClient(EventBus bus, RunSeed seed, EconomyConfig economy, SuspicionConfig suspicion,
            DayPlanBook plans)
        {
            Require(economy, suspicion);
            return new SessionGraph(bus, false, seed, economy.CreateTreasury(bus, false), suspicion.CreateMeter(bus, false),
                new DayCycleController(bus, false, default), plans);
        }

        private Func<bool> _openingHeld;

        /// <summary>Host: bu koşul doğruyken gün saati ve gün olayları bekler (1. gün, yaşlı adam gidene kadar).</summary>
        public void HoldOpeningWhile(Func<bool> held) => _openingHeld = held;

        /// <summary>Gün açıldı ama saati henüz işlemiyor. Müşteri akışı da buna bakar.</summary>
        public bool OpeningHeld => DayRunning && _openingHeld != null && _openingHeld();

        /// <summary>Host: sıradaki günü açar (<c>DayStarted</c>). Açılamıyorsa false.</summary>
        public bool StartNextDay()
        {
            if (!IsHost || !CanStartDay)
            {
                return false;
            }

            var plan = _plans.PlanFor(Days.DayNumber + 1);
            Days.StartDay(_randomEvents != null ? _randomEvents.AddTo(plan, Seed) : plan);
            return true;
        }

        /// <summary>Host: "Günü bitir" isteği. Host isterse gün biter; istemci isterse host'un onayını bekler.</summary>
        public bool RequestEndDay(PlayerId requester)
        {
            if (!IsHost || !DayRunning || IsRaided || !Days.RequestEndDay(requester))
            {
                return false;
            }

            if (DayRunning)
            {
                Bus.Publish(new DayEndAsked(requester));
            }

            return true;
        }

        /// <summary>Host: bir oyuncunun "Günü bitir" isteği onay bekliyor.</summary>
        public bool EndDayAsked => DayRunning && Days.PendingEndRequest.HasValue;

        public void Tick(float deltaSeconds)
        {
            if (IsHost && !IsRaided && deltaSeconds > 0f && !OpeningHeld)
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
            Cops?.Dispose();
            Police?.Dispose();
            _repairs?.Dispose();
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
