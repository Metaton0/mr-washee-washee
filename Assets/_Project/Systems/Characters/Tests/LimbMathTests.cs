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
        public void Stretch_OnlyWhenTheArmIsTooShort_AndOnlySoFar()
        {
            Assert.AreEqual(1f, LimbMath.Stretch(0.3f, 0.4f, 1.5f), 1e-4f);
            Assert.AreEqual(1.25f, LimbMath.Stretch(0.5f, 0.4f, 1.5f), 1e-4f);
            Assert.AreEqual(1.5f, LimbMath.Stretch(2f, 0.4f, 1.5f), 1e-4f);
            Assert.AreEqual(1f, LimbMath.Stretch(2f, 0.4f, 0f), 1e-4f, "esnemeyen kol kısalmaz");
            Assert.AreEqual(1f, LimbMath.Stretch(2f, 0f, 1.5f), 1e-4f);
        }

        [Test]
        public void FallingHips_FeetNeverSinkIntoTheFloor()
        {
            const float standing = 0.85f;
            const float lying = 0.13f;

            Assert.AreEqual(standing, LimbMath.FallingHips(standing, lying, 0f), 1e-4f, "ayakta");
            Assert.AreEqual(lying, LimbMath.FallingHips(standing, lying, 90f), 1e-4f, "yerde");
            for (var tilt = 0f; tilt <= 90f; tilt += 5f)
            {
                var feet = LimbMath.FallingHips(standing, lying, tilt) - standing * Mathf.Cos(tilt * Mathf.Deg2Rad);
                Assert.GreaterOrEqual(feet, -1e-4f, $"{tilt} derece");
            }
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
        public void SeatDrop_PutsTheFeetDown_ButNeverSinksTheHipIntoTheSeat()
        {
            Assert.AreEqual(0.4f, LimbMath.SeatDrop(0.4f, 0.95f, 0.5f), Tolerance, "Uzun bacak: ayak yere değer.");
            Assert.AreEqual(0.2f, LimbMath.SeatDrop(0.35f, 0.7f, 0.5f), Tolerance, "Kısa bacak: kalça minderde kalır, ayak sallanır.");
            Assert.AreEqual(0f, LimbMath.SeatDrop(0.3f, 0.45f, 0.5f), Tolerance, "Kalça zaten alçaksa aşağı itilmez.");
            Assert.AreEqual(-0.05f, LimbMath.SeatDrop(-0.05f, 0.6f, 0.5f), Tolerance, "Ayak yerin altındaysa kişi yükselir.");
        }

        [Test]
        public void Ease_IsBetweenZeroAndOne()
        {
            Assert.AreEqual(0f, LimbMath.Ease(8f, 0f));
            Assert.That(LimbMath.Ease(8f, 0.02f), Is.InRange(0.01f, 0.99f));
            Assert.AreEqual(1f, LimbMath.Ease(8f, 10f), Tolerance);
        }

        [Test]
        public void Gaze_TurnsTowardsTheTarget_WithinTheLimit_AndIgnoresWhatIsBehind()
        {
            var limit = new Vector2(60f, 25f);
            Assert.AreEqual(45f, LimbMath.Gaze(new Vector3(1f, 0f, 1f), limit).x, 0.01f);
            Assert.AreEqual(60f, LimbMath.Gaze(new Vector3(5f, 0f, 0.1f), limit).x, 0.01f);
            Assert.AreEqual(-25f, LimbMath.Gaze(new Vector3(0f, 5f, 1f), limit).y, 0.01f);
            Assert.AreEqual(Vector2.zero, LimbMath.Gaze(new Vector3(0.2f, 0f, -1f), limit));
        }
    }
}
