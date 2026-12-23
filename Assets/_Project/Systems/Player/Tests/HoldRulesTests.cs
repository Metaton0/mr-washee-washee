using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Player.Tests
{
    /// <summary>Tutulan eşya ellerin değdiği yerde durur (#186).</summary>
    public sealed class HoldRulesTests
    {
        private static readonly Vector3 Eye = new Vector3(2f, 1.65f, 3f);
        private static readonly Bounds Box = new Bounds(Vector3.zero, new Vector3(0.6f, 0.4f, 0.45f));
        private static readonly Bounds Chair = new Bounds(new Vector3(0f, 0.4625f, 0f), new Vector3(0.45f, 0.925f, 0.45f));
        private static readonly Bounds Bat = new Bounds(Vector3.zero, new Vector3(0.08f, 0.08f, 0.8f));
        private static readonly Bounds Bottle = new Bounds(new Vector3(0f, 0.12f, 0f), new Vector3(0.08f, 0.24f, 0.08f));
        private HoldSettings _settings;

        [SetUp]
        public void SetUp()
        {
            var config = ScriptableObject.CreateInstance<PlayerConfig>();
            _settings = config.Hold;
            Object.DestroyImmediate(config);
        }

        private HoldShape Auto(Bounds bounds) => HoldRules.Resolve(HoldStyle.Auto, bounds, Vector3.zero, Vector3.zero, _settings.OneHandSize);

        private static void Near(Vector3 expected, Vector3 actual, float tolerance = 1e-3f) =>
            Assert.That(Vector3.Distance(expected, actual), Is.LessThan(tolerance), expected.ToString("F3") + " yerine " + actual.ToString("F3"));

        [Test]
        public void Auto_ThinThingsInOneHand_BigThingsInTwo()
        {
            Assert.AreEqual(HoldStyle.OneHand, Auto(Bottle).Style);
            Assert.AreEqual(HoldStyle.OneHand, Auto(Bat).Style);
            Assert.AreEqual(HoldStyle.TwoHands, Auto(Chair).Style);
            Assert.AreEqual(HoldStyle.TwoHands, Auto(Box).Style);
            Near(Vector3.forward, Auto(Bat).Tip);
            Near(Bottle.center, Auto(Bottle).GripPoint);
        }

        [Test]
        public void TwoHands_BoxAndChair_SitJustInFrontOfTheEyes_WhateverTheirPivot()
        {
            foreach (var bounds in new[] { Box, Chair })
            {
                var pose = HoldRules.ItemPose(Auto(bounds), Eye, 0f, 0f, _settings);
                var center = pose.position + bounds.center - Eye;
                Assert.AreEqual(0f, center.x, 1e-3f);
                Assert.AreEqual(_settings.Near, center.z - bounds.extents.z, 1e-3f, "yakın yüz");
                Assert.AreEqual(-_settings.TopBelowEye, center.y + bounds.extents.y, 1e-3f, "üst kenar");
            }
        }

        [Test]
        public void TwoHands_TurnsWithThePlayer()
        {
            var pose = HoldRules.ItemPose(Auto(Box), Eye, 90f, 0f, _settings);
            Near(Vector3.right, pose.rotation * Vector3.forward);
            Assert.Greater(pose.position.x - Eye.x, _settings.Near);
            Assert.AreEqual(Eye.z, pose.position.z, 1e-3f);
        }

        [Test]
        public void TwoHands_LookingStraightDown_KeepsTheItemOutOfTheView()
        {
            var limit = HoldRules.ItemPose(Auto(Box), Eye, 0f, _settings.PitchLimit.y, _settings);
            var down = HoldRules.ItemPose(Auto(Box), Eye, 0f, 85f, _settings);
            Near(limit.position, down.position);
        }

        [Test]
        public void TwoHands_GripsAreOnTheSides_AndWithinReach()
        {
            foreach (var bounds in new[] { Box, Chair })
            {
                var shape = Auto(bounds);
                var pose = HoldRules.ItemPose(shape, Eye, 30f, 10f, _settings);
                foreach (var right in new[] { true, false })
                {
                    Assert.IsTrue(HoldRules.TryGetGrip(shape, right, _settings, out var grip));
                    Assert.AreEqual((right ? 1f : -1f) * bounds.extents.x, grip.Point.x - bounds.center.x, 1e-3f);
                    Assert.That(grip.Point.y, Is.InRange(bounds.min.y, bounds.max.y));
                    Assert.That(grip.Point.z, Is.InRange(bounds.min.z, bounds.max.z));
                    // Kol uzunluğu ~0,75 m: eller eşyaya yetişir.
                    Assert.Less(Vector3.Distance(Eye, grip.At(pose).Point), 0.85f);
                }
            }
        }

        [Test]
        public void OneHand_HandleIsInTheRightHand_TipPointsUp_LeftHandIsFree()
        {
            var shape = new HoldShape(HoldStyle.OneHand, Bat, new Vector3(0f, 0f, 0.3f), Vector3.back);
            var pose = HoldRules.ItemPose(shape, Eye, 40f, -20f, _settings);
            var view = Quaternion.Euler(-20f, 40f, 0f);
            Near(Eye + view * _settings.OneHandPoint, pose.position + pose.rotation * shape.GripPoint);
            Assert.Greater(Vector3.Dot(pose.rotation * Vector3.back, view * Vector3.up), 0.6f, "uç yukarı");
            Assert.IsTrue(HoldRules.TryGetGrip(shape, true, _settings, out _));
            Assert.IsFalse(HoldRules.TryGetGrip(shape, false, _settings, out _));
        }

        [Test]
        public void LookingFarUpOrDown_ItemStaysInFrontOfTheBody_WithinTheCharactersReach()
        {
            // Karakterin omzu (göze göre) ve esneyen koluyla avucunun yettiği yer: öteki oyuncular da elini eşyada görür.
            var shoulder = new Vector3(0.14f, -0.41f, 0.06f);
            const float reach = 0.66f;
            var bat = new HoldShape(HoldStyle.OneHand, Bat, new Vector3(0f, 0f, 0.3f), Vector3.back);
            var collar = new HoldShape(HoldStyle.Collar, new Bounds(Vector3.zero, Vector3.one), new Vector3(0f, 0.36f, 0.09f), Vector3.up);
            foreach (var shape in new[] { bat, Auto(Bottle), Auto(Box), Auto(Chair), collar })
            {
                for (var pitch = -85f; pitch <= 85f; pitch += 10f)
                {
                    var pose = HoldRules.ItemPose(shape, Vector3.zero, 0f, pitch, _settings);
                    HoldRules.TryGetGrip(shape, true, _settings, out var grip);
                    var point = grip.At(pose).Point;
                    Assert.Greater(point.z, 0.05f, shape.Style + " " + pitch + " derecede gövdenin arkasında");
                    Assert.Less(Vector3.Distance(shoulder, point), reach, shape.Style + " " + pitch + " derecede kol yetmiyor");
                }
            }
        }

        [Test]
        public void OneHand_SwingMovesTheItemButTheHandleStaysInTheHand()
        {
            var shape = new HoldShape(HoldStyle.OneHand, Bat, new Vector3(0f, 0f, 0.3f), Vector3.back);
            var swing = new Pose(new Vector3(-0.2f, 0f, 0.2f), Quaternion.Euler(90f, 0f, 0f));
            var pose = HoldRules.ItemPose(shape, Eye, 0f, 0f, _settings, swing);
            Near(Eye + _settings.OneHandPoint + swing.position, pose.position + pose.rotation * shape.GripPoint);
            Assert.Greater(Vector3.Dot(pose.rotation * Vector3.back, Vector3.forward), 0.6f, "uç öne");
        }

        [Test]
        public void Collar_FacesTheHolder_HangsUpright_CollarInTheHands()
        {
            var collar = new Vector3(0f, 0.42f, 0.1f);
            var shape = new HoldShape(HoldStyle.Collar, new Bounds(Vector3.zero, Vector3.one), collar, Vector3.up);
            var pose = HoldRules.ItemPose(shape, Eye, 0f, 25f, _settings);
            Near(Vector3.back, pose.rotation * Vector3.forward);
            Near(Vector3.up, pose.rotation * Vector3.up);
            Assert.Less(Vector3.Distance(Eye, pose.position + pose.rotation * collar), 0.8f);
            HoldRules.TryGetGrip(shape, true, _settings, out var right);
            HoldRules.TryGetGrip(shape, false, _settings, out var left);
            Assert.Greater(right.At(pose).Point.x, left.At(pose).Point.x, "sağ el sağda");
        }

        [Test]
        public void Wrist_PalmTouchesTheGrip_FacesInward_ThumbUp()
        {
            var palm = new Vector3(0f, -0.08f, 0.2f);
            foreach (var right in new[] { true, false })
            {
                var side = right ? 1f : -1f;
                var grip = new HandGrip(new Vector3(0.3f * side, -0.3f, 0.5f), Vector3.up);
                var wrist = HoldRules.Wrist(grip, right, new Vector3(0.3f * side, -0.35f, -0.1f), palm);
                Near(grip.Point, wrist.position + wrist.rotation * new Vector3(palm.x * side, palm.y, palm.z));
                Assert.Greater(Vector3.Dot(wrist.rotation * Vector3.down, Vector3.left * side), 0.9f, "avuç içeri");
                Assert.Greater(Vector3.Dot(wrist.rotation * Vector3.left * side, Vector3.up), 0.9f, "başparmak yukarı");
                Assert.Greater(Vector3.Dot(wrist.rotation * Vector3.forward, Vector3.forward), 0.9f, "parmaklar öne");
            }
        }

        [Test]
        public void Pull_StartsWhereTheItemIs_EndsInTheHands()
        {
            var from = new Pose(new Vector3(0f, 0f, 2f), Quaternion.Euler(0f, 90f, 0f));
            var to = new Pose(new Vector3(0f, 1f, 0.5f), Quaternion.identity);
            Near(from.position, HoldRules.Pull(from, to, 0f, 0.2f).position);
            Near(to.position, HoldRules.Pull(from, to, 0.2f, 0.2f).position);
            Near(to.position, HoldRules.Pull(from, to, 0f, 0f).position);
            var middle = HoldRules.Pull(from, to, 0.1f, 0.2f).position;
            Assert.That(middle.z, Is.InRange(0.6f, 1.9f));
        }
    }
}
