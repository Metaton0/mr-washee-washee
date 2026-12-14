using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Venue.Tests
{
    public sealed class PreviewWalkerMathTests
    {
        [Test]
        public void ClampPitch_StaysInsideLimit()
        {
            Assert.AreEqual(85f, PreviewWalkerMath.ClampPitch(120f, 85f));
            Assert.AreEqual(-85f, PreviewWalkerMath.ClampPitch(-120f, 85f));
            Assert.AreEqual(10f, PreviewWalkerMath.ClampPitch(10f, 85f));
        }

        [Test]
        public void HorizontalVelocity_ForwardFollowsYaw()
        {
            var v = PreviewWalkerMath.HorizontalVelocity(Vector2.up, 90f, 2f);
            Assert.AreEqual(2f, v.x, 1e-4f);
            Assert.AreEqual(0f, v.y, 1e-4f);
            Assert.AreEqual(0f, v.z, 1e-4f);
        }

        [Test]
        public void HorizontalVelocity_DiagonalIsNotFaster()
        {
            var v = PreviewWalkerMath.HorizontalVelocity(new Vector2(1f, 1f), 0f, 3f);
            Assert.AreEqual(3f, v.magnitude, 1e-4f);
        }
    }
}
