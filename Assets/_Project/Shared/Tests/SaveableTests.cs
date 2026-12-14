using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public class SaveableTests
    {
        /// <summary>Testlik bir sistem: iki alanı kaydeder, eksik alanı varsayılanla doldurur.</summary>
        private sealed class FakeSystem : ISaveable
        {
            public int Clean;
            public List<string> Flags = new List<string>();

            public string SaveKey => "fake";

            public object Capture() => new FakeState { clean = Clean, flags = new List<string>(Flags) };

            public void Restore(JToken state)
            {
                var data = state?.ToObject<FakeState>() ?? new FakeState();
                Clean = data.clean;
                Flags = data.flags ?? new List<string>();
            }

            private sealed class FakeState
            {
                public int clean;
                public List<string> flags;
            }
        }

        [Test]
        public void CaptureThenRestore_ThroughJToken_RestoresTheSameState()
        {
            // Arrange
            var source = new FakeSystem { Clean = 1500, Flags = { "demoCompleted" } };
            var target = new FakeSystem();

            // Act
            var token = JToken.FromObject(source.Capture());
            target.Restore(token);

            // Assert
            Assert.AreEqual(1500, target.Clean);
            CollectionAssert.AreEqual(new[] { "demoCompleted" }, target.Flags);
        }

        [Test]
        public void Restore_WithUnknownField_IgnoresIt()
        {
            var target = new FakeSystem();

            target.Restore(JObject.Parse("{\"clean\": 7, \"futureField\": true}"));

            Assert.AreEqual(7, target.Clean);
        }

        [Test]
        public void Restore_WithMissingField_UsesDefault()
        {
            var target = new FakeSystem { Clean = 99 };

            target.Restore(JObject.Parse("{}"));

            Assert.AreEqual(0, target.Clean);
            Assert.AreEqual(0, target.Flags.Count);
        }

        [Test]
        public void Restore_WithNullState_UsesDefaults()
        {
            var target = new FakeSystem { Clean = 5 };

            target.Restore(null);

            Assert.AreEqual(0, target.Clean);
        }
    }
}
