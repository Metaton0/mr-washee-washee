using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Characters.Tests
{
    /// <summary>Kısa el hareketi ve kol yetmeyince gövdenin atılması (#186).</summary>
    public sealed class ReachMotionTests
    {
        [Test]
        public void Reach_GoesOut_Touches_ComesBack()
        {
            var motion = new ReachMotion();
            Assert.AreEqual(0f, motion.Weight);
            motion.Begin(0.3f);
            motion.Tick(0.15f);
            Assert.AreEqual(1f, motion.Weight, 1e-3f);
            motion.Tick(0.2f);
            Assert.IsFalse(motion.Active);
            Assert.AreEqual(0f, motion.Weight);
        }

        [TestCase(1f / 60f)]
        [TestCase(1f / 30f)]
        [TestCase(1f / 18f)]
        public void Reach_IsDrawnTouching_EvenAtLowFrameRates(float frame)
        {
            var motion = new ReachMotion();
            motion.Begin(0.3f);
            var most = 0f;
            for (var i = 0; i < 40; i++)
            {
                motion.Tick(frame);
                most = Mathf.Max(most, motion.Weight);
            }

            Assert.AreEqual(1f, most, 1e-3f);
        }

        [Test]
        public void Lunge_CoversOnlyWhatTheArmCannot()
        {
            var shoulder = new Vector3(0.14f, 1.26f, 0f);
            Assert.AreEqual(Vector3.zero, ReachMotion.Lunge(shoulder, new Vector3(0.14f, 1.26f, 0.4f), 0.46f, 0.9f));
            var lunge = ReachMotion.Lunge(shoulder, new Vector3(0.14f, 1.26f, 1.1f), 0.46f, 0.9f);
            Assert.AreEqual(0.64f, lunge.z, 1e-3f);
            Assert.AreEqual(0f, lunge.y);
            Assert.AreEqual(0.9f, ReachMotion.Lunge(shoulder, new Vector3(0.14f, 1f, 5f), 0.46f, 0.9f).magnitude, 1e-3f);
        }
    }
}
