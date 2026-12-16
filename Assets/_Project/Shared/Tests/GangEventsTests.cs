using System;
using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public sealed class GangEventsTests
    {
        [Test]
        public void GangArrived_CarriesData()
        {
            var e = new GangArrived("day3_harac", 3, 600, 30f);
            Assert.AreEqual("day3_harac", e.EncounterId);
            Assert.AreEqual(3, e.MemberCount);
            Assert.AreEqual(600, e.Demand);
            Assert.AreEqual(30f, e.DecisionSeconds);
        }

        [Test]
        public void GangEvents_RejectBadValues()
        {
            Assert.Throws<ArgumentException>(() => new GangArrived("", 1, 600, 30f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GangArrived("x", 0, 600, 30f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GangFightStarted("x", 0, 90f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GangResolved("x", GangOutcome.Paid, -1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PlayerKnockedDown(new PlayerId(1), 0f));
        }

        [Test]
        public void GangOutcome_NumbersAreFixed()
        {
            Assert.AreEqual(0, (int)GangOutcome.Paid);
            Assert.AreEqual(1, (int)GangOutcome.FightWon);
            Assert.AreEqual(2, (int)GangOutcome.FightLost);
        }

        [Test]
        public void PlayerKnockDownEvents_CarryPlayer()
        {
            var down = new PlayerKnockedDown(new PlayerId(7), 3f);
            Assert.AreEqual(7, down.Player.Value);
            Assert.AreEqual(3f, down.Seconds);
            Assert.AreEqual(7, new PlayerGotUp(new PlayerId(7)).Player.Value);
        }
    }
}
