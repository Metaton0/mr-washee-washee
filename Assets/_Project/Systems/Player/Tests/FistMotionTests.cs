using NUnit.Framework;

namespace MrWashee.Player.Tests
{
    public sealed class FistMotionTests
    {
        private static readonly FistSettings Settings = new FistSettings(
            lungeDistance: 0.4f, lungeDuration: 0.2f, chargeDuration: 0.8f, chargePullback: 0.1f, chargedLungeMultiplier: 2f);

        [Test]
        public void QuickTap_LungesRightFistForward_ThenReturns()
        {
            var fists = new FistMotion();
            fists.BeginCharge();
            Assert.AreEqual(0f, fists.Release(Settings), 1e-5f);

            fists.Tick(Settings, 0.1f); // yarı yol: en ileri nokta
            Assert.AreEqual(0.4f, fists.ForwardOffset(true, Settings), 1e-4f);
            Assert.AreEqual(0f, fists.ForwardOffset(false, Settings));

            fists.Tick(Settings, 0.15f);
            Assert.IsFalse(fists.IsLunging);
            Assert.AreEqual(0f, fists.ForwardOffset(true, Settings));
        }

        [Test]
        public void Punches_AlternateBetweenFists()
        {
            var fists = new FistMotion();
            Assert.IsTrue(fists.RightActive);

            fists.BeginCharge();
            fists.Release(Settings);
            fists.Tick(Settings, 0.3f);

            Assert.IsFalse(fists.RightActive);
        }

        [Test]
        public void Holding_PullsFistBack_AndFullChargeLungesFurther()
        {
            var fists = new FistMotion();
            fists.BeginCharge();
            fists.Tick(Settings, 0.4f);
            Assert.AreEqual(0.5f, fists.Charge01, 1e-4f);
            Assert.AreEqual(-0.05f, fists.ForwardOffset(true, Settings), 1e-4f);

            fists.Tick(Settings, 1f);
            Assert.AreEqual(1f, fists.Charge01, 1e-4f);
            Assert.AreEqual(1f, fists.Release(Settings), 1e-4f);

            fists.Tick(Settings, 0.1f);
            Assert.AreEqual(0.8f, fists.ForwardOffset(true, Settings), 1e-4f);
        }

        [Test]
        public void BeginCharge_WhileLunging_IsIgnored()
        {
            var fists = new FistMotion();
            fists.BeginCharge();
            fists.Release(Settings);

            Assert.IsFalse(fists.BeginCharge());
            Assert.IsFalse(fists.IsCharging);
        }

        [Test]
        public void StopOnContact_WaitsAtTheFarthestPoint()
        {
            var fists = new FistMotion();
            fists.BeginCharge();
            fists.Release(Settings);
            fists.StopOnContact(0.06f);
            fists.Tick(Settings, 0.05f);
            Assert.Less(fists.Extension(true, Settings), 0.9f, "değmeden durmaz");
            fists.Tick(Settings, 0.05f);
            Assert.AreEqual(1f, fists.Extension(true, Settings), 1e-3f);
            fists.Tick(Settings, 0.03f);
            fists.Tick(Settings, 0.03f);
            Assert.AreEqual(1f, fists.Extension(true, Settings), 1e-3f, "değince bekler");
            fists.Tick(Settings, 0.05f);
            Assert.Less(fists.Extension(true, Settings), 0.9f, "sonra döner");
        }

        [Test]
        public void StopCharge_KeepsTheChargeOfTheTap()
        {
            var fists = new FistMotion();
            fists.BeginCharge();
            fists.StopCharge();
            fists.Tick(Settings, 0.4f);
            Assert.AreEqual(0f, fists.Release(Settings), 1e-5f);
        }

        [Test]
        public void Shove_MovesBothHands_ThenReturns()
        {
            var fists = new FistMotion();
            fists.BeginShove();
            fists.Tick(Settings, Settings.ShoveDuration * 0.5f);
            Assert.AreEqual(1f, fists.Extension(true, Settings), 1e-3f);
            Assert.AreEqual(1f, fists.Extension(false, Settings), 1e-3f);
            fists.Tick(Settings, Settings.ShoveDuration * 0.6f);
            Assert.IsFalse(fists.IsShoving);
            Assert.AreEqual(0f, fists.Extension(true, Settings));
        }

        [Test]
        public void Release_WithoutCharge_ReturnsMinusOne()
        {
            Assert.AreEqual(-1f, new FistMotion().Release(Settings));
        }
    }
}
