using System;
using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public sealed class CombatEventsTests
    {
        [Test]
        public void BrawlHappened_CarriesData_AndDefaultsUnknownType()
        {
            var brawl = new BrawlHappened(BrawlArea.Laundromat, 2, "persistent");
            Assert.AreEqual(BrawlArea.Laundromat, brawl.Area);
            Assert.AreEqual(2, brawl.Size);
            Assert.AreEqual("persistent", brawl.TargetTypeId);
            Assert.AreEqual("unknown", new BrawlHappened(BrawlArea.Casino, 1, null).TargetTypeId);
        }

        [Test]
        public void BrawlHappened_ZeroSize_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BrawlHappened(BrawlArea.Street, 0, "x"));
        }

        [Test]
        public void ThrownOut_CarriesData_AndRejectsEmptyType()
        {
            var thrown = new ThrownOut(7, "persistent");
            Assert.AreEqual(7, thrown.CustomerId);
            Assert.AreEqual("persistent", thrown.TypeId);
            Assert.Throws<ArgumentException>(() => new ThrownOut(1, ""));
        }

        [Test]
        public void LeaveReasons_KeepTheirNumbers()
        {
            Assert.AreEqual(5, (int)CustomerLeaveReason.ThrownOut);
            Assert.AreEqual(6, (int)CustomerLeaveReason.Assaulted);
        }
    }
}
