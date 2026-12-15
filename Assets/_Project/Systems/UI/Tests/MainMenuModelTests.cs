using System;
using System.Linq;
using MrWashee.Save;
using NUnit.Framework;

namespace MrWashee.UI.Tests
{
    public sealed class MainMenuModelTests
    {
        private const string RunA = "8f1c2d3e4a5b46c7980a1b2c3d4e5f60";
        private const string RunB = "0a1b2c3d4e5f46a7b8c9d0e1f2a3b4c5";
        private const string RunC = "1b2c3d4e5f6a47b8c9d0e1f2a3b4c5d6";
        private static readonly DateTime T0 = new DateTime(2026, 12, 13, 10, 0, 0, DateTimeKind.Utc);

        private static SaveRunInfo Info(string runId, int day, int minutes, string build = SaveBuild.Demo) =>
            new SaveRunInfo(runId, day, T0.AddMinutes(minutes), build);

        [Test]
        public void PrimaryButtonKey_WithoutSaves_IsPlay()
        {
            Assert.AreEqual(MainMenuModel.PlayKey, MainMenuModel.PrimaryButtonKey(0));
        }

        [Test]
        public void PrimaryButtonKey_WithSaves_IsNewGame()
        {
            Assert.AreEqual(MainMenuModel.NewGameKey, MainMenuModel.PrimaryButtonKey(1));
        }

        [Test]
        public void BuildContinueList_NewestFirst()
        {
            var list = MainMenuModel.BuildContinueList(
                new[] { Info(RunA, 2, 0), Info(RunB, 4, 30), Info(RunC, 1, 10) }, SaveBuild.Demo, 5);

            CollectionAssert.AreEqual(new[] { RunB, RunC, RunA }, list.Select(e => e.RunId));
            Assert.AreEqual(4, list[0].Day);
        }

        [Test]
        public void BuildContinueList_LimitsToMaxEntries()
        {
            var list = MainMenuModel.BuildContinueList(
                new[] { Info(RunA, 2, 0), Info(RunB, 4, 30), Info(RunC, 1, 10) }, SaveBuild.Demo, 2);

            CollectionAssert.AreEqual(new[] { RunB, RunC }, list.Select(e => e.RunId));
        }

        [Test]
        public void BuildContinueList_InFullGame_MarksDemoSaves()
        {
            // docs/19: tam sürümde demo kayıtları "Demodan devam et" olarak listelenir.
            var list = MainMenuModel.BuildContinueList(
                new[] { Info(RunA, 5, 0, SaveBuild.Demo), Info(RunB, 7, 10, SaveBuild.Full) }, SaveBuild.Full, 5);

            Assert.AreEqual(MainMenuModel.ContinueEntryKey, list.Single(e => e.RunId == RunB).TextKey);
            Assert.AreEqual(MainMenuModel.DemoContinueEntryKey, list.Single(e => e.RunId == RunA).TextKey);
        }

        [Test]
        public void BuildContinueList_InDemo_DoesNotMarkDemoSaves()
        {
            var list = MainMenuModel.BuildContinueList(new[] { Info(RunA, 3, 0) }, SaveBuild.Demo, 5);

            Assert.AreEqual(MainMenuModel.ContinueEntryKey, list.Single().TextKey);
        }

        [Test]
        public void FormatEntry_PutsDayAndLocalDate()
        {
            var entry = new ContinueEntry(RunA, MainMenuModel.ContinueEntryKey, 3, T0);

            var text = MainMenuModel.FormatEntry("Gün {0} ({1})", entry, TimeZoneInfo.Utc);

            Assert.AreEqual("Gün 3 (2026-12-13 10:00)", text);
        }
    }
}
