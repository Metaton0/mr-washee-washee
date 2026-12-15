using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Player.Tests
{
    public sealed class LookMathTests
    {
        [Test]
        public void Apply_MouseUp_LooksUpAndClampsAtLimit()
        {
            var look = LookMath.Apply(0f, 0f, new Vector2(0f, 10000f), 0.1f, 85f);
            Assert.AreEqual(-85f, look.y, 1e-4f);
        }

        [Test]
        public void Apply_MouseDown_ClampsAtLowerLimit()
        {
            var look = LookMath.Apply(0f, 0f, new Vector2(0f, -10000f), 0.1f, 85f);
            Assert.AreEqual(85f, look.y, 1e-4f);
        }

        [Test]
        public void Apply_YawWrapsInto0To360()
        {
            Assert.AreEqual(10f, LookMath.Apply(350f, 0f, new Vector2(200f, 0f), 0.1f, 85f).x, 1e-3f);
            Assert.AreEqual(350f, LookMath.Apply(10f, 0f, new Vector2(-200f, 0f), 0.1f, 85f).x, 1e-3f);
        }

        [Test]
        public void Apply_ScalesBySensitivity()
        {
            var look = LookMath.Apply(0f, 0f, new Vector2(100f, 0f), 0.12f, 85f);
            Assert.AreEqual(12f, look.x, 1e-4f);
        }

        [Test]
        public void Forward_Yaw90_PointsRight()
        {
            var f = LookMath.Forward(90f, 0f);
            Assert.AreEqual(1f, f.x, 1e-4f);
            Assert.AreEqual(0f, f.z, 1e-4f);
        }

        [Test]
        public void Forward_NegativePitch_PointsUp()
        {
            Assert.Greater(LookMath.Forward(0f, -45f).y, 0.5f);
        }
    }
}
