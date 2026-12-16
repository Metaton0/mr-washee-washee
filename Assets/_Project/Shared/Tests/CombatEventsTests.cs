using System;
using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public sealed class CombatEventsTests
    {
        [Test]
        public void BrawlAreas_MapToLocationIds()
        {
            Assert.AreEqual("laundromat", BrawlAreas.ToLocationId(BrawlArea.Laundromat));
            Assert.AreEqual("casino", BrawlAreas.ToLocationId(BrawlArea.Casino));
            Assert.AreEqual("street", BrawlAreas.ToLocationId(BrawlArea.Street));
        }

        [Test]
        public void NpcKey_CombinesTypeAndId()
        {
            Assert.AreEqual("gang_5", BrawlAreas.NpcKey("gang", 5));
            Assert.AreEqual("npc_3", BrawlAreas.NpcKey(null, 3));
        }

        [Test]
        public void LeaveReasons_KeepTheirNumbers()
        {
            Assert.AreEqual(5, (int)CustomerLeaveReason.ThrownOut);
            Assert.AreEqual(6, (int)CustomerLeaveReason.Assaulted);
        }
    }
}
