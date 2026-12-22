using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Characters.Tests
{
    /// <summary>Kol/bacak uzanma ve lokma hesapları.</summary>
    public sealed class LimbMathTests
    {
        private const float Tolerance = 0.002f;

        [Test]
        public void SolveJoint_KeepsBothBoneLengths_AndReachesTheTarget()
        {
            var root = new Vector3(0f, 1.4f, 0f);
            var target = new Vector3(0.1f, 1f, 0.3f);

            var joint = LimbMath.SolveJoint(root, target, 0.3f, 0.35f, Vector3.down, out var end);

            Assert.AreEqual(0.3f, Vector3.Distance(root, joint), Tolerance);
            Assert.AreEqual(0.35f, Vector3.Distance(joint, end), Tolerance);
            Assert.AreEqual(0f, Vector3.Distance(target, end), Tolerance);
        }

        [Test]
        public void SolveJoint_BendsTowardsThePole()
        {
            var joint = LimbMath.SolveJoint(Vector3.up, Vector3.zero, 0.6f, 0.6f, Vector3.forward, out _);

            Assert.Greater(joint.z, 0.1f, "Diz öne kırılır.");
        }

        [Test]
        public void SolveJoint_FarTarget_StretchesTowardsIt()
        {
            LimbMath.SolveJoint(Vector3.zero, Vector3.forward * 5f, 0.3f, 0.3f, Vector3.down, out var end);

            Assert.AreEqual(0.6f, end.z, 0.01f);
        }

        [Test]
        public void SolveJoint_TargetOnTheRoot_StaysFinite()
        {
            var joint = LimbMath.SolveJoint(Vector3.zero, Vector3.zero, 0.3f, 0.3f, Vector3.down, out var end);

            Assert.IsFalse(float.IsNaN(joint.sqrMagnitude) || float.IsNaN(end.sqrMagnitude));
        }

        [Test]
        public void Bite_GoesToTheMouthAndBack_ThenRests()
        {
            Assert.AreEqual(0f, LimbMath.Bite(0f, 4f, 0.5f), Tolerance);
            Assert.AreEqual(1f, LimbMath.Bite(1f, 4f, 0.5f), Tolerance);
            Assert.AreEqual(0f, LimbMath.Bite(3f, 4f, 0.5f), Tolerance);
            Assert.AreEqual(LimbMath.Bite(1f, 4f, 0.5f), LimbMath.Bite(5f, 4f, 0.5f), Tolerance, "Döngü tekrar eder.");
            Assert.AreEqual(0f, LimbMath.Bite(1f, 0f, 0.5f));
        }

        [Test]
        public void Ease_IsBetweenZeroAndOne()
        {
            Assert.AreEqual(0f, LimbMath.Ease(8f, 0f));
            Assert.That(LimbMath.Ease(8f, 0.02f), Is.InRange(0.01f, 0.99f));
            Assert.AreEqual(1f, LimbMath.Ease(8f, 10f), Tolerance);
        }
    }
}
