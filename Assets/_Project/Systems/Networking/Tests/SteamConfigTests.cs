using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Networking.Tests
{
    public class SteamConfigTests
    {
        private SteamConfig _config;

        [SetUp]
        public void SetUp()
        {
            _config = ScriptableObject.CreateInstance<SteamConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_config);
        }

        [Test]
        public void Defaults_UseSpacewarTestAppId()
        {
            // docs/23: gerçek AppID gelene kadar 480 (Spacewar).
            Assert.AreEqual(480u, _config.AppId);
        }

        [Test]
        public void Defaults_UseProjectGameKeyAndFivePlayers()
        {
            Assert.AreEqual("mrwashee", _config.GameKey);
            Assert.AreEqual(5, _config.MaxPlayers);
            Assert.AreEqual(262144, _config.MaxSaveBytes);
        }

        [Test]
        public void CreateRules_UsesConfiguredMaxPlayers()
        {
            var rules = _config.CreateRules();

            Assert.IsFalse(rules.CanJoin(_config.MaxPlayers));
            Assert.IsTrue(rules.CanJoin(_config.MaxPlayers - 1));
        }

        [Test]
        public void CreateFilter_UsesConfiguredGameKeyAndBuildId()
        {
            var filter = _config.CreateFilter();

            Assert.IsTrue(filter.Matches(_config.GameKey, _config.BuildId));
            Assert.IsFalse(filter.Matches("other", _config.BuildId));
        }
    }
}
