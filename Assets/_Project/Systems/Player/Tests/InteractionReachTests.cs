using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Player.Tests
{
    public sealed class InteractionReachTests
    {
        [Test]
        public void IsWithinReach_InsideRange_True()
        {
            Assert.IsTrue(InteractionReach.IsWithinReach(Vector3.zero, new Vector3(0f, 0f, 2f), 2.2f, 0f));
        }

        [Test]
        public void IsWithinReach_JustOutsideButInsideTolerance_True()
        {
            Assert.IsTrue(InteractionReach.IsWithinReach(Vector3.zero, new Vector3(0f, 0f, 2.6f), 2.2f, 0.5f));
        }

        [Test]
        public void IsWithinReach_BeyondTolerance_False()
        {
            Assert.IsFalse(InteractionReach.IsWithinReach(Vector3.zero, new Vector3(0f, 0f, 3f), 2.2f, 0.5f));
        }

        [Test]
        public void IsWithinReach_NegativeTolerance_TreatedAsZero()
        {
            Assert.IsTrue(InteractionReach.IsWithinReach(Vector3.zero, new Vector3(0f, 0f, 2.2f), 2.2f, -1f));
            Assert.IsFalse(InteractionReach.IsWithinReach(Vector3.zero, new Vector3(0f, 0f, 2.3f), 2.2f, -1f));
        }
    }
}
