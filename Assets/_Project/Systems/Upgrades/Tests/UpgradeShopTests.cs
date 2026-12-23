using System.Collections.Generic;
using System.Linq;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;
using Newtonsoft.Json.Linq;

namespace MrWashee.Upgrades.Tests
{
    public class UpgradeShopTests
    {
        private EventBus _bus;
        private Treasury _treasury;
        private UpgradeShop _shop;
        private List<UpgradePurchased> _purchased;
        private List<UpgradeShopChanged> _shopChanges;
        private List<UpgradeOffer> _applied;
        private bool _applyResult;

        private static readonly UpgradeOffer Table = new UpgradeOffer("table_3", "upgrades.item.table_3", 400, 1, UpgradeEffect.CasinoTable);
        private static readonly UpgradeOffer Cctv = new UpgradeOffer("cctv", "upgrades.item.cctv", 900, 4, UpgradeEffect.Cctv);

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(1000, _bus, isAuthority: true);
            _purchased = new List<UpgradePurchased>();
            _shopChanges = new List<UpgradeShopChanged>();
            _applied = new List<UpgradeOffer>();
            _applyResult = true;
            _bus.Subscribe<UpgradePurchased>(_purchased.Add);
            _bus.Subscribe<UpgradeShopChanged>(_shopChanges.Add);
            _shop = new UpgradeShop(new[] { Table, Cctv }, _bus, _treasury, true, o =>
            {
                _applied.Add(o);
                return _applyResult;
            });
        }

        [TearDown]
        public void TearDown() => _shop.Dispose();

        [Test]
        public void RoomBoundOffer_NeedsRoomOpen_NoMoneyTaken()
        {
            var table = new UpgradeOffer("table_3", "upgrades.item.table_3", 400, 1, UpgradeEffect.CasinoTable, "room.casino_back");
            var open = false;
            using (var shop = new UpgradeShop(new[] { table }, _bus, _treasury, true, _ => true, room => open && room == "room.casino_back"))
            {
                _bus.Publish(new DayReportConfirmed(1));

                Assert.AreEqual(UpgradeBuyResult.RoomRequired, shop.TryBuy("table_3"));
                Assert.AreEqual(1000, _treasury.CleanBalance);

                open = true;
                Assert.AreEqual(UpgradeBuyResult.Bought, shop.TryBuy("table_3"));
                Assert.AreEqual(600, _treasury.CleanBalance);
            }
        }

        [Test]
        public void RoomBoundOffer_RestoresWithoutRoomCheck()
        {
            var table = new UpgradeOffer("table_3", "upgrades.item.table_3", 400, 1, UpgradeEffect.CasinoTable, "room.casino_back");
            using (var shop = new UpgradeShop(new[] { table }, _bus, _treasury, true, _ => true, _ => false))
            {
                shop.Restore(new[] { "table_3" });

                Assert.IsTrue(shop.Owns("table_3"), "kayıttan devam oda şartına takılmaz");
            }
        }

        [Test]
        public void ClosedUntilReportConfirmed_ThenClosesOnNextDay()
        {
            Assert.IsFalse(_shop.IsOpen);
            Assert.AreEqual(UpgradeBuyResult.ShopClosed, _shop.TryBuy("table_3"));

            _bus.Publish(new DayReportConfirmed(1));
            Assert.IsTrue(_shop.IsOpen);
            Assert.AreEqual(1, _shop.OpenDay);

            _bus.Publish(new DayStarted(2));
            Assert.IsFalse(_shop.IsOpen);
            CollectionAssert.AreEqual(new[] { 1, 0 }, _shopChanges.Select(e => e.DayNumber));
        }

        [Test]
        public void Offers_RespectUnlockDay()
        {
            _bus.Publish(new DayReportConfirmed(1));
            CollectionAssert.AreEqual(new[] { "table_3" }, _shop.GetOffers().Select(o => o.Id));

            _bus.Publish(new DayStarted(2));
            _bus.Publish(new DayReportConfirmed(4));
            CollectionAssert.AreEqual(new[] { "table_3", "cctv" }, _shop.GetOffers().Select(o => o.Id));
        }

        [Test]
        public void Buy_SpendsCleanMoney_AppliesAndPublishes()
        {
            _bus.Publish(new DayReportConfirmed(1));

            Assert.AreEqual(UpgradeBuyResult.Bought, _shop.TryBuy("table_3"));

            Assert.AreEqual(600, _treasury.CleanBalance);
            Assert.IsTrue(_shop.Owns("table_3"));
            Assert.AreEqual(1, _applied.Count);
            Assert.AreEqual("table_3", _purchased.Single().UpgradeId);
            Assert.AreEqual(400, _purchased.Single().Price);
            Assert.IsEmpty(_shop.GetOffers());
            Assert.AreEqual(UpgradeBuyResult.AlreadyOwned, _shop.TryBuy("table_3"));
        }

        [Test]
        public void Buy_LockedOrUnknown_Fails()
        {
            _bus.Publish(new DayReportConfirmed(1));

            Assert.AreEqual(UpgradeBuyResult.Locked, _shop.TryBuy("cctv"));
            Assert.AreEqual(UpgradeBuyResult.Unknown, _shop.TryBuy("jacuzzi"));
            Assert.AreEqual(1000, _treasury.CleanBalance);
        }

        [Test]
        public void Buy_DirtyMoneyDoesNotCount()
        {
            Assert.IsTrue(_treasury.TrySpendClean(500, MoneyCategories.Repair)); // 500 temiz kaldı, CCTV 900
            _treasury.Earn(MoneyKind.Dirty, 5000, MoneyCategories.TableIncome);
            _bus.Publish(new DayReportConfirmed(4));

            Assert.AreEqual(UpgradeBuyResult.NotEnoughCleanMoney, _shop.TryBuy("cctv"));
            Assert.IsEmpty(_applied);
            Assert.AreEqual(5000, _treasury.DirtyBalance);
        }

        [Test]
        public void Buy_WhenEffectCannotApply_KeepsMoney()
        {
            _applyResult = false;
            _bus.Publish(new DayReportConfirmed(1));

            Assert.AreEqual(UpgradeBuyResult.CannotApply, _shop.TryBuy("table_3"));
            Assert.AreEqual(1000, _treasury.CleanBalance);
            Assert.IsFalse(_shop.Owns("table_3"));
        }

        [Test]
        public void Buy_OnClient_Throws()
        {
            var client = new UpgradeShop(new[] { Table }, _bus, new Treasury(0, new EventBus(), false), false);
            Assert.Throws<System.InvalidOperationException>(() => client.TryBuy("table_3"));
            client.Dispose();
        }

        [Test]
        public void Saveable_RoundTrip_ReappliesWithoutMoney()
        {
            _bus.Publish(new DayReportConfirmed(1));
            _shop.TryBuy("table_3");
            var saved = JToken.FromObject(new UpgradesSaveable(_shop).Capture());
            Assert.AreEqual("table_3", (string)saved["owned"][0]);

            var bus = new EventBus();
            var treasury = new Treasury(100, bus, true);
            var applied = new List<string>();
            var loaded = new UpgradeShop(new[] { Table, Cctv }, bus, treasury, true, o =>
            {
                applied.Add(o.Id);
                return true;
            });
            new UpgradesSaveable(loaded).Restore(saved);

            Assert.IsTrue(loaded.Owns("table_3"));
            CollectionAssert.AreEqual(new[] { "table_3" }, applied);
            Assert.AreEqual(100, treasury.CleanBalance);
            loaded.Dispose();
        }

        [Test]
        public void Saveable_MissingOrUnknown_IsTolerated()
        {
            var saveable = new UpgradesSaveable(_shop);
            saveable.Restore(null);
            saveable.Restore(JToken.Parse("{\"owned\":[\"future_thing\", 3]}"));

            Assert.IsTrue(_shop.Owns("future_thing"));
            Assert.IsEmpty(_applied);
            Assert.AreEqual(new[] { "future_thing" }, _shop.Owned.ToArray());
        }
    }
}
