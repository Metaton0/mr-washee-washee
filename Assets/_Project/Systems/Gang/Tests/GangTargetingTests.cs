using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Gang.Tests
{
    public sealed class GangTargetingTests
    {
        private static GangTargetCandidate C(int id, bool brawler, bool down, float distance) =>
            new GangTargetCandidate(new PlayerId(id), brawler, down, distance);

        [Test]
        public void PrefersBrawler_EvenIfFarther()
        {
            Assert.IsTrue(GangTargeting.TryPick(new[] { C(1, false, false, 1f), C(2, true, false, 8f) }, out var t));
            Assert.AreEqual(2, t.Value);
        }

        [Test]
        public void BrawlerDown_PicksNearestStanding()
        {
            Assert.IsTrue(GangTargeting.TryPick(new[] { C(1, false, false, 5f), C(2, true, true, 1f), C(3, false, false, 2f) }, out var t));
            Assert.AreEqual(3, t.Value);
        }

        [Test]
        public void EveryoneDown_NoTarget()
        {
            Assert.IsFalse(GangTargeting.TryPick(new[] { C(1, false, true, 1f) }, out _));
            Assert.IsFalse(GangTargeting.TryPick(null, out _));
        }
    }
}
