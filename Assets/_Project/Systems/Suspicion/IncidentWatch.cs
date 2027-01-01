using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Suspicion
{
    /// <summary>
    /// Başka sistemlerin olaylarından üç şüphe olayını çıkarır ve <see cref="SuspicionIncident"/> olarak yayınlar
    /// (docs/10, düz C#, yalnızca host; <see cref="SuspicionMeter"/> kurar):
    /// <list type="bullet">
    /// <item>Normal çamaşır müşterisi hizmet alıp çıktı → <see cref="SuspicionIncidentKind.LaundryCustomerServed"/>
    /// (günlük sınırı sayaç uygular).</item>
    /// <item>Tezgahta şifreyi söylemeyen biri (polis hariç; polisin kendi olayı var) gazinoya yönlendirildi →
    /// <see cref="SuspicionIncidentKind.UnauthorizedCasinoEntry"/>. Tezgah konuşması görülmeyen ya da kendiliğinden
    /// (self servis) yönlendirilen müşteri sayılmaz.</item>
    /// <item>Sivil polis çamaşırhanedeyken aklama yükü çalışıyor → <see cref="SuspicionIncidentKind.LaunderingNearCop"/>,
    /// polis başına yük başına bir kez. Polisin gördüğü para çuvalı da aynı olaydır; o çuval makineye girince ikinci kez
    /// sayılmaz (docs/04 "Para çuvalı").</item>
    /// </list>
    /// </summary>
    /// <remarks>
    /// Öneri: "4 m içinde" yerine "polis çamaşırhanede" (geldi, gazinoya alınmadı, çıkmadı) sayılır; çamaşırhane
    /// küçük, makineler ve tezgah aynı odada. Konum gerekirse bu sınıf bir mesafe sorgusu alacak şekilde genişler.
    /// </remarks>
    public sealed class IncidentWatch : IDisposable
    {
        private readonly EventBus _bus;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly Dictionary<int, bool> _saidPassword = new Dictionary<int, bool>();
        private readonly HashSet<int> _copsInLaundromat = new HashSet<int>();
        private readonly HashSet<int> _inCasino = new HashSet<int>();
        private readonly Dictionary<int, int> _loadByMachine = new Dictionary<int, int>();
        private readonly HashSet<long> _counted = new HashSet<long>();
        private readonly HashSet<long> _seenSacks = new HashSet<long>();
        private int _nextLoad;

        public IncidentWatch(EventBus bus)
        {
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _subscriptions.Add(_bus.Subscribe<DayStarted>(_ => Clear()));
            _subscriptions.Add(_bus.Subscribe<DayEnded>(_ => Clear()));
            _subscriptions.Add(_bus.Subscribe<CustomerSpoke>(OnSpoke));
            _subscriptions.Add(_bus.Subscribe<CustomerArrived>(OnArrived));
            _subscriptions.Add(_bus.Subscribe<CustomerRouted>(OnRouted));
            _subscriptions.Add(_bus.Subscribe<CustomerLeft>(OnLeft));
            _subscriptions.Add(_bus.Subscribe<LaunderLoadStarted>(OnLoadStarted));
            _subscriptions.Add(_bus.Subscribe<MoneySackSeen>(OnSackSeen));
            _subscriptions.Add(_bus.Subscribe<LaunderLoadFinished>(e => _loadByMachine.Remove(e.MachineIndex)));
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void Clear()
        {
            _saidPassword.Clear();
            _copsInLaundromat.Clear();
            _inCasino.Clear();
            _loadByMachine.Clear();
            _counted.Clear();
            _seenSacks.Clear();
        }

        private void OnSpoke(CustomerSpoke e) => _saidPassword[e.CustomerId] = e.SaysPassword;

        private void OnArrived(CustomerArrived e)
        {
            if (!IsCop(e.TypeId))
            {
                return;
            }

            _copsInLaundromat.Add(e.CustomerId);
            foreach (var load in _loadByMachine.Values)
            {
                CountNearCop(e.CustomerId, load);
            }
        }

        private void OnRouted(CustomerRouted e)
        {
            if (e.Destination != CustomerDestination.Casino)
            {
                _inCasino.Remove(e.CustomerId);
                return;
            }

            _inCasino.Add(e.CustomerId);

            if (IsCop(e.TypeId))
            {
                // Gazinoya geçen polis artık çamaşırhanede değil (kendi olayı CopLedIntoCasino).
                _copsInLaundromat.Remove(e.CustomerId);
                return;
            }

            if (!e.SelfService && _saidPassword.TryGetValue(e.CustomerId, out var said) && !said)
            {
                Publish(SuspicionIncidentKind.UnauthorizedCasinoEntry);
            }
        }

        private void OnLeft(CustomerLeft e)
        {
            _saidPassword.Remove(e.CustomerId);
            _copsInLaundromat.Remove(e.CustomerId);
            if (!_inCasino.Remove(e.CustomerId) && e.Reason == CustomerLeaveReason.Served && string.Equals(e.TypeId, CustomerTypeIds.Laundry, StringComparison.Ordinal))
            {
                Publish(SuspicionIncidentKind.LaundryCustomerServed);
            }
        }

        private void OnLoadStarted(LaunderLoadStarted e)
        {
            var load = ++_nextLoad;
            _loadByMachine[e.MachineIndex] = load;
            foreach (var cop in _copsInLaundromat)
            {
                if (e.SackId != 0 && _seenSacks.Contains(Pair(cop, e.SackId)))
                {
                    _counted.Add(Pair(cop, load)); // Aynı parayı çuvaldayken görmüştü.
                }
                else
                {
                    CountNearCop(cop, load);
                }
            }
        }

        private void OnSackSeen(MoneySackSeen e)
        {
            if (_seenSacks.Add(Pair(e.CopId, e.SackId)))
            {
                Publish(SuspicionIncidentKind.LaunderingNearCop);
            }
        }

        private void CountNearCop(int copId, int load)
        {
            if (_counted.Add(Pair(copId, load)))
            {
                Publish(SuspicionIncidentKind.LaunderingNearCop);
            }
        }

        private static long Pair(int copId, int other) => ((long)copId << 32) | (uint)other;

        private void Publish(SuspicionIncidentKind kind) => _bus.Publish(new SuspicionIncident(kind));

        private static bool IsCop(string typeId) => string.Equals(typeId, CustomerTypeIds.Cop, StringComparison.Ordinal);
    }
}
