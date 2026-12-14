using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public class EconomyEventsTests
    {
        [Test]
        public void MoneyChanged_PublishedOnBus_ReachesListenerWithAllFields()
        {
            // Arrange
            var bus = new EventBus();
            MoneyChanged? received = null;
            bus.Subscribe<MoneyChanged>(e => received = e);

            // Act
            bus.Publish(new MoneyChanged(MoneyKind.Dirty, 30, "table_income", 1500, 30));

            // Assert
            Assert.IsTrue(received.HasValue);
            Assert.AreEqual(MoneyKind.Dirty, received.Value.Kind);
            Assert.AreEqual(30, received.Value.Delta);
            Assert.AreEqual("table_income", received.Value.Category);
            Assert.AreEqual(1500, received.Value.CleanBalance);
            Assert.AreEqual(30, received.Value.DirtyBalance);
        }

        [Test]
        public void MoneyChanged_NegativeDelta_IsAnExpense()
        {
            var change = new MoneyChanged(MoneyKind.Clean, -150, "uncaught_cheater_penalty", 1350, 0);

            Assert.AreEqual(-150, change.Delta);
        }

        [TestCase(null)]
        [TestCase("")]
        public void MoneyChanged_WithoutCategory_Throws(string category)
        {
            Assert.Throws<ArgumentException>(() => new MoneyChanged(MoneyKind.Clean, 1, category, 1, 0));
        }

        [Test]
        public void MoneyKind_Values_AreStable()
        {
            // Kayıtta ve olaylarda kullanılır; sayıları değişmemeli.
            Assert.AreEqual(0, (int)MoneyKind.Clean);
            Assert.AreEqual(1, (int)MoneyKind.Dirty);
        }

        [Test]
        public void MoneyChanged_TwoListeners_BothReceiveIt()
        {
            var bus = new EventBus();
            var first = new List<int>();
            var second = new List<int>();
            bus.Subscribe<MoneyChanged>(e => first.Add(e.Delta));
            bus.Subscribe<MoneyChanged>(e => second.Add(e.Delta));

            bus.Publish(new MoneyChanged(MoneyKind.Clean, 20, "laundry_fee", 1520, 0));

            CollectionAssert.AreEqual(new[] { 20 }, first);
            CollectionAssert.AreEqual(new[] { 20 }, second);
        }
    }
}
