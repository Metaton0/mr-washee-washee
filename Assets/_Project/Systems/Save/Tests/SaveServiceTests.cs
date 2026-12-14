using System;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace MrWashee.Save.Tests
{
    public class SaveServiceTests
    {
        private static SaveService Service(params MrWashee.Shared.ISaveable[] systems)
        {
            var service = new SaveService(() => SaveTestData.T0);
            foreach (var s in systems)
            {
                service.Register(s);
            }

            return service;
        }

        [Test]
        public void Capture_WritesEachSystemUnderItsSaveKey()
        {
            // Arrange
            var economy = new FakeEconomy { Clean = 1500, Dirty = 40 };
            var flags = new FakeFlags();
            flags.Flags["demoCompleted"] = true;
            var service = Service(economy, flags);

            // Act
            var file = service.Capture(SaveTestData.Meta(day: 4));

            // Assert
            Assert.AreEqual(4, file.Day);
            Assert.AreEqual(SaveTestData.T0, file.CreatedAtUtc);
            Assert.AreEqual(SaveFormat.CurrentVersion, file.SaveVersion);
            Assert.AreEqual(1500, (int)file.State["economy"]["clean"]);
            Assert.IsTrue((bool)file.State["flags"]["demoCompleted"]);
        }

        [Test]
        public void CaptureSerializeReadRestore_RoundTrip_RestoresTheSameState()
        {
            // "Kaydet → çık → devam et aynı durumu getiriyor" (mantık tarafı)
            var before = new FakeEconomy { Clean = 1200, Dirty = 75 };
            var json = SaveSerializer.Serialize(Service(before).Capture(SaveTestData.Meta()));

            var after = new FakeEconomy();
            var read = SaveSerializer.Read(json, SaveBuild.Full);
            Service(after).Restore(read.File);

            Assert.AreEqual(1200, after.Clean);
            Assert.AreEqual(75, after.Dirty);
        }

        [Test]
        public void Restore_SystemMissingFromSave_GetsNull()
        {
            var flags = new FakeFlags();
            var file = new SaveFile(1, "0.1.0", SaveBuild.Demo, SaveTestData.RunA, 1, 1, SaveTestData.T0,
                new JObject { ["economy"] = new JObject() });

            Service(flags).Restore(file);

            Assert.IsTrue(flags.RestoredWithNull);
        }

        [Test]
        public void Restore_UnknownSystemInSave_IsIgnored()
        {
            var economy = new FakeEconomy();
            var file = new SaveFile(1, "0.1.0", SaveBuild.Demo, SaveTestData.RunA, 1, 1, SaveTestData.T0,
                new JObject { ["economy"] = new JObject { ["clean"] = 3 }, ["gang"] = "paid" });

            Assert.DoesNotThrow(() => Service(economy).Restore(file));
            Assert.AreEqual(3, economy.Clean);
        }

        [Test]
        public void Register_TwoSystemsWithSameKey_Throws()
        {
            var service = Service(new FakeEconomy());

            Assert.Throws<ArgumentException>(() => service.Register(new FakeEconomy()));
        }

        [Test]
        public void Register_SystemWithEmptyKey_Throws()
        {
            var service = new SaveService(() => SaveTestData.T0);

            Assert.Throws<ArgumentException>(() => service.Register(new EmptyKeySystem()));
        }

        [Test]
        public void Unregister_RemovesTheSystemFromTheNextCapture()
        {
            var economy = new FakeEconomy { Clean = 1 };
            var service = Service(economy);

            service.Unregister(economy);
            var file = service.Capture(SaveTestData.Meta());

            Assert.IsFalse(file.State.ContainsKey("economy"));
        }

        [Test]
        public void Capture_WithInvalidRunId_Throws()
        {
            Assert.Throws<ArgumentException>(() => Service().Capture(new SaveMeta("../x", 1, 1, "0.1.0", SaveBuild.Demo)));
        }

        [Test]
        public void Capture_WithDayAboveMax_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                Service().Capture(new SaveMeta(SaveTestData.RunA, 1, SaveFormat.MaxDay + 1, "0.1.0", SaveBuild.Demo)));
        }

        [Test]
        public void SaveMeta_NewRun_CreatesAValidRunId()
        {
            var meta = SaveMeta.NewRun(42, "0.1.0", SaveBuild.Demo);

            Assert.IsTrue(SaveFormat.IsValidRunId(meta.RunId));
            Assert.AreEqual(1, meta.Day);
            Assert.AreEqual(42, meta.Seed);
        }

        private sealed class EmptyKeySystem : MrWashee.Shared.ISaveable
        {
            public string SaveKey => "";
            public object Capture() => null;
            public void Restore(JToken state) { }
        }
    }
}
