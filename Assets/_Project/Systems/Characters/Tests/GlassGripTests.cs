using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Characters.Tests
{
    /// <summary>Bardak elin içinden geçmez, elden ayrılmaz, kenarı dudağa gelir (#191).</summary>
    public sealed class GlassGripTests
    {
        private static readonly GlassShape Shape = new GlassShape(0.048f, 0.146f, 0.07f);

        [TestCase(0f, 0f)]
        [TestCase(-25f, 0f)]
        [TestCase(-50f, 28f)]
        [TestCase(-50f, 72f)]
        public void Hand_ThenGlass_GivesTheSameGlass(float yaw, float tilt)
        {
            var glass = GlassGrip.AtMouth(new Vector3(0f, 1.2f, 0.15f), tilt, yaw, Shape);
            var hand = GlassGrip.Hand(glass, Shape, 1f);
            var back = GlassGrip.Glass(hand.Wrist, Quaternion.LookRotation(hand.Fingers, hand.Palm), Shape);
            Assert.Less(Vector3.Distance(glass.position, back.position), 0.001f);
            Assert.Less(Quaternion.Angle(glass.rotation, back.rotation), 0.1f);
        }

        [Test]
        public void Palm_TouchesTheGlass_WithoutEnteringIt()
        {
            var glass = new Pose(new Vector3(0.34f, 0.78f, 0.36f), Quaternion.AngleAxis(-25f, Vector3.up));
            var hand = GlassGrip.Hand(glass, Shape, 1f);
            var palm = hand.Wrist + hand.Fingers.normalized * CarryPoses.PalmAlong + hand.Palm.normalized * CarryPoses.PalmSurface;
            var flat = palm - glass.position;
            flat.y = 0f;
            Assert.AreEqual(Shape.Radius, flat.magnitude, 0.001f);
            Assert.AreEqual(glass.position.y + Shape.Grip, palm.y, 0.001f);
        }

        [TestCase(0f)]
        [TestCase(28f)]
        [TestCase(72f)]
        public void AtMouth_NearRimIsOnTheLips(float tilt)
        {
            var mouth = new Vector3(0.01f, 1.2f, 0.15f);
            var glass = GlassGrip.AtMouth(mouth, tilt, 0f, Shape);
            var rim = glass.position + glass.rotation * new Vector3(0f, Shape.Height, -Shape.Radius);
            Assert.Less(Vector3.Distance(mouth, rim), 0.001f);
            Assert.Greater((glass.rotation * Vector3.up).y, 0f);
        }

        [Test]
        public void Food_TipIsInTheMouth_AndLeftHandHoldsTheLowerEnd()
        {
            var food = new GlassShape(0.027f, 0.15f, 0.042f);
            var mouth = new Vector3(0.01f, 1.15f, 0.2f);
            var hand = GlassGrip.Food(new Vector3(-0.1f, 0.87f, 0.38f), mouth, 1f, 24f, 74f, 0.12f, food);
            var held = GlassGrip.Glass(hand.Wrist, Quaternion.LookRotation(hand.Fingers, hand.Palm), food, true);
            Assert.Less(Vector3.Distance(held.position + held.rotation * Vector3.up * 0.12f, mouth), 0.002f);
            Assert.Less(hand.Wrist.x, mouth.x, "Sol el solda.");
        }

        [Test]
        public void FoodLeft_ShrinksWithEachBite_ThenANewOneComes()
        {
            float Left(float bites) => LimbMath.FoodLeft(bites * 3f, 3f, 0.4f, 4, 0.6f);
            Assert.AreEqual(1f, Left(0.1f), 1e-4f);
            Assert.Less(Left(0.5f), 1f);
            Assert.AreEqual(0.6f, Left(2.5f), 1e-4f);
            Assert.AreEqual(1f, Left(3.5f), 1e-4f);
        }

        [Test]
        public void Reach_GoesOverTheGlass_NotThroughIt()
        {
            var glass = new Pose(new Vector3(0.34f, 0.78f, 0.36f), Quaternion.AngleAxis(-25f, Vector3.up));
            var grab = GlassGrip.Hand(glass, Shape, 1f);
            var rest = new HandPose(new Vector3(0.16f, 0.815f, 0.31f), new Vector3(-0.45f, -0.12f, 0.9f), Vector3.down, 0.22f);
            for (var t = 0f; t <= 1f; t += 0.02f)
            {
                var hand = GlassGrip.Reach(rest, grab, t, 0.16f, 0.04f);
                var palm = hand.Wrist + hand.Fingers.normalized * CarryPoses.PalmAlong;
                var flat = palm - glass.position;
                var height = flat.y;
                flat.y = 0f;
                Assert.IsTrue(flat.magnitude > Shape.Radius + 0.015f || height > Shape.Height, "Avuç bardağın içinden geçti: " + t);
            }

            Assert.Less(Vector3.Distance(GlassGrip.Reach(rest, grab, 1f, 0.16f, 0.04f).Wrist, grab.Wrist), 0.0001f);
        }

        [Test]
        public void WrapAngle_PutsTheFingertipOnTheSurface()
        {
            var joint = new Vector2(0.128f, 0f);
            var center = new Vector2(CarryPoses.PalmAlong, CarryPoses.PalmSurface + Shape.Radius);
            const float length = 0.04f;
            var reach = Shape.Radius + CarryPoses.FingerRadius;
            var angle = LimbMath.WrapAngle(joint, center, length, reach, true) * Mathf.Deg2Rad;
            var tip = joint + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * length;
            Assert.AreEqual(reach, Vector2.Distance(tip, center), 0.001f);
            Assert.Greater(tip.x, center.x, "Parmak dıştan sarar.");
        }
    }
}
