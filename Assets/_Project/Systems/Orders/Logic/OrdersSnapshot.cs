using System.Collections.Generic;

namespace MrWashee.Orders
{
    /// <summary>Host'tan istemcilere giden sipariş özeti (tezgah bilgisayarının ekranı için). Hesap yapmaz.</summary>
    public sealed class OrdersSnapshot
    {
        public readonly struct Line
        {
            public int Id { get; }
            public string ItemId { get; }
            public OrderState State { get; }
            public bool Insured { get; }

            /// <summary>Yoldaysa kalan sn (gönderildiği andaki), değilse 0.</summary>
            public float SecondsLeft { get; }

            public Line(int id, string itemId, OrderState state, bool insured, float secondsLeft)
            {
                Id = id;
                ItemId = itemId ?? string.Empty;
                State = state;
                Insured = insured;
                SecondsLeft = secondsLeft < 0f ? 0f : secondsLeft;
            }
        }

        public static readonly OrdersSnapshot Empty = new OrdersSnapshot(new List<Line>(), new Dictionary<string, int>(), 0);

        public IReadOnlyList<Line> Lines { get; }
        /// <summary>Sarf malzemesi: id → kalan kullanım (içki, yıkama, el).</summary>
        public IReadOnlyDictionary<string, int> Stock { get; }
        public int PendingPlacements { get; }

        public OrdersSnapshot(IReadOnlyList<Line> lines, IReadOnlyDictionary<string, int> stock, int pendingPlacements)
        {
            Lines = lines;
            Stock = stock;
            PendingPlacements = pendingPlacements < 0 ? 0 : pendingPlacements;
        }

        /// <summary>Host: defterden özet (bitmiş siparişler, kayıplar hariç son birkaç tanesi kalır).</summary>
        public static OrdersSnapshot From(OrderBook book, float now, int maxFinished)
        {
            var lines = new List<Line>();
            var finished = 0;
            for (var i = book.Orders.Count - 1; i >= 0; i--)
            {
                var order = book.Orders[i];
                if (order.IsFinished && finished++ >= maxFinished)
                {
                    continue;
                }

                var left = order.State == OrderState.InTransit ? order.DeliverAt - now : 0f;
                lines.Insert(0, new Line(order.Id, order.Item.Id, order.State, order.Insured, left));
            }

            var stock = new Dictionary<string, int>();
            foreach (var item in book.Catalog)
            {
                var left = book.UsesLeft(item.Id);
                if (left > 0)
                {
                    stock[item.Id] = left;
                }
            }

            return new OrdersSnapshot(lines, stock, book.PendingPlacements.Count);
        }
    }
}
