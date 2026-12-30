using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Orders.Tests
{
    public sealed class OrderBookTests
    {
        private const string Crate = "drinks_crate";
        private const string Stool = "stool";
        private const int CratePrice = 100;
        private const int StoolPrice = 80;

        /// <summary>Her NextDouble aynı değeri verir: zar ve teslimat süresi testte belli.</summary>
        private sealed class FixedRandom : Random
        {
            private readonly double _value;

            public FixedRandom(double value)
            {
                _value = value;
            }

            protected override double Sample() => _value;

            public override double NextDouble() => _value;
        }

        private EventBus _bus;
        private Treasury _treasury;
        private List<IGameEvent> _events;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(1000, _bus, isAuthority: true);
            _events = new List<IGameEvent>();
            _bus.Subscribe<OrderPlaced>(e => _events.Add(e));
            _bus.Subscribe<OrderStolen>(e => _events.Add(e));
            _bus.Subscribe<OrderRecovered>(e => _events.Add(e));
            _bus.Subscribe<OrderLost>(e => _events.Add(e));
            _bus.Subscribe<OrderOpened>(e => _events.Add(e));
        }

        private OrderBook Book(double random = 0.0, float thiefChance = 0.4f, int maxActive = 3) =>
            new OrderBook(
                new[] { new OrderCatalogItem(Crate, CratePrice, 1, false), new OrderCatalogItem(Stool, StoolPrice, 1, true) },
                new OrderRules(120f, 240f, 45f, thiefChance, 0.15f, maxActive),
                _bus, _treasury, new FixedRandom(random));

        /// <summary>Siparişi verir, kuryeyi getirir ve paketi depoya bırakır (t = teslim anı).</summary>
        private Order Delivered(OrderBook book, bool insured, out float deliveredAt)
        {
            Assert.AreEqual(OrderPlaceResult.Ok, book.TryPlace(Crate, insured, 0f, out var order));
            book.Tick(order.DeliverAt);
            deliveredAt = order.DeliverAt + 10f;
            Assert.IsTrue(book.Deliver(order.Id, deliveredAt));
            return order;
        }

        [Test]
        public void TryPlace_Insured_SpendsPriceAndPremiumFromClean()
        {
            var book = Book();

            var result = book.TryPlace(Crate, true, 0f, out var order);

            Assert.AreEqual(OrderPlaceResult.Ok, result);
            Assert.AreEqual(1000 - CratePrice - 15, _treasury.CleanBalance);
            Assert.IsTrue(order.Insured);
            Assert.AreEqual(CratePrice + 15, ((OrderPlaced)_events[0]).Cost);
        }

        [Test]
        public void TryPlace_NotEnoughClean_ChangesNothing()
        {
            _treasury = new Treasury(CratePrice + 14, _bus, isAuthority: true);
            var book = Book();

            var result = book.TryPlace(Crate, true, 0f, out var order);

            Assert.AreEqual(OrderPlaceResult.NotEnoughMoney, result);
            Assert.IsNull(order);
            Assert.AreEqual(CratePrice + 14, _treasury.CleanBalance);
            Assert.AreEqual(0, book.Orders.Count);
        }

        [Test]
        public void TryPlace_DirtyMoneyOnly_IsNotEnough()
        {
            _treasury = new Treasury(0, _bus, isAuthority: true);
            _treasury.Earn(MoneyKind.Dirty, 5000, "test");
            var book = Book();

            Assert.AreEqual(OrderPlaceResult.NotEnoughMoney, book.TryPlace(Crate, false, 0f, out _));
            Assert.AreEqual(5000, _treasury.DirtyBalance);
        }

        [Test]
        public void TryPlace_OverActiveLimit_Refused()
        {
            var book = Book(maxActive: 1);
            book.TryPlace(Crate, false, 0f, out _);

            Assert.AreEqual(OrderPlaceResult.TooManyActive, book.TryPlace(Crate, false, 0f, out _));
        }

        [Test]
        public void TryPlace_UnknownItem_Refused()
        {
            Assert.AreEqual(OrderPlaceResult.UnknownItem, Book().TryPlace("rocket", false, 0f, out _));
        }

        [Test]
        public void TryPlace_DeliveryTime_WithinRange()
        {
            Book(random: 0.5).TryPlace(Crate, false, 10f, out var order);

            Assert.AreEqual(10f + 180f, order.DeliverAt, 1e-3f);
        }

        [Test]
        public void Tick_DeliveryTimeReached_CallsCourierOnce()
        {
            var book = Book();
            var calls = 0;
            book.CourierDue += _ => calls++;
            book.TryPlace(Crate, false, 0f, out var order);

            book.Tick(order.DeliverAt - 1f);
            Assert.AreEqual(0, calls);
            book.Tick(order.DeliverAt);
            book.Tick(order.DeliverAt + 5f);

            Assert.AreEqual(1, calls);
            Assert.AreEqual(OrderState.Courier, order.State);
        }

        [Test]
        public void Open_DeliveredConsumable_GoesToStock()
        {
            var book = Book();
            var order = Delivered(book, false, out _);

            Assert.IsTrue(book.Open(order.Id));

            Assert.AreEqual(OrderState.Opened, order.State);
            Assert.AreEqual(1, book.Stock[Crate]);
            Assert.IsFalse(((OrderOpened)_events[_events.Count - 1]).Placeable);
        }

        [Test]
        public void Open_Placeable_WaitsForBuildMode()
        {
            var book = Book();
            book.TryPlace(Stool, false, 0f, out var order);
            book.Tick(order.DeliverAt);
            book.Deliver(order.Id, order.DeliverAt);

            book.Open(order.Id);

            CollectionAssert.AreEqual(new[] { Stool }, book.PendingPlacements);
            Assert.IsFalse(book.Stock.ContainsKey(Stool));
            Assert.IsTrue(book.TakePendingPlacement(Stool));
        }

        [Test]
        public void Tick_UnattendedAndLuckyRoll_SendsThief()
        {
            var book = Book(random: 0.0);
            var thieves = 0;
            book.ThiefDue += _ => thieves++;
            var order = Delivered(book, false, out var at);

            book.Tick(at + 44f);
            Assert.AreEqual(0, thieves);
            book.Tick(at + 45f);

            Assert.AreEqual(1, thieves);
            Assert.AreEqual(OrderState.ThiefComing, order.State);
        }

        [Test]
        public void Tick_UnluckyRoll_NoThiefAndNoSecondRoll()
        {
            var book = Book(random: 0.99);
            var thieves = 0;
            book.ThiefDue += _ => thieves++;
            var order = Delivered(book, false, out var at);

            book.Tick(at + 45f);
            book.Tick(at + 500f);

            Assert.AreEqual(0, thieves);
            Assert.AreEqual(OrderState.Waiting, order.State);
        }

        [Test]
        public void PickUp_BeforeWaitEnds_NoThief()
        {
            var book = Book(random: 0.0);
            var thieves = 0;
            book.ThiefDue += _ => thieves++;
            var order = Delivered(book, false, out var at);

            book.PickUp(order.Id);
            book.Tick(at + 100f);

            Assert.AreEqual(0, thieves);
            Assert.IsFalse(book.Steal(order.Id));
        }

        [Test]
        public void ThiefCaught_PackageRecovered_ThenOpened()
        {
            var book = Book(random: 0.0);
            var order = Delivered(book, true, out var at);
            book.Tick(at + 45f);

            Assert.IsTrue(book.Steal(order.Id));
            Assert.IsTrue(book.Recover(order.Id));

            Assert.AreEqual(OrderState.Secured, order.State);
            Assert.IsFalse(book.Escape(order.Id));
            Assert.IsTrue(book.Open(order.Id));
            Assert.AreEqual(1, book.Stock[Crate]);
            Assert.IsInstanceOf<OrderRecovered>(_events.Find(e => e is OrderRecovered));
        }

        [Test]
        public void ThiefEscaped_Uninsured_LostWithoutRefund()
        {
            var book = Book(random: 0.0);
            var order = Delivered(book, false, out var at);
            book.Tick(at + 45f);
            book.Steal(order.Id);
            var before = _treasury.CleanBalance;

            Assert.IsTrue(book.Escape(order.Id));

            Assert.AreEqual(OrderState.Lost, order.State);
            Assert.AreEqual(before, _treasury.CleanBalance);
            Assert.AreEqual(0, ((OrderLost)_events[_events.Count - 1]).Refund);
            Assert.IsFalse(book.Open(order.Id));
        }

        [Test]
        public void ThiefEscaped_Insured_RefundsPriceAsClean()
        {
            var book = Book(random: 0.0);
            var order = Delivered(book, true, out var at);
            book.Tick(at + 45f);
            book.Steal(order.Id);
            var before = _treasury.CleanBalance;
            MoneyChanged? refund = null;
            _bus.Subscribe<MoneyChanged>(e => refund = e);

            book.Escape(order.Id);

            Assert.AreEqual(before + CratePrice, _treasury.CleanBalance);
            Assert.AreEqual(OrderBook.CategoryRefund, refund.Value.Category);
            Assert.AreEqual(CratePrice, ((OrderLost)_events[_events.Count - 1]).Refund);
        }

        [Test]
        public void EndDay_WaitingPackageOpened_StolenPackageLost()
        {
            var book = Book(random: 0.0, maxActive: 5);
            var waiting = Delivered(book, false, out _);
            var stolen = Delivered(book, true, out var at);
            book.Tick(at + 45f);
            book.Steal(stolen.Id);
            book.TryPlace(Crate, false, at, out var travelling);

            book.EndDay();

            Assert.AreEqual(OrderState.Opened, waiting.State);
            Assert.AreEqual(OrderState.Opened, travelling.State);
            Assert.AreEqual(OrderState.Lost, stolen.State);
            Assert.AreEqual(2, book.Stock[Crate]);
            Assert.AreEqual(0, book.ActiveCount);
        }

        [Test]
        public void InsuranceFor_RoundsUp()
        {
            var rules = new OrderRules(0f, 0f, 0f, 0f, 0.15f, 1);

            Assert.AreEqual(15, rules.InsuranceFor(100));
            Assert.AreEqual(9, rules.InsuranceFor(60));
            Assert.AreEqual(0, rules.InsuranceFor(0));
        }

        [Test]
        public void Snapshot_ShowsActiveAndRecentFinished()
        {
            var book = Book(maxActive: 10);
            for (var i = 0; i < 5; i++)
            {
                book.TryPlace(Crate, false, 0f, out var order);
                book.Tick(order.DeliverAt);
                book.Deliver(order.Id, order.DeliverAt);
                book.Open(order.Id);
            }

            book.TryPlace(Crate, false, 0f, out var active);

            var snapshot = OrdersSnapshot.From(book, 0f, 2);

            Assert.AreEqual(3, snapshot.Lines.Count);
            Assert.AreEqual(active.Id, snapshot.Lines[2].Id);
            Assert.AreEqual(5, snapshot.Stock[Crate]);
        }

        [Test]
        public void Save_RestoresOnlyKnownConsumablesById()
        {
            var book = Book();
            var order = Delivered(book, false, out _);
            book.Open(order.Id);
            var state = Newtonsoft.Json.Linq.JToken.FromObject(book.Capture());
            Assert.AreEqual(1, (int)state["stock"][Crate]);
            state["stock"][Stool] = 2;
            state["stock"]["unknown"] = 3;
            var loaded = Book();
            loaded.Restore(state);
            Assert.AreEqual(1, loaded.Stock.Count);
            Assert.IsTrue(loaded.Use(Crate, 1) == 1);
            loaded.Restore(null);
            Assert.IsEmpty(loaded.Stock);
        }

        [Test]
        public void Placement_ConsumesOneMatchingItemAndRefreshesSnapshot()
        {
            var book = Book();
            book.RestorePlacements(new[] { Stool, Stool });
            var changes = 0;
            book.Changed += () => changes++;
            book.OnBuildItemChanged(new BuildItemChanged(BuildItemChanged.ChangeKind.Moved, Stool, 1, 0));
            book.OnBuildItemChanged(new BuildItemChanged(BuildItemChanged.ChangeKind.Placed, Crate, 2, 0));
            book.OnBuildItemChanged(new BuildItemChanged(BuildItemChanged.ChangeKind.Placed, Stool, 3, 0));
            Assert.AreEqual(1, changes);
            Assert.AreEqual(1, OrdersSnapshot.From(book, 0f, 0).PendingPlacements);
        }

        [Test]
        public void BlockedEscape_TriesOtherEndThenStreetSpawnAndRetries()
        {
            Assert.AreEqual(1, OrderRules.EscapeIndex(1, 0, 2));
            Assert.AreEqual(0, OrderRules.EscapeIndex(1, 1, 2));
            Assert.AreEqual(-1, OrderRules.EscapeIndex(1, 2, 2));
            Assert.AreEqual(1, OrderRules.EscapeIndex(1, 3, 2));
            Assert.AreEqual(-1, OrderRules.EscapeIndex(1, 0, 0));
        }

        private OrderBook SupplyBook()
        {
            var catalog = new[] { new OrderCatalogItem(Crate, 120, 1, false, uses: 12), new OrderCatalogItem(Stool, 80, 1, true) };
            return new OrderBook(catalog, new OrderRules(0f, 0f, 45f, 0f, 0.15f, 5), new EventBus(), new Treasury(1000, new EventBus(), isAuthority: true),
                new System.Random(1));
        }

        [Test]
        public void Supplies_AreUsedOnePackAtATime_AndRunOut()
        {
            var book = SupplyBook();
            book.Restore(Newtonsoft.Json.Linq.JObject.Parse("{ \"stock\": { \"" + Crate + "\": 2 } }"));

            Assert.AreEqual(24, book.UsesLeft(Crate), "Eski kayıttaki kasa dolu sayılır.");
            Assert.AreEqual(1, book.Use(Crate, 1));
            Assert.AreEqual(1, book.Stock[Crate], "Bir kasa açıldı, biri duruyor.");
            Assert.AreEqual(23, OrdersSnapshot.From(book, 0f, 0).Stock[Crate]);
            Assert.AreEqual(23, book.Use(Crate, 30), "Kalan kadarı verilir.");
            Assert.AreEqual(0, book.Use(Crate, 1));
            Assert.IsFalse(OrdersSnapshot.From(book, 0f, 0).Stock.ContainsKey(Crate));
            Assert.AreEqual(0, book.Use("unknown", 1));
        }

        [Test]
        public void Save_KeepsTheOpenPack()
        {
            var book = SupplyBook();
            book.Restore(Newtonsoft.Json.Linq.JObject.Parse("{ \"stock\": { \"" + Crate + "\": 2 } }"));
            book.Use(Crate, 5);

            var loaded = SupplyBook();
            loaded.Restore(Newtonsoft.Json.Linq.JToken.FromObject(book.Capture()));

            Assert.AreEqual(19, loaded.UsesLeft(Crate));
        }
    }
}
