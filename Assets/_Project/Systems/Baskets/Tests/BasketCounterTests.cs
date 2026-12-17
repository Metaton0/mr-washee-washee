using System;
using System.Collections.Generic;
using System.Linq;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Baskets.Tests
{
    public class BasketCounterTests
    {
        private const int Start = 1500;
        private const int MoneyMin = 250;
        private const int MoneyMax = 600;
        private const int LaundryFee = 30;
        private const float Open = 3f;
        private const float ExtraDelay = 90f;

        private EventBus _bus;
        private Treasury _treasury;
        private BasketCounter _counter;
        private List<BasketDelivered> _delivered;
        private List<BasketOpened> _opened;
        private List<BasketOpeningStarted> _opening;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(Start, _bus, isAuthority: true);
            _delivered = new List<BasketDelivered>();
            _opened = new List<BasketOpened>();
            _opening = new List<BasketOpeningStarted>();
            _bus.Subscribe<BasketDelivered>(_delivered.Add);
            _bus.Subscribe<BasketOpened>(_opened.Add);
            _bus.Subscribe<BasketOpeningStarted>(_opening.Add);
        }

        [TearDown]
        public void TearDown() => _counter?.Dispose();

        private static BasketRules Rules(float earlyLaundry = 0.55f, float laterLaundry = 0.5f, float laterMarked = 0.1f, float extra = 0.3f) =>
            new BasketRules(earlyLaundry, 6, laterLaundry, laterMarked, MoneyMin, MoneyMax, LaundryFee, Open, 5, extra, ExtraDelay);

        private BasketCounter Counter(BasketRules rules = null, int seed = 7, int before = 0) =>
            _counter = new BasketCounter(rules ?? Rules(), _bus, _treasury, new RunSeed(seed), before);

        private void Arrive(int day) => _bus.Publish(new DayEventTriggered(day, BasketEventIds.Arrives));

        private BasketOpened OpenAndWait(int basketId)
        {
            Assert.IsTrue(_counter.TryOpen(basketId));
            _counter.Tick(Open);
            return _opened.Last(e => e.BasketId == basketId);
        }

        [Test]
        public void ArrivesEvent_DeliversBasketToCounter()
        {
            var counter = Counter();
            _bus.Publish(new DayStarted(5));

            Arrive(5);

            Assert.AreEqual(1, _delivered.Count);
            Assert.AreEqual(5, _delivered[0].DayNumber);
            CollectionAssert.AreEqual(new[] { 1 }, counter.BasketIds);
        }

        [Test]
        public void CarrierArrived_DeliversBasketToCounter()
        {
            var counter = Counter();
            _bus.Publish(new DayStarted(5));

            _bus.Publish(new BasketCarrierArrived(5));

            Assert.AreEqual(1, _delivered.Count);
            CollectionAssert.AreEqual(new[] { 1 }, counter.BasketIds);
        }

        [Test]
        public void OtherDayEvent_DoesNothing()
        {
            Counter();

            _bus.Publish(new DayEventTriggered(5, "cheater_arrives"));

            Assert.AreEqual(0, _delivered.Count);
        }

        [Test]
        public void FirstBasketEver_IsMoney_AndGoesToTreasuryAsDirty()
        {
            Counter(Rules(earlyLaundry: 1f));
            _bus.Publish(new DayStarted(5));
            Arrive(5);

            var result = OpenAndWait(1);

            Assert.AreEqual(BasketContent.Money, result.Content);
            Assert.That(result.Amount, Is.InRange(MoneyMin, MoneyMax));
            Assert.AreEqual(result.Amount, _treasury.DirtyBalance);
            Assert.AreEqual(Start, _treasury.CleanBalance);
            Assert.AreEqual(MoneyCategories.BasketMoney, _treasury.GetLedger()[0].Category);
        }

        [Test]
        public void LaundryBasket_PaysCleanFeeWhenOwnerPicksUpAtDayEnd()
        {
            Counter(Rules(earlyLaundry: 1f), before: 1);
            _bus.Publish(new DayStarted(5));
            Arrive(5);

            var result = OpenAndWait(_delivered[0].BasketId);
            Assert.AreEqual(BasketContent.Laundry, result.Content);
            Assert.AreEqual(0, result.Amount);
            Assert.AreEqual(Start, _treasury.CleanBalance, "Ücret sahibi alınca.");

            _bus.Publish(new DayEnded(5));

            Assert.AreEqual(Start + LaundryFee, _treasury.CleanBalance);
            Assert.AreEqual(0, _treasury.DirtyBalance);
        }

        [Test]
        public void UnopenedBasket_LeavesAtDayEndWithoutMoney()
        {
            var counter = Counter();
            _bus.Publish(new DayStarted(5));
            Arrive(5);

            _bus.Publish(new DayEnded(5));

            Assert.AreEqual(0, counter.BasketIds.Count);
            Assert.AreEqual(0, _treasury.DirtyBalance);
            Assert.AreEqual(Start, _treasury.CleanBalance);
        }

        [Test]
        public void Opening_TakesOpenSeconds_AndIsAnnounced()
        {
            var counter = Counter();
            _bus.Publish(new DayStarted(5));
            Arrive(5);

            Assert.IsTrue(counter.TryOpen(1));
            Assert.AreEqual(1, _opening.Count);
            Assert.AreEqual(Open, _opening[0].DurationSeconds);

            counter.Tick(Open - 0.5f);
            Assert.AreEqual(0, _opened.Count, "Açılış bitmeden içerik yok.");

            counter.Tick(0.5f);
            Assert.AreEqual(1, _opened.Count);
            Assert.IsTrue(counter.IsOpened(1));
        }

        [Test]
        public void Basket_CannotBeOpenedTwice()
        {
            var counter = Counter();
            _bus.Publish(new DayStarted(5));
            Arrive(5);
            OpenAndWait(1);

            Assert.IsFalse(counter.TryOpen(1));
            Assert.IsFalse(counter.CanOpen(1));
            Assert.AreEqual(1, _opened.Count);
        }

        [Test]
        public void BothContents_Happen()
        {
            var contents = new HashSet<BasketContent>();
            Counter(before: 1);
            _bus.Publish(new DayStarted(5));
            for (var i = 0; i < 40; i++)
            {
                var id = _counter.Deliver();
                contents.Add(OpenAndWait(id).Content);
            }

            CollectionAssert.AreEquivalent(new[] { BasketContent.Laundry, BasketContent.Money }, contents);
        }

        [Test]
        public void DemoDays_NeverGiveMarkedMoney()
        {
            Counter(Rules(earlyLaundry: 0f, laterMarked: 1f, laterLaundry: 0f), before: 1);
            _bus.Publish(new DayStarted(5));

            for (var i = 0; i < 20; i++)
            {
                Assert.AreNotEqual(BasketContent.MarkedMoney, OpenAndWait(_counter.Deliver()).Content);
            }
        }

        [Test]
        public void LaterDays_CanGiveMarkedMoney_TrackedForLaundering()
        {
            var counter = Counter(Rules(laterLaundry: 0f, laterMarked: 1f), before: 1);
            _bus.Publish(new DayStarted(6));

            var result = OpenAndWait(counter.Deliver());

            Assert.AreEqual(BasketContent.MarkedMoney, result.Content);
            Assert.AreEqual(result.Amount, counter.MarkedMoneyToday);
            Assert.AreEqual(result.Amount, _treasury.DirtyBalance, "İşaretli para da kirli para gibi kasaya girer.");
        }

        [Test]
        public void SameSeed_SameContentsAndAmounts()
        {
            CollectionAssert.AreEqual(Run(seed: 11), Run(seed: 11));
        }

        [Test]
        public void ExtraBasket_ArrivesAfterDelay_WhenChanceHits()
        {
            Counter(Rules(extra: 1f));
            _bus.Publish(new DayStarted(5));
            Arrive(5);
            OpenAndWait(1);

            _counter.Tick(ExtraDelay - 1f);
            Assert.AreEqual(1, _delivered.Count);

            _counter.Tick(1.5f);
            Assert.AreEqual(2, _delivered.Count);

            OpenAndWait(2);
            _counter.Tick(ExtraDelay * 2);
            Assert.AreEqual(2, _delivered.Count, "Ek sepet şansı günde bir kez.");
        }

        [Test]
        public void ExtraBasket_NotOnOtherDays()
        {
            Counter(Rules(extra: 1f));
            _bus.Publish(new DayStarted(6));
            Arrive(6);
            OpenAndWait(1);

            _counter.Tick(ExtraDelay * 2);

            Assert.AreEqual(1, _delivered.Count);
        }

        [Test]
        public void Rules_RejectInvalidValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BasketRules(1.5f, 6, 0.5f, 0.1f, MoneyMin, MoneyMax, LaundryFee, Open, 5, 0.3f, ExtraDelay));
            Assert.Throws<ArgumentException>(() => new BasketRules(0.5f, 6, 0.8f, 0.3f, MoneyMin, MoneyMax, LaundryFee, Open, 5, 0.3f, ExtraDelay));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BasketRules(0.5f, 6, 0.5f, 0.1f, 600, 250, LaundryFee, Open, 5, 0.3f, ExtraDelay));
        }

        [Test]
        public void Config_DefaultsMatchDocs()
        {
            var config = ScriptableObject.CreateInstance<BasketConfig>();
            try
            {
                var rules = config.CreateRules();

                Assert.AreEqual(0.55f, rules.EarlyLaundryChance, 0.0001f);
                Assert.AreEqual(6, rules.LaterFromDay);
                Assert.AreEqual(0.5f, rules.LaterLaundryChance, 0.0001f);
                Assert.AreEqual(0.1f, rules.LaterMarkedChance, 0.0001f);
                Assert.AreEqual(250, rules.MoneyMin);
                Assert.AreEqual(600, rules.MoneyMax);
                Assert.AreEqual(30, rules.LaundryFee);
                Assert.AreEqual(5, rules.ExtraBasketDay);
                Assert.AreEqual(0.3f, rules.ExtraBasketChance, 0.0001f);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void ConfigAsset_Exists()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<BasketConfig>("Assets/_Project/Systems/Baskets/Data/BasketConfig.asset"));
        }

        private List<string> Run(int seed)
        {
            var bus = new EventBus();
            var treasury = new Treasury(Start, bus, isAuthority: true);
            var results = new List<string>();
            bus.Subscribe<BasketOpened>(e => results.Add(e.Content + ":" + e.Amount));
            using (var counter = new BasketCounter(Rules(), bus, treasury, new RunSeed(seed)))
            {
                bus.Publish(new DayStarted(5));
                for (var i = 0; i < 10; i++)
                {
                    counter.TryOpen(counter.Deliver());
                    counter.Tick(Open);
                }
            }

            return results;
        }
    }
}
