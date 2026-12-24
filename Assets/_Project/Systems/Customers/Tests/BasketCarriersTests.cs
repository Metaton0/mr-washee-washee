using System.Collections.Generic;
using NUnit.Framework;

namespace MrWashee.Customers.Tests
{
    public class BasketCarriersTests
    {
        private BasketCarriers _carriers;
        private List<string> _log;

        [SetUp]
        public void SetUp()
        {
            _carriers = new BasketCarriers(3f, 1000);
            _log = new List<string>();
            _carriers.Spawned += c => _log.Add("spawn " + c.Id);
            _carriers.HandedOver += c => _log.Add("hand " + c.Id + " day" + c.Day);
            _carriers.Leaving += c => _log.Add("leave " + c.Id);
            _carriers.Gone += c => _log.Add("gone " + c.Id);
        }

        [Test]
        public void Tick_WithStableCarriers_ReusesSnapshot()
        {
            _carriers.OnDayEvent(5, BasketCarriers.EventId);
            _carriers.Tick(1f);
            var before = System.GC.GetAllocatedBytesForCurrentThread();
            _carriers.Tick(1f);
            var after = System.GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(before, after);
        }

        [Test]
        public void OtherDayEvents_AreIgnored()
        {
            Assert.IsFalse(_carriers.OnDayEvent(5, "basket_arrives"));
            Assert.IsEmpty(_carriers.Carriers);
        }

        [Test]
        public void FullVisit_WalksIn_HandsOver_Waits_Leaves()
        {
            Assert.IsTrue(_carriers.OnDayEvent(5, BasketCarriers.EventId));
            _carriers.ReportArrived(1000);
            _carriers.Tick(2.9f);
            Assert.AreEqual(BasketCarriers.Phase.AtCounter, _carriers.Carriers[0].Phase);
            _carriers.Tick(0.2f);
            _carriers.ReportArrived(1000);

            CollectionAssert.AreEqual(new[] { "spawn 1000", "hand 1000 day5", "leave 1000", "gone 1000" }, _log);
            Assert.IsEmpty(_carriers.Carriers);
        }

        [Test]
        public void HandOver_HappensOnce()
        {
            _carriers.OnDayEvent(5, BasketCarriers.EventId);
            _carriers.ReportArrived(1000);
            _carriers.ReportArrived(1000);
            Assert.AreEqual(1, _log.FindAll(l => l.StartsWith("hand")).Count);
        }

        [Test]
        public void PutDownTime_BasketIsHandedOver_OnlyAfterItIsOnTheCounter()
        {
            _carriers = new BasketCarriers(3f, 1000, 0.9f);
            _carriers.PuttingDown += c => _log.Add("put " + c.Id);
            _carriers.HandedOver += c => _log.Add("hand " + c.Id);
            _carriers.OnDayEvent(5, BasketCarriers.EventId);
            _carriers.ReportArrived(1000);
            _carriers.Tick(0.8f);
            CollectionAssert.AreEqual(new[] { "put 1000" }, _log);
            _carriers.Tick(0.2f);
            CollectionAssert.AreEqual(new[] { "put 1000", "hand 1000" }, _log);
            Assert.AreEqual(BasketCarriers.Phase.AtCounter, _carriers.Carriers[0].Phase);
        }

        [Test]
        public void HitWhilePuttingDown_ComesBackToTheCounter()
        {
            _carriers = new BasketCarriers(3f, 1000, 0.9f);
            _carriers.HandedOver += c => _log.Add("hand " + c.Id);
            _carriers.OnDayEvent(5, BasketCarriers.EventId);
            _carriers.ReportArrived(1000);
            _carriers.Interrupt(1000);
            _carriers.Tick(5f);
            Assert.IsEmpty(_log);
            _carriers.ReportArrived(1000);
            _carriers.Tick(1f);
            CollectionAssert.AreEqual(new[] { "hand 1000" }, _log);
        }

        [Test]
        public void EndDay_RemovesAll_AndIdsKeepGrowing()
        {
            _carriers.OnDayEvent(5, BasketCarriers.EventId);
            _carriers.OnDayEvent(5, BasketCarriers.EventId);
            _carriers.EndDay();
            Assert.IsEmpty(_carriers.Carriers);
            _carriers.OnDayEvent(6, BasketCarriers.EventId);
            Assert.AreEqual(1002, _carriers.Carriers[0].Id);
        }
    }
}
