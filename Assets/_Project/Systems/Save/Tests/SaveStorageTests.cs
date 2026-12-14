using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace MrWashee.Save.Tests
{
    public class SaveStorageTests
    {
        private const string Root = "root";

        private MemoryFileSystem _fs;
        private SaveStorage _storage;

        [SetUp]
        public void SetUp()
        {
            _fs = new MemoryFileSystem();
            _storage = new SaveStorage(Root, _fs, keepDaysPerRun: 3, gameBuild: SaveBuild.Full);
        }

        private static SaveFile File(string runId, int day, int minutes = 0) =>
            new SaveFile(SaveFormat.CurrentVersion, "0.1.0", SaveBuild.Demo, runId, 1, day,
                SaveTestData.T0.AddMinutes(minutes), new JObject { ["economy"] = new JObject { ["clean"] = day } });

        [Test]
        public void Write_PutsFileUnderSavesRunIdDayN()
        {
            _storage.Write(File(SaveTestData.RunA, 2));

            Assert.IsTrue(_fs.FileExists($"{Root}/Saves/{SaveTestData.RunA}/day_2.json"));
        }

        [Test]
        public void Write_GoesThroughTmpThenReplace_LeavingNoTmp()
        {
            _storage.Write(File(SaveTestData.RunA, 2));

            Assert.AreEqual(1, _fs.ReplaceCount);
            Assert.IsFalse(_fs.Files.Keys.Any(k => k.EndsWith(".tmp")));
        }

        [Test]
        public void Write_WhenReplaceFails_KeepsTheOldSave()
        {
            _storage.Write(File(SaveTestData.RunA, 2, minutes: 0));
            var before = _fs.ReadAllText($"{Root}/Saves/{SaveTestData.RunA}/day_2.json");
            _fs.FailNextReplace = true;

            Assert.Throws<IOException>(() => _storage.Write(File(SaveTestData.RunA, 2, minutes: 5)));

            Assert.AreEqual(before, _fs.ReadAllText($"{Root}/Saves/{SaveTestData.RunA}/day_2.json"));
        }

        [Test]
        public void Write_KeepsOnlyTheLastThreeDaysPerRun()
        {
            for (var day = 1; day <= 5; day++)
            {
                _storage.Write(File(SaveTestData.RunA, day, minutes: day));
            }

            var names = _fs.ListFiles($"{Root}/Saves/{SaveTestData.RunA}").Select(Path.GetFileName).OrderBy(n => n).ToArray();
            CollectionAssert.AreEqual(new[] { "day_3.json", "day_4.json", "day_5.json" }, names);
        }

        [Test]
        public void Write_PruningDoesNotTouchOtherRuns()
        {
            for (var day = 1; day <= 4; day++)
            {
                _storage.Write(File(SaveTestData.RunA, day, day));
            }

            _storage.Write(File(SaveTestData.RunB, 1));

            Assert.IsTrue(_fs.FileExists($"{Root}/Saves/{SaveTestData.RunB}/day_1.json"));
            Assert.AreEqual(3, _fs.ListFiles($"{Root}/Saves/{SaveTestData.RunA}").Count());
        }

        [Test]
        public void LoadLatest_ReturnsTheNewestByCreatedAt()
        {
            _storage.Write(File(SaveTestData.RunA, 2, minutes: 10));
            _storage.Write(File(SaveTestData.RunA, 3, minutes: 20));

            var result = _storage.LoadLatest(SaveTestData.RunA);

            Assert.AreEqual(SaveReadStatus.Ok, result.Status, result.Error);
            Assert.AreEqual(3, result.File.Day);
        }

        [Test]
        public void LoadLatest_SkipsACorruptNewerFile()
        {
            _storage.Write(File(SaveTestData.RunA, 2, minutes: 10));
            _fs.WriteAllText($"{Root}/Saves/{SaveTestData.RunA}/day_3.json", "{ bozuk");

            var result = _storage.LoadLatest(SaveTestData.RunA);

            Assert.AreEqual(SaveReadStatus.Ok, result.Status);
            Assert.AreEqual(2, result.File.Day);
        }

        [Test]
        public void LoadLatest_UnknownRun_IsNotFound()
        {
            Assert.AreEqual(SaveReadStatus.NotFound, _storage.LoadLatest(SaveTestData.RunB).Status);
        }

        [Test]
        public void LoadLatest_InvalidRunId_IsInvalidAndReadsNothing()
        {
            Assert.AreEqual(SaveReadStatus.Invalid, _storage.LoadLatest("../../etc").Status);
        }

        [Test]
        public void ListRuns_GroupsByRunIdNewestFirst()
        {
            _storage.Write(File(SaveTestData.RunA, 2, minutes: 10));
            _storage.Write(File(SaveTestData.RunB, 4, minutes: 30));
            _storage.Write(File(SaveTestData.RunA, 3, minutes: 20));

            var runs = _storage.ListRuns();

            Assert.AreEqual(2, runs.Count);
            Assert.AreEqual(SaveTestData.RunB, runs[0].RunId);
            Assert.AreEqual(4, runs[0].Day);
            Assert.AreEqual(SaveTestData.RunA, runs[1].RunId);
            Assert.AreEqual(3, runs[1].Day);
        }

        [Test]
        public void ListRuns_IgnoresForeignDirectoriesAndFiles()
        {
            _fs.WriteAllText($"{Root}/Saves/not-a-run/day_1.json", "{}");
            _fs.WriteAllText($"{Root}/Saves/{SaveTestData.RunA}/notes.txt", "x");

            Assert.AreEqual(0, _storage.ListRuns().Count);
        }

        [Test]
        public void ListRuns_InDemoGame_HidesFullSaves()
        {
            var demoStorage = new SaveStorage(Root, _fs, 3, SaveBuild.Demo);
            var full = new SaveFile(1, "0.1.0", SaveBuild.Full, SaveTestData.RunA, 1, 2, SaveTestData.T0, new JObject());
            demoStorage.Write(full);

            Assert.AreEqual(0, demoStorage.ListRuns().Count);
        }

        [Test]
        public void Write_AtMaxDay_IsListedLoadedAndPruned()
        {
            // Yazılabilen her gün okunabilmeli ve budanabilmeli (yazma/okuma sınırı aynı).
            _storage.Write(File(SaveTestData.RunA, SaveFormat.MaxDay, minutes: 1));
            for (var day = 1; day <= 3; day++)
            {
                _storage.Write(File(SaveTestData.RunA, day, minutes: day + 1));
            }

            var names = _fs.ListFiles($"{Root}/Saves/{SaveTestData.RunA}").Select(Path.GetFileName).ToArray();
            CollectionAssert.Contains(names, $"day_{SaveFormat.MaxDay}.json");
            Assert.AreEqual(3, names.Length);
        }

        [Test]
        public void Write_AboveMaxDay_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => _storage.Write(File(SaveTestData.RunA, SaveFormat.MaxDay + 1)));
            Assert.AreEqual(0, _fs.Files.Count);
        }

        [Test]
        public void New_WithKeepDaysBelowOne_Throws()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new SaveStorage(Root, _fs, 0, SaveBuild.Full));
        }
    }
}
