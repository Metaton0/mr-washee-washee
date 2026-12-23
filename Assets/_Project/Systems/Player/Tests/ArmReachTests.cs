using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Player.Tests
{
    /// <summary>Yumruk ve uzanan el hedefe değer (#186).</summary>
    public sealed class ArmReachTests
    {
        private const float Tip = 0.24f;
        private static readonly Vector3 Shoulder = new Vector3(0.35f, -0.42f, 0f);

        private static ArmReach Toward(Vector3 target, float farthest = 1.5f) =>
            ArmReach.Toward(Shoulder, target, Tip, 0.62f, 0.7f, 0.5f, farthest);

        private static Vector3 TipOf(ArmReach reach) => reach.Wrist + (reach.Wrist - Shoulder).normalized * (Tip * reach.Stretch);

        [Test]
        public void TipTouchesTheTarget_NearAndFar()
        {
            foreach (var distance in new[] { 0.9f, 1.1f, 1.4f })
            {
                var target = new Vector3(0f, -0.1f, distance);
                Assert.That(Vector3.Distance(target, TipOf(Toward(target))), Is.LessThan(1e-3f), distance + " m");
            }
        }

        [Test]
        public void WristFor_PutsTheTipOnTheTarget_HoweverTheHandIsTurned()
        {
            var tip = new Vector3(0f, -0.04f, Tip);
            foreach (var turn in new[] { Quaternion.identity, Quaternion.Euler(12f, -25f, 0f), Quaternion.Euler(-20f, 15f, 40f) })
            {
                var target = new Vector3(0.05f, -0.1f, 1.2f);
                var reach = Toward(target);
                var wrist = reach.WristFor(Shoulder, turn, tip);
                var touched = wrist + turn * new Vector3(tip.x, tip.y, tip.z * reach.Stretch);
                Assert.That(Vector3.Distance(target, touched), Is.LessThan(1e-3f));
            }
        }

        [Test]
        public void TooFar_StopsAtTheLimit_InTheSameDirection()
        {
            var reach = Toward(new Vector3(0f, 0f, 5f));
            Assert.That(Vector3.Distance(new Vector3(0f, 0f, 1.5f), TipOf(reach)), Is.LessThan(1e-3f));
        }

        [Test]
        public void VeryNear_HandDoesNotPullBack_AndArmDoesNotShrink()
        {
            var reach = Toward(new Vector3(0f, -0.2f, 0.45f));
            Assert.AreEqual(0.5f, Vector3.Distance(Shoulder, reach.Wrist), 1e-3f);
            Assert.GreaterOrEqual(reach.Stretch, 1f);
        }

        [Test]
        public void FarTarget_StretchesTheArm_SoItsEndStaysAtTheShoulder()
        {
            Assert.Greater(Toward(new Vector3(0f, 0f, 1.5f)).Stretch, 1.7f);
        }
    }
}
