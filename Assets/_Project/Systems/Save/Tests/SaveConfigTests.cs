using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Save.Tests
{
    public class SaveConfigTests
    {
        private SaveConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<SaveConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void Defaults_MatchTheSaveDocument()
        {
            // docs/19: son 3 gün; demo build.
            Assert.AreEqual(SaveBuild.Demo, _config.Build);
            Assert.AreEqual(3, _config.KeepDaysPerRun);
            Assert.AreEqual(262144, _config.MaxSaveBytes);
        }
    }
}
