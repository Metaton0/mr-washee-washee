using System;
using NUnit.Framework;

namespace MrWashee.Audio.Tests
{
    public class AudioMathTests
    {
        private const float Silence = -80f;
        private const float ClosedHz = 800f;
        private const float OpenHz = 22000f;

        [Test]
        public void LinearToDecibels_FullIsZeroDb()
        {
            Assert.AreEqual(0f, VolumeMath.LinearToDecibels(1f, Silence), 0.0001f);
        }

        [Test]
        public void LinearToDecibels_HalfIsAboutMinusSix()
        {
            Assert.AreEqual(-6.0206f, VolumeMath.LinearToDecibels(0.5f, Silence), 0.001f);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        public void LinearToDecibels_ZeroOrInvalidIsSilence(float linear)
        {
            Assert.AreEqual(Silence, VolumeMath.LinearToDecibels(linear, Silence));
        }

        [Test]
        public void LinearToDecibels_NeverBelowSilence()
        {
            Assert.AreEqual(Silence, VolumeMath.LinearToDecibels(0.00001f, Silence));
        }

        [Test]
        public void LinearToDecibels_AboveOneClampsToZeroDb()
        {
            Assert.AreEqual(0f, VolumeMath.LinearToDecibels(3f, Silence), 0.0001f);
        }

        [TestCase(1f)]
        [TestCase(0.5f)]
        [TestCase(0.1f)]
        public void DecibelsToLinear_RoundTrips(float linear)
        {
            var db = VolumeMath.LinearToDecibels(linear, Silence);

            Assert.AreEqual(linear, VolumeMath.DecibelsToLinear(db, Silence), 0.0001f);
        }

        [Test]
        public void DecibelsToLinear_SilenceIsZero()
        {
            Assert.AreEqual(0f, VolumeMath.DecibelsToLinear(Silence, Silence));
        }

        [Test]
        public void Openness_InFrontOfCurtainIsMuffled()
        {
            Assert.AreEqual(0f, CurtainMuffle.Openness(-5f, 1.5f));
        }

        [Test]
        public void Openness_BehindCurtainIsClear()
        {
            Assert.AreEqual(1f, CurtainMuffle.Openness(5f, 1.5f));
        }

        [Test]
        public void Openness_AtCurtainIsHalf()
        {
            Assert.AreEqual(0.5f, CurtainMuffle.Openness(0f, 1.5f), 0.0001f);
        }

        [Test]
        public void Openness_ZeroWidthIsHardSwitch()
        {
            Assert.AreEqual(0f, CurtainMuffle.Openness(-0.01f, 0f));
            Assert.AreEqual(1f, CurtainMuffle.Openness(0f, 0f));
        }

        [Test]
        public void CutoffHz_EndsMatchConfig()
        {
            Assert.AreEqual(ClosedHz, CurtainMuffle.CutoffHz(0f, ClosedHz, OpenHz), 0.01f);
            Assert.AreEqual(OpenHz, CurtainMuffle.CutoffHz(1f, ClosedHz, OpenHz), 0.5f);
        }

        [Test]
        public void CutoffHz_MidpointIsGeometricMean()
        {
            var expected = (float)Math.Sqrt(ClosedHz * OpenHz);

            Assert.AreEqual(expected, CurtainMuffle.CutoffHz(0.5f, ClosedHz, OpenHz), 0.5f);
        }

        [Test]
        public void CutoffHz_RisesWithOpenness()
        {
            var a = CurtainMuffle.CutoffHz(0.2f, ClosedHz, OpenHz);
            var b = CurtainMuffle.CutoffHz(0.7f, ClosedHz, OpenHz);

            Assert.Less(a, b);
        }

        [Test]
        public void CutoffHz_RejectsNonPositiveFrequency()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => CurtainMuffle.CutoffHz(0.5f, 0f, OpenHz));
        }

        [Test]
        public void VolumeParameter_IsUniquePerGroup()
        {
            var names = new System.Collections.Generic.HashSet<string>();
            foreach (MixerGroup group in Enum.GetValues(typeof(MixerGroup)))
            {
                Assert.IsTrue(names.Add(MixerParameters.Volume(group)), group.ToString());
            }
        }

        [Test]
        public void Openness_PassageClosed_UsesDepthOnly()
        {
            Assert.AreEqual(0f, CurtainMuffle.Openness(-5f, 1.5f, false, 0.6f));
        }

        [Test]
        public void Openness_PassageOpen_AtLeastAudibility()
        {
            Assert.AreEqual(0.6f, CurtainMuffle.Openness(-5f, 1.5f, true, 0.6f), 1e-5f);
        }

        [Test]
        public void Openness_PassageOpenBehindCurtain_StaysFullyOpen()
        {
            Assert.AreEqual(1f, CurtainMuffle.Openness(5f, 1.5f, true, 0.6f), 1e-5f);
        }
    }
}
