using System;
using System.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace MrWashee.Save.Tests
{
    /// <summary>Gerçek diskle tümleşik test: geçici klasörde yazar, sonunda siler.</summary>
    public class DiskSaveFileSystemTests
    {
        private string _root;

        [SetUp]
        public void SetUp() => _root = Path.Combine(Path.GetTempPath(), "mww-save-tests-" + Guid.NewGuid().ToString("N"));

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_root))
            {
                Directory.Delete(_root, true);
            }
        }

        [Test]
        public void WriteTwiceThenLoad_OnRealDisk_ReplacesAndReadsBack()
        {
            // Arrange
            var storage = new SaveStorage(_root, new DiskSaveFileSystem(), 3, SaveBuild.Full);
            var first = new SaveFile(1, "0.1.0", SaveBuild.Demo, SaveTestData.RunA, 5, 2, SaveTestData.T0,
                new JObject { ["economy"] = new JObject { ["clean"] = 1 } });
            var second = new SaveFile(1, "0.1.0", SaveBuild.Demo, SaveTestData.RunA, 5, 2, SaveTestData.T0.AddMinutes(1),
                new JObject { ["economy"] = new JObject { ["clean"] = 2 } });

            // Act
            storage.Write(first);
            storage.Write(second); // aynı dosyanın üzerine: File.Replace yolu
            var loaded = storage.LoadLatest(SaveTestData.RunA);

            // Assert
            Assert.AreEqual(SaveReadStatus.Ok, loaded.Status, loaded.Error);
            Assert.AreEqual(2, (int)loaded.File.State["economy"]["clean"]);
            var dir = Path.Combine(_root, "Saves", SaveTestData.RunA);
            CollectionAssert.AreEqual(new[] { "day_2.json" }, Array.ConvertAll(Directory.GetFiles(dir), Path.GetFileName));
        }

        [Test]
        public void ListRuns_WhenSavesFolderDoesNotExist_IsEmpty()
        {
            var storage = new SaveStorage(_root, new DiskSaveFileSystem(), 3, SaveBuild.Full);

            Assert.AreEqual(0, storage.ListRuns().Count);
        }
    }
}
