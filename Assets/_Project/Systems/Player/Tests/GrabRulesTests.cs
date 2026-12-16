using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Player.Tests
{
    public sealed class GrabRulesTests
    {
        private static GrabSettings Settings(float minTime = 0.5f, float returnTime = 4f, float restSpeed = 0.2f)
        {
            return new GrabSettings(2.2f, 1.2f, 1.5f, 40f, 12f, 5f, 0.35f, 0.25f, minTime, returnTime, restSpeed);
        }

        [Test]
        public void CanGrab_LightAndFree_True()
        {
            Assert.IsTrue(GrabRules.CanGrab(5f, 40f, false));
        }

        [Test]
        public void CanGrab_HeldByOther_False()
        {
            Assert.IsFalse(GrabRules.CanGrab(5f, 40f, true));
        }

        [Test]
        public void CanGrab_TooHeavy_False()
        {
            Assert.IsFalse(GrabRules.CanGrab(41f, 40f, false));
            Assert.IsTrue(GrabRules.CanGrab(40f, 40f, false));
        }

        [Test]
        public void CanGrab_NoMass_False()
        {
            Assert.IsFalse(GrabRules.CanGrab(0f, 40f, false));
        }

        [Test]
        public void HoldPoint_InFrontOfEyeAlongLook()
        {
            var point = GrabRules.HoldPoint(new Vector3(0f, 1.65f, 0f), new Vector3(0f, 0f, 5f), 1.2f);
            Assert.That(Vector3.Distance(point, new Vector3(0f, 1.65f, 1.2f)), Is.LessThan(1e-5f));
        }

        [Test]
        public void HoldPoint_ZeroLook_FallsBackToForward()
        {
            var point = GrabRules.HoldPoint(Vector3.zero, Vector3.zero, 1f);
            Assert.That(Vector3.Distance(point, Vector3.forward), Is.LessThan(1e-5f));
        }

        [Test]
        public void ShouldDrop_OnlyBeyondBreakDistance()
        {
            Assert.IsFalse(GrabRules.ShouldDrop(1.5f, 1.5f));
            Assert.IsTrue(GrabRules.ShouldDrop(1.51f, 1.5f));
        }

        [Test]
        public void ShouldReturnOwnership_TooEarly_FalseEvenIfResting()
        {
            Assert.IsFalse(GrabRules.ShouldReturnOwnership(0.2f, 0f, Settings()));
        }

        [Test]
        public void ShouldReturnOwnership_RestingAfterMinTime_True()
        {
            Assert.IsTrue(GrabRules.ShouldReturnOwnership(0.6f, 0.1f, Settings()));
        }

        [Test]
        public void ShouldReturnOwnership_StillMovingBeforeTimeout_False()
        {
            Assert.IsFalse(GrabRules.ShouldReturnOwnership(2f, 3f, Settings()));
        }

        [Test]
        public void ShouldRestoreHolderCollision_WhileHeld_Never()
        {
            Assert.IsFalse(GrabRules.ShouldRestoreHolderCollision(true, 10f, true, 1.5f));
        }

        [Test]
        public void ShouldRestoreHolderCollision_ReleasedButOverlapping_WaitsForTimeout()
        {
            Assert.IsFalse(GrabRules.ShouldRestoreHolderCollision(false, 0.5f, false, 1.5f));
            Assert.IsTrue(GrabRules.ShouldRestoreHolderCollision(false, 1.5f, false, 1.5f));
        }

        [Test]
        public void ShouldRestoreHolderCollision_ReleasedAndSeparated_True()
        {
            Assert.IsTrue(GrabRules.ShouldRestoreHolderCollision(false, 0f, true, 1.5f));
        }

        [Test]
        public void ShouldReturnOwnership_Timeout_TrueEvenIfMoving()
        {
            Assert.IsTrue(GrabRules.ShouldReturnOwnership(4f, 10f, Settings()));
        }
    }
}
