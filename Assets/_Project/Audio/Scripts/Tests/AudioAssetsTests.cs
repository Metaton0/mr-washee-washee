using System;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Audio;

namespace MrWashee.Audio.Tests
{
    public class AudioAssetsTests
    {
        private const string MixerPath = "Assets/_Project/Audio/MrWasheeMixer.mixer";
        private const string ConfigPath = "Assets/_Project/Audio/Scripts/Data/AudioConfig.asset";

        private static AudioMixer LoadMixer()
        {
            var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath);
            Assert.IsNotNull(mixer, MixerPath);
            return mixer;
        }

        [Test]
        public void Mixer_HasAllGroups()
        {
            var mixer = LoadMixer();

            foreach (MixerGroup group in Enum.GetValues(typeof(MixerGroup)))
            {
                Assert.AreEqual(1, mixer.FindMatchingGroups("Master/" + group).Length, group.ToString());
            }
        }

        [Test]
        public void Mixer_ExposesVolumeForEveryGroup()
        {
            var mixer = LoadMixer();

            foreach (MixerGroup group in Enum.GetValues(typeof(MixerGroup)))
            {
                Assert.IsTrue(mixer.GetFloat(MixerParameters.Volume(group), out _), MixerParameters.Volume(group));
            }
        }

        [Test]
        public void Mixer_ExposesMusicLowpassCutoff()
        {
            Assert.IsTrue(LoadMixer().GetFloat(MixerParameters.MusicLowpassCutoff, out _));
        }

        [Test]
        public void Config_ExistsWithOrderedCutoffs()
        {
            var config = AssetDatabase.LoadAssetAtPath<AudioConfig>(ConfigPath);

            Assert.IsNotNull(config, ConfigPath);
            Assert.Less(config.CurtainClosedCutoffHz, config.CurtainOpenCutoffHz);
            Assert.Less(config.SilenceDb, 0f);
        }
    }
}
