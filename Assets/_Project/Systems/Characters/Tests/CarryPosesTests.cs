using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Characters.Tests
{
    /// <summary>Eller taşınan, itilen, dokunulan şeye değer (#186).</summary>
    public sealed class CarryPosesTests
    {
        private static readonly Vector3 Shoulder = new Vector3(0.14f, 1.26f, 0f);

        private static Vector3 PalmOf(HandPose hand) =>
            hand.Wrist + hand.Fingers.normalized * CarryPoses.PalmAlong + hand.Palm.normalized * CarryPoses.PalmDepth;

        [Test]
        public void Box_PalmsRestOnBothSides_FacingEachOther()
        {
            var box = new Bounds(new Vector3(0f, 1.1f, 0.55f), new Vector3(0.6f, 0.4f, 0.45f));
            var pose = CarryPoses.Box(box, Shoulder, 0.1f, 0.1f, 0.2f);
            Assert.AreEqual(box.max.x, PalmOf(pose.Right).x, 1e-3f);
            Assert.AreEqual(box.min.x, PalmOf(pose.Left).x, 1e-3f);
            Assert.Less(pose.Right.Palm.x, -0.8f, "sağ avuç içeri");
            Assert.Greater(pose.Left.Palm.x, 0.8f, "sol avuç içeri");
            Assert.AreEqual(pose.Right.Wrist.y, pose.Left.Wrist.y, 1e-3f);
            Assert.That(PalmOf(pose.Right).z, Is.InRange(box.min.z, box.max.z));
            Assert.Greater(pose.Right.Fingers.z, 0.5f, "parmaklar öne");
        }

        [Test]
        public void Grip_ClosesAroundTheHandle_ThumbAlongIt()
        {
            var handle = new Vector3(0.24f, 1.35f, 0.45f);
            foreach (var right in new[] { true, false })
            {
                var pose = CarryPoses.Grip(handle, Vector3.up, right, Shoulder, 1f);
                Assert.That(Vector3.Distance(handle, PalmOf(pose)), Is.LessThan(1e-3f));
                Assert.AreEqual(right ? -1f : 1f, Mathf.Sign(pose.Palm.x));
            }
        }

        [Test]
        public void PunchPushAndPoint_TouchTheTarget()
        {
            var target = new Vector3(0.05f, 1.2f, 0.5f);
            var punch = CarryPoses.Punch(target, Shoulder, true);
            Assert.That(Vector3.Distance(target, punch.Wrist + punch.Fingers.normalized * CarryPoses.Knuckles), Is.LessThan(1e-3f));
            Assert.AreEqual(1f, punch.Curl);
            Assert.That(Vector3.Distance(target, PalmOf(CarryPoses.Push(target, Shoulder))), Is.LessThan(1e-3f));
            var point = CarryPoses.Point(target, Shoulder);
            Assert.That(Vector3.Distance(target, point.Wrist + point.Fingers.normalized * CarryPoses.Fingertips), Is.LessThan(1e-3f));
        }

        [Test]
        public void WindUp_PunchingHandIsBehindTheGuard_AndMirrors()
        {
            var set = ScriptableObject.CreateInstance<CharacterSet>();
            try
            {
                var shoulder = new Vector3(0.13f, 1.25f, 0.04f);
                var right = CarryPoses.WindUp(false, shoulder, set.CockedFist, set.GuardFist, set.WindUpLean);
                Assert.Less(right.Right.Wrist.z, right.Left.Wrist.z - 0.1f, "vuracak el geride");
                Assert.Greater(right.Right.Wrist.x, 0f, "sağ el sağda");
                Assert.Less(right.Left.Wrist.x, 0f, "sol el solda");
                Assert.AreEqual(1f, right.Right.Curl);
                Assert.Less(Vector3.Distance(shoulder, right.Right.Wrist), 0.37f, "kol yeter");

                var left = CarryPoses.WindUp(true, shoulder, set.CockedFist, set.GuardFist, set.WindUpLean);
                var mirrored = left.Right.Mirrored();
                Assert.That(Vector3.Distance(right.Left.Wrist, mirrored.Wrist), Is.LessThan(1e-4f));
                Assert.That(Vector3.Distance(right.Right.Wrist, left.Left.Mirrored().Wrist), Is.LessThan(1e-4f));
            }
            finally
            {
                Object.DestroyImmediate(set);
            }
        }
    }
}
