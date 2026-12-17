using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Player.Tests
{
    public sealed class PlayerMotorTests
    {
        private const float Dt = 0.02f;
        private static readonly MotorSettings Settings = new MotorSettings(
            walkSpeed: 3f, runSpeed: 6f, crouchSpeed: 1.5f, jumpSpeed: 5f, gravity: -20f, maxFallSpeed: 30f);

        private static MotorInput Input(Vector2 move, bool run = false, bool crouch = false, bool jump = false, float yaw = 0f) =>
            new MotorInput(move, run, crouch, jump, yaw);

        private static Vector3 Horizontal(Vector3 v) => new Vector3(v.x, 0f, v.z);

        [Test]
        public void Step_WalkForward_MovesAtWalkSpeed()
        {
            var motor = new PlayerMotor();
            var d = motor.Step(Input(Vector2.up), Settings, grounded: true, canStand: true, Dt);
            Assert.AreEqual(3f * Dt, d.z, 1e-5f);
        }

        [Test]
        public void Knockback_PushesHorizontally_ThenDecaysToZero()
        {
            var motor = new PlayerMotor();
            motor.AddKnockback(new Vector3(7f, 5f, 0f));
            Assert.AreEqual(0f, motor.Knockback.y, "itme yalnızca yatay");

            var d = motor.Step(Input(Vector2.zero), Settings, true, true, Dt);
            Assert.AreEqual(7f * Dt, d.x, 1e-5f);

            for (var i = 0; i < 50; i++)
            {
                motor.Step(Input(Vector2.zero), Settings, true, true, Dt);
            }

            Assert.AreEqual(Vector3.zero, motor.Knockback);
        }

        [Test]
        public void Step_Diagonal_IsNotFaster()
        {
            var motor = new PlayerMotor();
            var d = motor.Step(Input(new Vector2(1f, 1f)), Settings, true, true, Dt);
            Assert.AreEqual(3f * Dt, Horizontal(d).magnitude, 1e-5f);
        }

        [Test]
        public void Step_Run_UsesRunSpeed()
        {
            var motor = new PlayerMotor();
            var d = motor.Step(Input(Vector2.up, run: true), Settings, true, true, Dt);
            Assert.AreEqual(6f * Dt, d.z, 1e-5f);
        }

        [Test]
        public void Step_Crouched_UsesCrouchSpeedEvenWhenRunning()
        {
            var motor = new PlayerMotor();
            var d = motor.Step(Input(Vector2.up, run: true, crouch: true), Settings, true, true, Dt);
            Assert.IsTrue(motor.IsCrouched);
            Assert.AreEqual(1.5f * Dt, d.z, 1e-5f);
        }

        [Test]
        public void Step_ForwardFollowsYaw()
        {
            var motor = new PlayerMotor();
            var d = motor.Step(Input(Vector2.up, yaw: 90f), Settings, true, true, Dt);
            Assert.AreEqual(3f * Dt, d.x, 1e-5f);
            Assert.AreEqual(0f, d.z, 1e-5f);
        }

        [Test]
        public void Step_JumpOnGround_SetsJumpSpeed()
        {
            var motor = new PlayerMotor();
            motor.Step(Input(Vector2.zero, jump: true), Settings, true, true, Dt);
            Assert.AreEqual(5f, motor.VerticalVelocity, 1e-5f);
        }

        [Test]
        public void Step_JumpInAir_DoesNothing()
        {
            var motor = new PlayerMotor { VerticalVelocity = -2f };
            motor.Step(Input(Vector2.zero, jump: true), Settings, grounded: false, canStand: true, Dt);
            Assert.AreEqual(-2f + -20f * Dt, motor.VerticalVelocity, 1e-5f);
        }

        [Test]
        public void Step_JumpWhileCrouched_DoesNotJump()
        {
            var motor = new PlayerMotor();
            motor.Step(Input(Vector2.zero, crouch: true, jump: true), Settings, true, true, Dt);
            Assert.AreEqual(PlayerMotor.GroundStickSpeed, motor.VerticalVelocity, 1e-5f);
        }

        [Test]
        public void Step_Falling_IsCappedAtMaxFallSpeed()
        {
            var motor = new PlayerMotor();
            for (var i = 0; i < 1000; i++)
            {
                motor.Step(Input(Vector2.zero), Settings, grounded: false, canStand: true, Dt);
            }

            Assert.AreEqual(-30f, motor.VerticalVelocity, 1e-5f);
        }

        [Test]
        public void Step_Grounded_KeepsSmallDownwardStick()
        {
            var motor = new PlayerMotor { VerticalVelocity = -15f };
            var d = motor.Step(Input(Vector2.zero), Settings, grounded: true, canStand: true, Dt);
            Assert.AreEqual(PlayerMotor.GroundStickSpeed * Dt, d.y, 1e-5f);
        }

        [Test]
        public void UpdateCrouch_ReleasedUnderCeiling_StaysCrouched()
        {
            var motor = new PlayerMotor { IsCrouched = true };
            motor.UpdateCrouch(crouchHeld: false, canStand: false);
            Assert.IsTrue(motor.IsCrouched);

            motor.UpdateCrouch(crouchHeld: false, canStand: true);
            Assert.IsFalse(motor.IsCrouched);
        }

        [Test]
        public void Step_SameInputAndState_GivesSameResult()
        {
            // Tahmin (prediction) için: istemci ve host aynı girdiyle aynı sonucu bulmalı.
            var a = new PlayerMotor { VerticalVelocity = 1.5f };
            var b = new PlayerMotor { VerticalVelocity = 1.5f };
            var input = Input(new Vector2(0.3f, 0.8f), run: true, yaw: 37f);

            Assert.AreEqual(a.Step(input, Settings, false, true, Dt), b.Step(input, Settings, false, true, Dt));
        }
    }
}
