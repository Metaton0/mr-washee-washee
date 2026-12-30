using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;
using Newtonsoft.Json.Linq;

namespace MrWashee.Orders
{
    /// <summary>Bir siparişin yeri (docs/26 §4).</summary>
    public enum OrderState : byte
    {
        /// <summary>Yolda; teslimat süresi dolunca kurye çıkar.</summary>
        InTransit,

        /// <summary>Kurye paketi getiriyor.</summary>
        Courier,

        /// <summary>Paket depoda, kimse almadı; bekleme dolunca hırsız gelebilir.</summary>
        Waiting,

        /// <summary>Hırsız pakete yürüyor.</summary>
        ThiefComing,

        /// <summary>Oyuncu paketi aldı (ya da hırsızdan geri aldı); hırsız artık gelmez.</summary>
        Secured,

        /// <summary>Hırsız paketi kaptı, kaçıyor.</summary>
        Stolen,

        /// <summary>Açıldı, içerik stoğa geçti (son).</summary>
        Opened,

        /// <summary>Hırsız kaçtı (son).</summary>
        Lost
    }

    /// <summary>Sipariş vermenin sonucu.</summary>
    public enum OrderPlaceResult
    {
        Ok,
        UnknownItem,
        TooManyActive,
        NotEnoughMoney
    }

    /// <summary>Bir sipariş (host'un kaydı).</summary>
    public sealed class Order
    {
        public int Id { get; }
        public OrderCatalogItem Item { get; }
        public bool Insured { get; }
        public float DeliverAt { get; }
        public OrderState State { get; internal set; }
        public float DeliveredAt { get; internal set; } = -1f;
        internal bool ThiefRolled { get; set; }

        public bool IsFinished => State == OrderState.Opened || State == OrderState.Lost;

        internal Order(int id, OrderCatalogItem item, bool insured, float deliverAt)
        {
            Id = id;
            Item = item;
            Insured = insured;
            DeliverAt = deliverAt;
            State = OrderState.InTransit;
        }
    }

    /// <summary>
    /// Gün içi online sipariş (docs/26 §4, düz C#, <b>yalnızca host</b>): katalogdan temiz parayla sipariş, teslimat zamanlayıcı,
    /// kuryenin bıraktığı paket, alınmayan pakete hırsız, sigorta. NPC'leri ve paketi Runtime yürütür; bu sınıf yalnızca karar verir.
    /// </summary>
    /// <remarks>
    /// Akış: <see cref="TryPlace"/> → süre dolunca <see cref="CourierDue"/> → <see cref="Deliver"/> → (kimse almazsa bekleme sonunda bir kez zar)
    /// <see cref="ThiefDue"/> → <see cref="Steal"/> → <see cref="Recover"/> (yere serildi) ya da <see cref="Escape"/> (kayıp, sigortalıysa bedel geri).
    /// Paket her an <see cref="PickUp"/> (hırsız gelmez) ve <see cref="Open"/> (içerik stoğa).
    /// </remarks>
    public sealed class OrderBook : ISaveable, ISupplies
    {
        public const string CategoryOrder = "order";
        public const string CategoryInsurance = "order_insurance";
        public const string CategoryRefund = "order_refund";

        private readonly List<OrderCatalogItem> _catalog;
        private readonly OrderRules _rules;
        private readonly EventBus _bus;
        private readonly Treasury _treasury;
        private readonly Random _random;
        private readonly List<Order> _orders = new List<Order>();
        private readonly Dictionary<string, int> _stock = new Dictionary<string, int>();
        private readonly Dictionary<string, int> _open = new Dictionary<string, int>();
        private readonly List<string> _pendingPlacements = new List<string>();
        private int _nextId = 1;

        /// <summary>Teslimat süresi doldu: Runtime kuryeyi çıkarır.</summary>
        public event Action<Order> CourierDue;

        /// <summary>Bekleyen pakete hırsız gelecek: Runtime hırsızı çıkarır.</summary>
        public event Action<Order> ThiefDue;

        /// <summary>Herhangi bir sipariş değişti (ekranı yenilemek için).</summary>
        public event Action Changed;

        public OrderBook(IEnumerable<OrderCatalogItem> catalog, OrderRules rules, EventBus bus, Treasury treasury, Random random)
        {
            _catalog = new List<OrderCatalogItem>(catalog ?? throw new ArgumentNullException(nameof(catalog)));
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            _random = random ?? new Random(0);
        }

        public IReadOnlyList<OrderCatalogItem> Catalog => _catalog;

        public IReadOnlyList<Order> Orders => _orders;

        /// <summary>Depodaki el değmemiş sarf malzemesi (içki kasası, deterjan, çip takımı): id → adet.</summary>
        public IReadOnlyDictionary<string, int> Stock => _stock;

        /// <summary>Açılmış, build modunda yerleştirilmeyi bekleyen eşyalar (docs/26 §3).</summary>
        public IReadOnlyList<string> PendingPlacements => _pendingPlacements;

        /// <summary>Sarf stoku sabit katalog kimliğiyle saklanır.</summary>
        public string SaveKey => "orders";

        /// <inheritdoc/>
        public object Capture() => new { stock = new Dictionary<string, int>(_stock), open = new Dictionary<string, int>(_open) };

        /// <inheritdoc/>
        public void Restore(JToken state)
        {
            _stock.Clear();
            _open.Clear();
            foreach (var item in _catalog)
            {
                if (item.Placeable)
                {
                    continue;
                }

                var stock = SavedCount(state, "stock", item.Id);
                if (stock > 0)
                {
                    _stock[item.Id] = stock;
                }

                // Denge değişip paket küçüldüyse yarım paket yeni boyu aşmaz.
                var open = Math.Min(SavedCount(state, "open", item.Id), item.Uses);
                if (open > 0)
                {
                    _open[item.Id] = open;
                }
            }

            Changed?.Invoke();
        }

        private static int SavedCount(JToken state, string field, string id)
        {
            var count = ((state as JObject)?[field] as JObject)?[id];
            return count?.Type == JTokenType.Integer && int.TryParse(count.ToString(), out var amount) ? amount : 0;
        }

        /// <summary>Malzemenin kalan kullanımı: açık paket + el değmemişler.</summary>
        public int UsesLeft(string itemId)
        {
            _stock.TryGetValue(itemId, out var packs);
            _open.TryGetValue(itemId, out var open);
            return open + packs * UsesPerPack(itemId);
        }

        private int UsesPerPack(string itemId)
        {
            var index = _catalog.FindIndex(i => i.Id == itemId);
            return index < 0 ? 1 : _catalog[index].Uses;
        }

        public int ActiveCount
        {
            get
            {
                var count = 0;
                foreach (var order in _orders)
                {
                    if (!order.IsFinished)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>Sigorta dahil toplam bedel.</summary>
        public int CostOf(OrderCatalogItem item, bool insured) => item.Price + (insured ? _rules.InsuranceFor(item.Price) : 0);

        public Order Find(int id)
        {
            foreach (var order in _orders)
            {
                if (order.Id == id)
                {
                    return order;
                }
            }

            return null;
        }

        /// <summary>Sipariş verir: temiz paradan fiyat (+ sigorta primi) düşer, teslimat süresi aralıktan seçilir.</summary>
        public OrderPlaceResult TryPlace(string itemId, bool insured, float now, out Order order)
        {
            order = null;
            var index = _catalog.FindIndex(i => i.Id == itemId);
            if (index < 0)
            {
                return OrderPlaceResult.UnknownItem;
            }

            if (ActiveCount >= _rules.MaxActiveOrders)
            {
                return OrderPlaceResult.TooManyActive;
            }

            var item = _catalog[index];
            var premium = insured ? _rules.InsuranceFor(item.Price) : 0;
            if (_treasury.CleanBalance < item.Price + premium)
            {
                return OrderPlaceResult.NotEnoughMoney;
            }

            if (item.Price > 0 && !_treasury.TrySpendClean(item.Price, CategoryOrder))
            {
                return OrderPlaceResult.NotEnoughMoney;
            }

            if (premium > 0)
            {
                _treasury.TrySpendClean(premium, CategoryInsurance);
            }

            var span = _rules.DeliveryMaxSeconds - _rules.DeliveryMinSeconds;
            var deliverAt = now + _rules.DeliveryMinSeconds + (float)_random.NextDouble() * span;
            order = new Order(_nextId++, item, insured, deliverAt);
            _orders.Add(order);
            _bus.Publish(new OrderPlaced(order.Id, item.Id, insured, item.Price + premium));
            Changed?.Invoke();
            return OrderPlaceResult.Ok;
        }

        /// <summary>Zamanı ilerletir: süresi dolan siparişe kurye, bekleme süresi dolan pakete bir kez hırsız zarı.</summary>
        public void Tick(float now)
        {
            for (var i = 0; i < _orders.Count; i++)
            {
                var order = _orders[i];
                if (order.State == OrderState.InTransit && now >= order.DeliverAt)
                {
                    order.State = OrderState.Courier;
                    Changed?.Invoke();
                    CourierDue?.Invoke(order);
                }
                else if (order.State == OrderState.Waiting && !order.ThiefRolled && now - order.DeliveredAt >= _rules.UnattendedSeconds)
                {
                    order.ThiefRolled = true;
                    if (_random.NextDouble() < _rules.ThiefChance)
                    {
                        order.State = OrderState.ThiefComing;
                        Changed?.Invoke();
                        ThiefDue?.Invoke(order);
                    }
                }
            }
        }

        /// <summary>Kurye paketi bıraktı.</summary>
        public bool Deliver(int id, float now)
        {
            var order = Find(id);
            if (order == null || (order.State != OrderState.Courier && order.State != OrderState.InTransit))
            {
                return false;
            }

            order.State = OrderState.Waiting;
            order.DeliveredAt = now;
            _bus.Publish(new OrderDelivered(id));
            Changed?.Invoke();
            return true;
        }

        /// <summary>Bir oyuncu paketi eline aldı: artık hırsız gelmez (gelmekte olan vazgeçer).</summary>
        public bool PickUp(int id)
        {
            var order = Find(id);
            if (order == null || (order.State != OrderState.Waiting && order.State != OrderState.ThiefComing))
            {
                return false;
            }

            order.State = OrderState.Secured;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Hırsız paketi kaptı (oyuncu almadıysa).</summary>
        public bool Steal(int id)
        {
            var order = Find(id);
            if (order == null || (order.State != OrderState.ThiefComing && order.State != OrderState.Waiting))
            {
                return false;
            }

            order.State = OrderState.Stolen;
            _bus.Publish(new OrderStolen(id));
            Changed?.Invoke();
            return true;
        }

        /// <summary>Hırsız yere serildi, paket düştü: oyuncular geri alır.</summary>
        public bool Recover(int id)
        {
            var order = Find(id);
            if (order == null || order.State != OrderState.Stolen)
            {
                return false;
            }

            order.State = OrderState.Secured;
            _bus.Publish(new OrderRecovered(id));
            Changed?.Invoke();
            return true;
        }

        /// <summary>Hırsız sokağın ucuna ulaştı: paket kayıp; sigortalıysa fiyatı temiz para olarak geri gelir (defter satırı).</summary>
        public bool Escape(int id)
        {
            var order = Find(id);
            if (order == null || order.State != OrderState.Stolen)
            {
                return false;
            }

            Lose(order);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Paket açıldı (E): içerik stoğa ya da yerleştirilmeyi bekleyenlere geçer.</summary>
        public bool Open(int id)
        {
            var order = Find(id);
            if (order == null || (order.State != OrderState.Waiting && order.State != OrderState.ThiefComing && order.State != OrderState.Secured))
            {
                return false;
            }

            Unpack(order);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Gün bitti: yoldaki ve depodaki paketler kapanışta içeri alınmış sayılır (açılır), kaçmakta olan hırsızın paketi kayıp.
        /// </summary>
        public void EndDay()
        {
            var changed = false;
            foreach (var order in _orders)
            {
                if (order.IsFinished)
                {
                    continue;
                }

                if (order.State == OrderState.Stolen)
                {
                    Lose(order);
                }
                else
                {
                    Unpack(order);
                }

                changed = true;
            }

            if (changed)
            {
                Changed?.Invoke();
            }
        }

        /// <summary>Yerleştirilmeyi bekleyen bir eşyayı listeden alır (build modu, docs/26 §3).</summary>
        public bool TakePendingPlacement(string itemId)
        {
            if (!_pendingPlacements.Remove(itemId))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Yalnızca başarılı yerleştirme bekleyen adedi azaltır.</summary>
        public void OnBuildItemChanged(BuildItemChanged change)
        {
            if (change.Kind == BuildItemChanged.ChangeKind.Placed)
            {
                TakePendingPlacement(change.ItemId);
            }
        }

        /// <summary>Yüklemeden sonra bekleyen eşyaları mekan envanterinden alır.</summary>
        public void RestorePlacements(IEnumerable<string> inventory)
        {
            _pendingPlacements.Clear();
            _pendingPlacements.AddRange(inventory);
            Changed?.Invoke();
        }

        /// <summary>Kullanım harcar; açık paket bitince sıradaki açılır. Stok yetmezse kalan kadarını verir.</summary>
        public int Use(string supplyId, int amount)
        {
            var used = Math.Min(amount, UsesLeft(supplyId));
            if (used <= 0)
            {
                return 0;
            }

            var left = UsesLeft(supplyId) - used;
            var perPack = UsesPerPack(supplyId);
            _stock[supplyId] = left / perPack;
            _open[supplyId] = left % perPack;
            Changed?.Invoke();
            return used;
        }

        private void Unpack(Order order)
        {
            order.State = OrderState.Opened;
            var item = order.Item;
            if (item.Placeable)
            {
                for (var i = 0; i < item.Quantity; i++)
                {
                    _pendingPlacements.Add(item.Id);
                }
            }
            else
            {
                _stock.TryGetValue(item.Id, out var have);
                _stock[item.Id] = have + item.Quantity;
            }

            _bus.Publish(new OrderOpened(order.Id, item.Id, item.Quantity, item.Placeable));
        }

        private void Lose(Order order)
        {
            order.State = OrderState.Lost;
            var refund = order.Insured ? order.Item.Price : 0;
            if (refund > 0)
            {
                _treasury.Earn(MoneyKind.Clean, refund, CategoryRefund);
            }

            _bus.Publish(new OrderLost(order.Id, order.Item.Id, refund));
        }
    }
}
