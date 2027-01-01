using MrWashee.Shared;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Player.Tests
{
    /// <summary>Makine tamirinde İngiliz anahtarı (#218).</summary>
    public sealed class WrenchTurnTests
    {
        private static readonly ToolSettings Settings = new ToolSettings
        {
            Grip = 0.23f, StrokeSeconds = 1f, PullShare = 0.6f, Angles = new Vector2(60f, 140f), Lift = 0.02f, MaxDistance = 2f, MaxTurn = 75f
        };

        [Test]
        public void Turns_ThenLiftsOffTheBolt_AndGoesBack()
        {
            Assert.AreEqual(60f, WrenchTurn.Angle(0f, Settings, out var lift), 1e-3f);
            Assert.AreEqual(0f, lift);
            Assert.Greater(WrenchTurn.Angle(0.4f, Settings, out lift), 90f);
            Assert.AreEqual(0f, lift, "Çekerken vidada kalır.");
            Assert.AreEqual(140f, WrenchTurn.Angle(0.6f, Settings, out _), 0.1f);
            WrenchTurn.Angle(0.8f, Settings, out lift);
            Assert.AreEqual(1f, lift, 0.01f);
            Assert.AreEqual(60f, WrenchTurn.Angle(1f, Settings, out _), 0.1f);
        }

        [Test]
        public void JawStaysOnTheBolt_AndTheHandleGoesClockwiseForThePlayer()
        {
            // Oyuncu +z'ye, makineye bakıyor; yüzeyin yönü ona doğru (-z).
            var bolt = new Vector3(1f, 0.7f, 2f);
            var start = WrenchTurn.Place(bolt, Vector3.back, Vector3.up, 0f, Settings);
            var end = WrenchTurn.Place(bolt, Vector3.back, Vector3.up, 0.5999f, Settings);
            Assert.Less((start.position - bolt).magnitude, 1e-4f);
            Assert.Less((end.position - bolt).magnitude, 1e-3f);
            var from = start.rotation * Vector3.up;
            var to = end.rotation * Vector3.up;
            Assert.Greater(from.x, 0f, "Sap sağda başlar.");
            Assert.Greater(from.y, 0f, "Yukarıdan başlar.");
            Assert.Greater(to.x, 0f);
            Assert.Less(to.y, 0f, "Aşağı çekilir.");
            Assert.AreEqual(0f, to.z, 1e-3f, "Yüzeye paralel döner.");
        }

        [Test]
        public void HandHoldsTheHandle_ThumbTowardTheJaw()
        {
            var wrench = WrenchTurn.Place(Vector3.zero, Vector3.back, Vector3.up, 0f, Settings);
            var grip = WrenchTurn.Grip(wrench, 2f, Settings);
            Assert.AreEqual(0.46f, grip.Point.magnitude, 1e-3f);
            Assert.Less(Vector3.Dot(grip.Thumb, grip.Point), 0f);
        }

        [Test]
        public void HandLeaves_WhenThePlayerWalksAwayOrTurns()
        {
            var bolt = new Vector3(0f, 0.7f, 1f);
            Assert.IsTrue(WrenchTurn.IsAtWork(Vector3.zero, Vector3.forward, bolt, Settings));
            Assert.IsFalse(WrenchTurn.IsAtWork(Vector3.zero, Vector3.back, bolt, Settings));
            Assert.IsFalse(WrenchTurn.IsAtWork(new Vector3(0f, 0f, -1.5f), Vector3.forward, bolt, Settings));
        }

        [Test]
        public void FarBolt_ComesWithinReach_OnTheSameLine()
        {
            var far = new Vector3(0.1f, -0.4f, 1.5f);
            var near = WrenchTurn.WithinReach(far, Vector3.forward, 0.6f, 45f);
            Assert.AreEqual(0.6f, near.magnitude, 1e-3f);
            Assert.Less(Vector3.Angle(far, near), 0.5f);
            Assert.AreEqual(15f, Vector3.Angle(Vector3.forward, WithinSmallAngle()), 0.5f, "Ekranın dışına çıkmaz.");
        }

        private static Vector3 WithinSmallAngle() => WrenchTurn.WithinReach(new Vector3(1f, 0f, 1f), Vector3.forward, 0.6f, 15f);

        [Test]
        public void HandWork_GivesTheNearestJobOfThatPlayer()
        {
            object first = new object(), second = new object();
            try
            {
                HandWork.Begin(first, 901, new HandJob(HandWork.Wrench, new Vector3(5f, 0f, 0f), Vector3.back));
                HandWork.Begin(second, 901, new HandJob(HandWork.Wrench, new Vector3(1f, 0f, 0f), Vector3.back));
                Assert.IsTrue(HandWork.TryGetNearest(901, Vector3.zero, out var job));
                Assert.AreEqual(1f, job.Point.x);
                HandWork.End(second);
                Assert.IsTrue(HandWork.TryGetNearest(901, Vector3.zero, out job));
                Assert.AreEqual(5f, job.Point.x);
                Assert.IsFalse(HandWork.TryGetNearest(902, Vector3.zero, out _));
            }
            finally
            {
                HandWork.End(first);
                HandWork.End(second);
            }
        }
    }
}
