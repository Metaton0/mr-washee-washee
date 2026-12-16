using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Tables.Tests
{
    public class CheatSightTests
    {
        [Test]
        public void LookingAtTargetInRange_Sees()
        {
            Assert.IsTrue(CheatSight.CanSee(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 5f), 6f, 20f));
        }

        [Test]
        public void TooFar_DoesNotSee()
        {
            Assert.IsFalse(CheatSight.CanSee(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 6.5f), 6f, 20f));
        }

        [Test]
        public void LookingAway_DoesNotSee()
        {
            Assert.IsFalse(CheatSight.CanSee(Vector3.zero, Vector3.back, new Vector3(0f, 0f, 3f), 6f, 20f));
            Assert.IsFalse(CheatSight.CanSee(Vector3.zero, Vector3.forward, new Vector3(3f, 0f, 3f), 6f, 20f), "45° açı 20°'nin dışında.");
        }

        [Test]
        public void ZeroLookDirection_DoesNotSee()
        {
            Assert.IsFalse(CheatSight.CanSee(Vector3.zero, Vector3.zero, new Vector3(0f, 0f, 3f), 6f, 20f));
        }
    }
}
