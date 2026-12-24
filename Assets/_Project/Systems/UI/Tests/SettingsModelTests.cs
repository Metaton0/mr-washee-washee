using System.Collections.Generic;
using MrWashee.Audio;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.UI.Tests
{
    public sealed class SettingsModelTests
    {
        private sealed class MemoryStore : ISettingsStore
        {
            public readonly Dictionary<string, string> Values = new Dictionary<string, string>();

            public string Read(string key) => Values.TryGetValue(key, out var value) ? value : null;

            public void Write(string key, string value) => Values[key] = value;
        }

        private static readonly SettingsRules Rules = new SettingsRules(0.2f, 3f, 60f, 100f, 70f, 1f);

        private MemoryStore _store;

        [SetUp]
        public void SetUp() => _store = new MemoryStore();

        [TearDown]
        public void TearDown() => GameSettings.Apply(GameSettingsValues.Default);

        private SettingsModel Create() => new SettingsModel(_store, Rules);

        [Test]
        public void FirstRun_UsesDefaults()
        {
            var model = Create();
            Assert.AreEqual(1f, model.Look);
            Assert.AreEqual(70f, model.Fov);
            Assert.AreEqual(1f, model.Subtitle);
            Assert.AreEqual(1f, model.Shake);
            Assert.IsFalse(model.PushToTalk);
            Assert.AreEqual(string.Empty, model.KeyBindings);
            Assert.AreEqual(1f, model.Volume(MixerGroup.Music));
        }

        [Test]
        public void Changes_AreStored_AndReachTheGame()
        {
            var model = Create();
            model.SetLook(2f);
            model.SetFov(90f);
            model.SetSubtitle(1.3f);
            model.SetShake(0f);
            model.SetPushToTalk(true);
            model.SetKeyBindings("{}");
            model.SetVolume(MixerGroup.Music, 0.4f);

            Assert.AreEqual(2f, GameSettings.Current.LookScale);
            Assert.AreEqual(90f, GameSettings.Current.FieldOfView);
            Assert.AreEqual(1.3f, GameSettings.Current.SubtitleScale);
            Assert.AreEqual(0f, GameSettings.Current.ShakeScale);
            Assert.IsTrue(GameSettings.Current.PushToTalk);

            var again = Create();
            Assert.AreEqual(2f, again.Look);
            Assert.AreEqual(90f, again.Fov);
            Assert.AreEqual(1.3f, again.Subtitle);
            Assert.AreEqual(0f, again.Shake);
            Assert.IsTrue(again.PushToTalk);
            Assert.AreEqual("{}", again.KeyBindings);
            Assert.AreEqual(0.4f, again.Volume(MixerGroup.Music));
        }

        [TestCase("abc", 70f)]
        [TestCase("NaN", 70f)]
        [TestCase("5", 60f)]
        [TestCase("900", 100f)]
        public void BrokenOrOutOfRangeSave_IsRepaired(string saved, float expected)
        {
            _store.Values["settings.fov"] = saved;
            Assert.AreEqual(expected, Create().Fov);
        }

        [Test]
        public void EffectsSlider_AlsoDrivesInterfaceSounds()
        {
            var model = Create();
            var heard = new List<MixerGroup>();
            model.VolumeChanged += (group, _) => heard.Add(group);
            model.SetVolume(MixerGroup.Sfx, 0.5f);
            Assert.AreEqual(0.5f, model.Volume(MixerGroup.Ui));
            CollectionAssert.AreEquivalent(new[] { MixerGroup.Sfx, MixerGroup.Ui }, heard);
        }

        [Test]
        public void Reset_RestoresEverything()
        {
            var model = Create();
            model.SetLook(3f);
            model.SetKeyBindings("{}");
            model.SetVolume(MixerGroup.Voice, 0f);
            model.ResetToDefaults();
            Assert.AreEqual(1f, model.Look);
            Assert.AreEqual(string.Empty, model.KeyBindings);
            Assert.AreEqual(1f, model.Volume(MixerGroup.Voice));
        }
    }
}
