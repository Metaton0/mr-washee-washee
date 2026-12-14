using System;
using NUnit.Framework;

namespace MrWashee.Networking.Tests
{
    public class SessionRulesTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(4)]
        public void CanJoin_BelowCapacity_ReturnsTrue(int currentPlayers)
        {
            var rules = new SessionRules(5);

            Assert.IsTrue(rules.CanJoin(currentPlayers));
        }

        [TestCase(5)]
        [TestCase(6)]
        public void CanJoin_AtOrAboveCapacity_ReturnsFalse(int currentPlayers)
        {
            var rules = new SessionRules(5);

            Assert.IsFalse(rules.CanJoin(currentPlayers));
        }

        [Test]
        public void Constructor_WithNonPositiveCapacity_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new SessionRules(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new SessionRules(-1));
        }

        [Test]
        public void CanJoin_WithNegativePlayerCount_Throws()
        {
            var rules = new SessionRules(5);

            Assert.Throws<ArgumentOutOfRangeException>(() => rules.CanJoin(-1));
        }

        [Test]
        public void MaxPlayers_ReturnsConfiguredCapacity()
        {
            Assert.AreEqual(3, new SessionRules(3).MaxPlayers);
        }
    }
}
