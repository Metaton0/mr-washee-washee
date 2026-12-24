using MrWashee.Shared;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Combat.Tests
{
    public sealed class CombatRulesTests
    {
        private static readonly Pose Door = new Pose(Vector3.zero, Quaternion.identity);       // içeri +Z
        private static readonly Pose Curtain = new Pose(new Vector3(3f, 0f, 8f), Quaternion.identity);

        [Test]
        public void IsOutside_OnlyBeyondTheThresholdMargin()
        {
            Assert.IsFalse(CombatRules.IsOutside(new Vector3(0f, 1f, 2f), Door, 0.4f));
            Assert.IsFalse(CombatRules.IsOutside(new Vector3(0f, 1f, -0.3f), Door, 0.4f));
            Assert.IsTrue(CombatRules.IsOutside(new Vector3(0.5f, 0.2f, -0.5f), Door, 0.4f));
        }

        [Test]
        public void IsLost_OnlyFarBelowTheRootOrBroken()
        {
            var root = new Vector3(2f, 0.05f, 3f);
            Assert.IsFalse(CombatRules.IsLost(new Vector3(9f, 0.2f, -6f), root, 3f), "Uzağa atılan beden kayıp değildir.");
            Assert.IsFalse(CombatRules.IsLost(new Vector3(2f, -1f, 3f), root, 3f));
            Assert.IsTrue(CombatRules.IsLost(new Vector3(2f, -3.5f, 3f), root, 3f));
            Assert.IsTrue(CombatRules.IsLost(new Vector3(0f, float.NaN, 0f), root, 3f));
        }

        [Test]
        public void AreaOf_SplitsStreetLaundromatCasino()
        {
            Assert.AreEqual(BrawlArea.Street, CombatRules.AreaOf(new Vector3(0f, 0f, -2f), Door, Curtain));
            Assert.AreEqual(BrawlArea.Laundromat, CombatRules.AreaOf(new Vector3(-2f, 0f, 4f), Door, Curtain));
            Assert.AreEqual(BrawlArea.Casino, CombatRules.AreaOf(new Vector3(0f, 0f, 12f), Door, Curtain));
        }

        [Test]
        public void CooldownPassed_ForgivesALittleLatency()
        {
            Assert.IsTrue(CombatRules.CooldownPassed(0.3f, 0.35f, 0.2f));
            Assert.IsFalse(CombatRules.CooldownPassed(0.2f, 0.35f, 0.2f));
        }

        [Test]
        public void Flat_DropsVertical()
        {
            Assert.AreEqual(Vector3.right, CombatRules.Flat(new Vector3(2f, 5f, 0f)));
            Assert.AreEqual(Vector3.forward, CombatRules.Flat(Vector3.up));
        }

        [TestCase(0.4f, 10f, 0.4f)]
        [TestCase(5f, 0.4f, 0.5f)]
        [TestCase(-1f, 10f, 0f)]
        [TestCase(float.NaN, 10f, 0f)]
        public void ReportedChargeCannotExceedTheTimeSinceTheLastHit(float held, float since, float expected) =>
            Assert.AreEqual(expected, CombatRules.ClampHeld(held, since, 0.25f), 1e-4f);
    }
}
