using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Customers
{
    /// <summary>Bir sivil polisin görünüşü ve işaretleri (docs/11 "Sivil polis"). Kimlikler sabit metin id.</summary>
    public readonly struct CopVisitSpec
    {
        public CopVisitSpec(string disguiseId, IReadOnlyList<string> signIds, bool knowsPassword, bool inspects = false)
        {
            Inspects = inspects;
            DisguiseId = disguiseId ?? string.Empty;
            SignIds = signIds ?? Array.Empty<string>();
            KnowsPassword = knowsPassword;
        }

        /// <summary>Kılık id'si (ör. <c>retired_uncle</c>). Yalnızca görünüş.</summary>
        public string DisguiseId { get; }

        /// <summary>Gösterdiği işaretler (ör. <c>police_boots</c>).</summary>
        public IReadOnlyList<string> SignIds { get; }

        /// <summary>Arkaya bakmak ister mi (#164).</summary>
        public bool Inspects { get; }

        /// <summary>Kapı şifresini biliyor mu.</summary>
        public bool KnowsPassword { get; }

        public bool Shows(string signId)
        {
            foreach (var id in SignIds)
            {
                if (string.Equals(id, signId, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>
    /// Sivil polis müşterileri (docs/11 "Polisle ne olur"), düz C#, yalnızca host. Günün polis planı
    /// (<see cref="Plan"/>; Suspicion'ın planından gelir) müşteri akışına <see cref="TypeId"/> tipinde gelişler olarak girer.
    /// Polis çamaşır müşterisi gibi tezgaha gelir. Gelen her <c>cop</c> sıradaki ziyaretin kılığını ve işaretlerini alır.
    /// Çamaşırhanecinin hamlesi şüpheye yazılır (<see cref="SuspicionIncident"/>; miktarlar Suspicion ayarında):
    /// makinede yıkayıp çıkarsa <c>CopServedAsCustomer</c>, gazinoya yollanırsa <c>CopLedIntoCasino</c>,
    /// reddedilir, dışarı atılır ya da dövülürse <c>CopThrownOut</c>.
    /// </summary>
    public sealed class CopVisits : IDisposable
    {
        /// <summary>Polisin müşteri tipi id'si.</summary>
        public const string TypeId = "cop";

        private readonly EventBus _bus;
        private readonly Queue<CopVisitSpec> _pending = new Queue<CopVisitSpec>();
        private readonly Dictionary<int, CopVisitSpec> _active = new Dictionary<int, CopVisitSpec>();
        private readonly HashSet<int> _counted = new HashSet<int>();
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        public CopVisits(EventBus bus)
        {
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _subscriptions.Add(_bus.Subscribe<CustomerArrived>(OnArrived));
            _subscriptions.Add(_bus.Subscribe<CustomerRouted>(OnRouted));
            _subscriptions.Add(_bus.Subscribe<CustomerLeft>(OnLeft));
        }

        /// <summary>Bir polis geldi ve ziyaretini aldı (görünüş için).</summary>
        public event Action<int, CopVisitSpec> Assigned;

        public int PendingCount => _pending.Count;

        /// <summary>
        /// Günün polisleri: gelişleri <paramref name="firstTime"/> ile <paramref name="lastTime"/> arasına eşit aralıkla
        /// dağıtır, sırası gelen <c>cop</c> gelişine bir ziyaret verir. Önceki günden kalan bekleyen ziyaretler silinir.
        /// </summary>
        /// <returns>Akışa eklenecek gelişler (zamana göre sıralı).</returns>
        public IReadOnlyList<PlannedArrival> Plan(IReadOnlyList<CopVisitSpec> visits, float firstTime, float lastTime)
        {
            _pending.Clear();
            var arrivals = new List<PlannedArrival>();
            if (visits == null || visits.Count == 0)
            {
                return arrivals;
            }

            lastTime = Math.Max(firstTime, lastTime);
            for (var i = 0; i < visits.Count; i++)
            {
                _pending.Enqueue(visits[i]);
                var t = visits.Count == 1 ? firstTime : firstTime + (lastTime - firstTime) * i / (visits.Count - 1);
                arrivals.Add(new PlannedArrival(t, TypeId));
            }

            return arrivals;
        }

        /// <summary>Gün sürerken eklenen plan dışı ziyaret (rastgele olay): sıradaki ilk polis odur, bekleyenler silinmez.</summary>
        public IReadOnlyList<PlannedArrival> AddNow(IReadOnlyList<CopVisitSpec> visits, float time)
        {
            var arrivals = new List<PlannedArrival>();
            if (visits == null || visits.Count == 0)
            {
                return arrivals;
            }

            var waiting = _pending.ToArray();
            _pending.Clear();
            foreach (var visit in visits)
            {
                _pending.Enqueue(visit);
                arrivals.Add(new PlannedArrival(time, TypeId));
            }

            foreach (var visit in waiting)
            {
                _pending.Enqueue(visit);
            }

            return arrivals;
        }

        public bool TryGetVisit(int customerId, out CopVisitSpec visit) => _active.TryGetValue(customerId, out visit);

        public bool IsCop(int customerId) => _active.ContainsKey(customerId);

        /// <summary>
        /// Şifreyi bilen polis (docs/11, şüphe ≥ 80) tezgahta eski müşteri gibi konuşur, şifreyi söyler:
        /// <see cref="CustomerTypeIds.Regular"/>. Bilmeyen ya da polis olmayan için <c>null</c>.
        /// </summary>
        public string SpeakAs(int customerId) =>
            _active.TryGetValue(customerId, out var visit) && visit.KnowsPassword ? CustomerTypeIds.Regular : null;

        /// <summary>Gün bitti: bekleyen ve içerideki polisler unutulur.</summary>
        public void EndDay()
        {
            _pending.Clear();
            _active.Clear();
            _counted.Clear();
        }

        public void Dispose()
        {
            foreach (var s in _subscriptions)
            {
                s.Dispose();
            }

            _subscriptions.Clear();
        }

        private void OnArrived(CustomerArrived e)
        {
            if (!string.Equals(e.TypeId, TypeId, StringComparison.Ordinal))
            {
                return;
            }

            var visit = _pending.Count > 0 ? _pending.Dequeue() : new CopVisitSpec(string.Empty, null, false);
            _active[e.CustomerId] = visit;
            Assigned?.Invoke(e.CustomerId, visit);
        }

        private void OnRouted(CustomerRouted e)
        {
            if (!_active.ContainsKey(e.CustomerId))
            {
                return;
            }

            switch (e.Destination)
            {
                case CustomerDestination.Casino:
                    Count(e.CustomerId, SuspicionIncidentKind.CopLedIntoCasino);
                    break;
                case CustomerDestination.Outside:
                    Count(e.CustomerId, SuspicionIncidentKind.CopThrownOut);
                    break;
            }
        }

        private void OnLeft(CustomerLeft e)
        {
            if (!_active.ContainsKey(e.CustomerId))
            {
                return;
            }

            switch (e.Reason)
            {
                case CustomerLeaveReason.Served:
                    Count(e.CustomerId, SuspicionIncidentKind.CopServedAsCustomer);
                    break;
                case CustomerLeaveReason.ThrownOut:
                case CustomerLeaveReason.Assaulted:
                    Count(e.CustomerId, SuspicionIncidentKind.CopThrownOut);
                    break;
            }

            _active.Remove(e.CustomerId);
            _counted.Remove(e.CustomerId);
        }

        /// <summary>Bir polisin ziyareti şüpheye bir kez yazılır (ör. reddedilip sonra dışarı atılan iki kez sayılmaz).</summary>
        private void Count(int customerId, SuspicionIncidentKind kind)
        {
            if (_counted.Add(customerId))
            {
                _bus.Publish(new SuspicionIncident(kind));
            }
        }
    }
}
