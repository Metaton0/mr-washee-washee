using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Player.Tests
{
    public sealed class ThrowMathTests
    {
        private static readonly GrabSettings Settings =
            new GrabSettings(2.2f, 1.2f, 1.5f, 40f, 12f, 5f, 0.35f, 0.25f, 0.5f, 4f, 0.2f);

        [Test]
        public void SpeedFor_LightObject_FullSpeed()
        {
            Assert.AreEqual(12f, ThrowMath.SpeedFor(1f, Settings), 1e-4f);
            Assert.AreEqual(12f, ThrowMath.SpeedFor(5f, Settings), 1e-4f);
        }

        [Test]
        public void SpeedFor_HeavierObject_Slower()
        {
            Assert.AreEqual(6f, ThrowMath.SpeedFor(10f, Settings), 1e-4f);
            Assert.Less(ThrowMath.SpeedFor(20f, Settings), ThrowMath.SpeedFor(10f, Settings));
        }

        [Test]
        public void SpeedFor_VeryHeavy_NotBelowMinimumFraction()
        {
            Assert.AreEqual(12f * 0.35f, ThrowMath.SpeedFor(1000f, Settings), 1e-4f);
        }

        [Test]
        public void ThrowVelocity_AlongLookDirection()
        {
            var velocity = ThrowMath.ThrowVelocity(new Vector3(0f, 0f, 3f), 1f, Settings);
            Assert.That(Vector3.Distance(velocity, new Vector3(0f, 0f, 12f)), Is.LessThan(1e-4f));
        }

        [Test]
        public void IsPlausible_WithinTolerance_True()
        {
            Assert.IsTrue(ThrowMath.IsPlausible(Vector3.forward * 12f, Settings));
            Assert.IsTrue(ThrowMath.IsPlausible(Vector3.forward * 14.9f, Settings));
        }

        [Test]
        public void IsPlausible_TooFast_False()
        {
            Assert.IsFalse(ThrowMath.IsPlausible(Vector3.forward * 15.1f, Settings));
        }
    }
}
