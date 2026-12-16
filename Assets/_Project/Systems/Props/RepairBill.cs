using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Props
{
    /// <summary>
    /// Günün tamir hesabı, düz C# (host). Kırılan her eşyanın bedeli toplanır; gün sonunda
    /// <see cref="RepairBillReady"/> yayınlanır, yeni gün başında sıfırlanır.
    /// </summary>
    public sealed class RepairBill : IDisposable
    {
        /// <summary>Hesaptaki bir satır: tür, adet, toplam.</summary>
        public readonly struct Line
        {
            public Line(string typeId, int count, int total)
            {
                TypeId = typeId;
                Count = count;
                Total = total;
            }

            public string TypeId { get; }

            public int Count { get; }

            public int Total { get; }
        }

        private readonly EventBus _bus;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly List<string> _order = new List<string>();
        private readonly Dictionary<string, (int count, int total)> _lines = new Dictionary<string, (int, int)>(StringComparer.Ordinal);

        public RepairBill(EventBus bus)
        {
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _subscriptions.Add(_bus.Subscribe<PropBroken>(OnBroken));
            _subscriptions.Add(_bus.Subscribe<DayStarted>(_ => Clear()));
            _subscriptions.Add(_bus.Subscribe<DayEnded>(OnDayEnded));
        }

        /// <summary>Bugünün toplam tamir bedeli (₺).</summary>
        public int Total { get; private set; }

        /// <summary>Bugün kırılan eşya sayısı.</summary>
        public int BrokenCount { get; private set; }

        /// <summary>Türe göre satırlar, ilk kırılma sırasıyla.</summary>
        public IReadOnlyList<Line> Lines
        {
            get
            {
                var lines = new List<Line>(_order.Count);
                foreach (var typeId in _order)
                {
                    var line = _lines[typeId];
                    lines.Add(new Line(typeId, line.count, line.total));
                }

                return lines;
            }
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void OnBroken(PropBroken e)
        {
            if (!_lines.TryGetValue(e.TypeId, out var line))
            {
                _order.Add(e.TypeId);
                line = (0, 0);
            }

            _lines[e.TypeId] = (line.count + 1, line.total + e.RepairCost);
            Total += e.RepairCost;
            BrokenCount++;
        }

        private void OnDayEnded(DayEnded e) => _bus.Publish(new RepairBillReady(e.DayNumber, Total, BrokenCount));

        private void Clear()
        {
            _order.Clear();
            _lines.Clear();
            Total = 0;
            BrokenCount = 0;
        }
    }
}
