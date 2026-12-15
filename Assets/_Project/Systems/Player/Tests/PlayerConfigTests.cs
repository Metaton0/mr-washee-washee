using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Player.Tests
{
    public sealed class PlayerConfigTests
    {
        private PlayerConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<PlayerConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void Defaults_SpeedsAreOrdered()
        {
            var motor = _config.Motor;
            Assert.Greater(motor.RunSpeed, motor.WalkSpeed);
            Assert.Greater(motor.WalkSpeed, motor.CrouchSpeed);
            Assert.Greater(motor.CrouchSpeed, 0f);
            Assert.Less(motor.Gravity, 0f);
        }

        [Test]
        public void Defaults_EyesAreInsideTheCapsule()
        {
            Assert.Less(_config.CrouchHeight, _config.StandingHeight);
            Assert.Less(_config.StandingEyeHeight, _config.StandingHeight);
            Assert.Less(_config.CrouchEyeHeight, _config.CrouchHeight);
        }

        [Test]
        public void Defaults_FitVenueDoor()
        {
            // Venue README: kapı 2,3 m; oyuncu kapsülü 1,8 m kabul edildi.
            Assert.LessOrEqual(_config.StandingHeight, 1.8f);
        }

        [Test]
        public void Defaults_InteractionAndFistsArePositive()
        {
            Assert.Greater(_config.InteractRange, 0f);
            Assert.GreaterOrEqual(_config.HostReachTolerance, 0f);
            Assert.Greater(_config.Fists.LungeDuration, 0f);
            Assert.GreaterOrEqual(_config.Fists.ChargedLungeMultiplier, 1f);
        }

        [Test]
        public void Defaults_GrabIsConsistent()
        {
            var grab = _config.Grab;
            Assert.Greater(grab.GrabRange, 0f);
            Assert.Greater(grab.MaxMass, 0f);
            Assert.Greater(grab.ThrowSpeed, 0f);
            Assert.Greater(grab.BreakDistance, 0f);
            Assert.LessOrEqual(grab.OwnershipMinTime, grab.OwnershipReturnTime);
            Assert.That(grab.ThrowMinSpeedFraction, Is.InRange(0f, 1f));
        }
    }
}
