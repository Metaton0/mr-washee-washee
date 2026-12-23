using MrWashee.Characters;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Orders.Tests
{
    /// <summary>Kurye ve hırsız koliyi iki eliyle tutar (#187): taşırken, bırakırken, kaldırırken.</summary>
    public sealed class BoxMovesTests
    {
        private const float ArmToWrist = 0.37f;
        private const float LongestStretch = 1.5f; // CharacterSet: kol en çok bu kadar uzar.
        private const float Belly = 0.18f;

        private static readonly Vector3 Shoulder = new Vector3(0.13f, 1.25f, 0.04f);
        private static readonly Vector3 Hip = new Vector3(0f, 0.95f, 0f);
        private static readonly Pose Floor = new Pose(new Vector3(0f, 0.16f, 0.6f), Quaternion.identity);
        private readonly BoxMoves _moves = new BoxMoves();

        private static Vector3 Palm(HandPose hand) =>
            hand.Wrist + hand.Fingers.normalized * CarryPoses.PalmAlong + hand.Palm.normalized * CarryPoses.PalmDepth;

        /// <summary>Omuzdan bileğe uzaklık; çömelince ve eğilince omuz da iner.</summary>
        private static float Reach(BoxPose pose)
        {
            var shoulder = Hip + Quaternion.Euler(pose.Hands.Lean, 0f, 0f) * (Shoulder - Hip) + Vector3.down * pose.Squat;
            return Vector3.Distance(shoulder, pose.Hands.Right.Wrist);
        }

        /// <summary>İki avuç da kolinin karşılıklı iki yanında.</summary>
        private void AssertHeld(BoxPose pose)
        {
            var half = _moves.Size * 0.5f;
            var toBox = Quaternion.Inverse(pose.Box.rotation);
            var right = toBox * (Palm(pose.Hands.Right) - pose.Box.position);
            var left = toBox * (Palm(pose.Hands.Left) - pose.Box.position);
            var onLongSides = Mathf.Abs(Mathf.Abs(right.x) - half.x) < 1e-3f && Mathf.Abs(right.x + left.x) < 1e-3f;
            var onShortSides = Mathf.Abs(Mathf.Abs(right.z) - half.z) < 1e-3f && Mathf.Abs(right.z + left.z) < 1e-3f;
            Assert.IsTrue(onLongSides || onShortSides, $"avuçlar kolide değil: sağ {right}, sol {left}");
            Assert.That(right.y, Is.InRange(-half.y, half.y));
            Assert.Greater(Palm(pose.Hands.Right).x, Palm(pose.Hands.Left).x, "sağ el sağda");
        }

        [Test]
        public void Carry_BoxIsInFrontOfTheBelly_InBothHands()
        {
            var pose = _moves.Pose(BoxAct.Carry, 3f, Floor, 0, Shoulder);
            AssertHeld(pose);
            Assert.Greater(pose.Box.position.z - _moves.Size.z * 0.5f, Belly, "karnın içine girmez");
            Assert.Less(Reach(pose), ArmToWrist * 1.2f, "kol yeter");
            Assert.AreEqual(0f, pose.Squat);
        }

        [TestCase(BoxAct.PutDown)]
        [TestCase(BoxAct.PickUp)]
        public void Box_NeverJumps_AndHandsStayOnIt(BoxAct act)
        {
            var seconds = _moves.SecondsOf(act);
            var last = _moves.Pose(act, 0f, Floor, 0, Shoulder).Box.position;
            const float step = 0.02f;
            for (var t = 0f; t <= seconds + step; t += step)
            {
                var pose = _moves.Pose(act, t, Floor, 0, Shoulder);
                AssertHeld(pose);
                Assert.Less(Vector3.Distance(last, pose.Box.position), 0.09f, "sıçramaz");
                last = pose.Box.position;
            }
        }

        [TestCase(20f)]
        [TestCase(-40f)]
        [TestCase(75f)]
        [TestCase(180f)]
        [TestCase(-100f)]
        public void PickUp_OfATurnedBox_HandsFollowItsSides_AndItIsStraightWhenCarried(float yaw)
        {
            var ground = new Pose(Floor.position, Quaternion.Euler(0f, yaw, 0f));
            var turned = 0f;
            var last = ground.rotation;
            for (var t = 0f; t <= _moves.SecondsOf(BoxAct.PickUp) + 0.02f; t += 0.02f)
            {
                var pose = _moves.Pose(BoxAct.PickUp, t, ground, BoxMoves.QuartersOf(ground.rotation), Shoulder);
                AssertHeld(pose);
                turned += Quaternion.Angle(last, pose.Box.rotation);
                last = pose.Box.rotation;
            }

            Assert.Less(turned, 46f, "koli elde fazla dönmez");
            Assert.AreEqual(0f, Mathf.DeltaAngle(0f, last.eulerAngles.y * 4f) / 4f, 0.1f, "kişiye göre düz");
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(-2)]
        public void Carry_BoxStaysStillInTheHands_WhenTheCarrierTurns(int quarters)
        {
            var first = _moves.Pose(BoxAct.Carry, 0f, Floor, quarters, Shoulder);
            for (var yaw = 0f; yaw < 360f; yaw += 30f)
            {
                // Kolinin alındığı yer, dönen kişiye göre döner; eldeki koli dönmez.
                var pose = _moves.Pose(BoxAct.Carry, 1f, new Pose(Floor.position, Quaternion.Euler(0f, yaw, 0f)), quarters, Shoulder);
                AssertHeld(pose);
                Assert.Less(Quaternion.Angle(first.Box.rotation, pose.Box.rotation), 0.01f);
            }
        }

        [Test]
        public void Fall_FromTheHands_EndsWhereTheBoxLies()
        {
            var from = new Pose(new Vector3(1f, 1f, 2f), Quaternion.Euler(0f, 30f, 0f));
            var ground = new Pose(new Vector3(1.1f, 0.2f, 2f), Quaternion.Euler(0f, 40f, 0f));
            var last = from.position.y;
            for (var t = 0f; t < 1f; t += 0.02f)
            {
                var pose = BoxMoves.Fall(from, ground, t, 9.81f);
                Assert.LessOrEqual(pose.position.y, last + 1e-4f, "yukarı çıkmaz");
                Assert.GreaterOrEqual(pose.position.y, ground.position.y, "zemine batmaz");
                Assert.Less(last - pose.position.y, 0.1f, "sıçramaz");
                last = pose.position.y;
            }

            Assert.AreEqual(ground, BoxMoves.Fall(from, ground, 1f, 9.81f));
            Assert.AreEqual(ground, BoxMoves.Fall(ground, ground, 0f, 9.81f), "zaten yerde");
        }

        [Test]
        public void PutDown_EndsOnTheFloor_WithinReach()
        {
            var end = _moves.Pose(BoxAct.PutDown, _moves.SecondsOf(BoxAct.PutDown), Floor, 0, Shoulder);
            Assert.That(Vector3.Distance(Floor.position, end.Box.position), Is.LessThan(1e-3f));
            Assert.Greater(end.Squat, 0.3f);
            Assert.Less(Reach(end), ArmToWrist * LongestStretch, "kol yere yetişir");
        }

        [Test]
        public void PickUp_BoxWaitsForTheHands_ThenComesUp()
        {
            var seconds = _moves.SecondsOf(BoxAct.PickUp);
            var early = _moves.Pose(BoxAct.PickUp, seconds * 0.3f, Floor, 0, Shoulder);
            Assert.That(Vector3.Distance(Floor.position, early.Box.position), Is.LessThan(1e-3f), "eller varmadan kalkmaz");
            var grabbed = _moves.Pose(BoxAct.PickUp, seconds * 0.4f, Floor, 0, Shoulder);
            Assert.Less(Reach(grabbed), ArmToWrist * LongestStretch, "kaldırırken el kolide");
            var end = _moves.Pose(BoxAct.PickUp, seconds, Floor, 0, Shoulder);
            var carry = _moves.Pose(BoxAct.Carry, 0f, Floor, 0, Shoulder);
            Assert.That(Vector3.Distance(carry.Box.position, end.Box.position), Is.LessThan(1e-3f));
            Assert.AreEqual(0f, end.Squat, 1e-3f);
        }

        [Test]
        public void PickUp_FromAShelf_DoesNotSquat()
        {
            var shelf = new Pose(new Vector3(0f, 1.1f, 0.6f), Quaternion.identity);
            for (var t = 0f; t < _moves.SecondsOf(BoxAct.PickUp); t += 0.05f)
            {
                Assert.AreEqual(0f, _moves.Pose(BoxAct.PickUp, t, shelf, 0, Shoulder).Squat, 1e-3f);
            }
        }
    }
}
