using System.Linq;
using System.Text;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Save.Tests
{
    public class SaveRuntimeTests
    {
        private const string Root = "root";

        private MemoryFileSystem _fs;

        [SetUp]
        public void SetUp()
        {
            _fs = new MemoryFileSystem();
        }

        private SaveRuntime Runtime(MemoryFileSystem fs = null, string build = SaveBuild.Demo, int seed = 777) =>
            new SaveRuntime(new SaveStorage(Root, fs ?? _fs, 3, build), 262144, "0.2.0", () => SaveTestData.T0, () => seed);

        [Test]
        public void StartNew_SelectsDayOneWithNewRunIdAndSeed()
        {
            var runtime = Runtime();

            var selection = runtime.StartNew();

            Assert.AreSame(selection, runtime.Selected);
            Assert.IsFalse(selection.IsContinue);
            Assert.AreEqual(1, selection.Run.Day);
            Assert.AreEqual(0, selection.LastCompletedDay);
            Assert.AreEqual(777, selection.Run.Seed);
            Assert.IsTrue(SaveFormat.IsValidRunId(selection.Run.RunId));
            Assert.AreEqual(SaveBuild.Demo, selection.Run.Build);
            Assert.AreEqual("0.2.0", selection.Run.GameVersion);
            Assert.AreEqual(0, _fs.Files.Count, "Yeni oyun seçmek diske yazmaz; ilk kayıt gün başında.");
        }

        [Test]
        public void StartNew_Twice_GivesDifferentRuns()
        {
            var runtime = Runtime();

            var a = runtime.StartNew().Run.RunId;
            var b = runtime.StartNew().Run.RunId;

            Assert.AreNotEqual(a, b);
        }

        [Test]
        public void ListContinuable_IsEmptyWithoutSaves()
        {
            Assert.AreEqual(0, Runtime().ListContinuable().Count);
        }

        [Test]
        public void SaveQuitContinue_RestoresTheSameState()
        {
            // Bitti sayılır (#25): kaydet → çık → devam et aynı durumu getiriyor.
            var first = Runtime();
            var run = first.StartNew().Run;
            var economy = new FakeEconomy { Clean = 1500 };
            var flags = new FakeFlags();
            first.Service.Register(economy);
            first.Service.Register(flags);
            var bus = new EventBus();
            using (first.CreateAutoSaver(bus, isAuthority: true))
            {
                bus.Publish(new DayStarted(1));
                economy.Clean = 1350;
                economy.Dirty = 220;
                flags.Flags["metOldMan"] = true;
                bus.Publish(new DayEnded(1));
                bus.Publish(new DayReportConfirmed(1));
            }

            // Oyunu kapat, aynı klasörle yeniden aç.
            var second = Runtime(seed: 1);
            var entry = second.ListContinuable().Single();
            var status = second.TryContinue(entry.RunId);
            var economyAfter = new FakeEconomy { Clean = 1500 };
            var flagsAfter = new FakeFlags();
            second.Service.Register(economyAfter);
            second.Service.Register(flagsAfter);
            second.RestoreSelected();

            Assert.AreEqual(SaveReadStatus.Ok, status);
            Assert.AreEqual(run.RunId, entry.RunId);
            Assert.AreEqual(2, entry.Day);
            Assert.IsTrue(second.Selected.IsContinue);
            Assert.AreEqual(2, second.Selected.Run.Day);
            Assert.AreEqual(1, second.Selected.LastCompletedDay);
            Assert.AreEqual(run.Seed, second.Selected.Run.Seed);
            Assert.AreEqual(1350, economyAfter.Clean);
            Assert.AreEqual(220, economyAfter.Dirty);
            Assert.IsTrue(flagsAfter.Flags["metOldMan"]);
        }

        [Test]
        public void Continue_ThenAutoSave_KeepsTheSameRunId()
        {
            var first = Runtime();
            var runId = first.StartNew().Run.RunId;
            var bus = new EventBus();
            using (first.CreateAutoSaver(bus, true))
            {
                bus.Publish(new DayStarted(1));
            }

            var second = Runtime();
            second.TryContinue(runId);
            using (second.CreateAutoSaver(bus, true))
            {
                bus.Publish(new DayStarted(1));
                bus.Publish(new DayEnded(1));
                bus.Publish(new DayReportConfirmed(1));
            }

            Assert.AreEqual(1, second.ListContinuable().Count);
            Assert.AreEqual(2, second.ListContinuable()[0].Day);
        }

        [Test]
        public void ClientCopy_CanContinueAfterHostLeaves()
        {
            // Bitti sayılır (#25): host düşünce başka bir oyuncu kendi kopyasıyla aynı günden devam eder.
            // Baytların ağda taşınması Networking'de (SaveBlobTransferTests); burada uçlar.
            var host = Runtime();
            var run = host.StartNew().Run;
            var economy = new FakeEconomy { Clean = 900 };
            host.Service.Register(economy);
            var bus = new EventBus();
            byte[] sent = null;
            using (var saver = host.CreateAutoSaver(bus, true))
            {
                saver.Saved += _ => sent = host.Sync.GetLatestSave();
                bus.Publish(new DayStarted(1));
                bus.Publish(new DayEnded(1));
                bus.Publish(new DayReportConfirmed(1));
            }

            var clientFs = new MemoryFileSystem();
            var client = Runtime(clientFs);
            client.Sync.StoreReceived(sent);
            var status = client.TryContinue(client.ListContinuable().Single().RunId);
            var economyAfter = new FakeEconomy();
            client.Service.Register(economyAfter);
            client.RestoreSelected();

            Assert.AreEqual(SaveReadStatus.Ok, status);
            Assert.AreEqual(run.RunId, client.Selected.Run.RunId);
            Assert.AreEqual(2, client.Selected.Run.Day);
            Assert.AreEqual(900, economyAfter.Clean);
            Assert.AreEqual(Encoding.UTF8.GetString(sent), clientFs.Files.Values.Single());
        }

        [Test]
        public void TryContinue_UnknownRun_KeepsSelection()
        {
            var runtime = Runtime();
            var selection = runtime.StartNew();

            var status = runtime.TryContinue(SaveTestData.RunB);

            Assert.AreEqual(SaveReadStatus.NotFound, status);
            Assert.AreSame(selection, runtime.Selected);
        }

        [Test]
        public void TryContinue_DemoSave_InFullGame_WritesFullFromThenOn()
        {
            // Demo kaydı tam sürümde açılır (docs/19); devamdan sonraki kayıtları tam sürüm yazar.
            var demo = Runtime(build: SaveBuild.Demo);
            var runId = demo.StartNew().Run.RunId;
            var bus = new EventBus();
            using (demo.CreateAutoSaver(bus, true))
            {
                bus.Publish(new DayStarted(3));
            }

            var full = Runtime(build: SaveBuild.Full);
            var entry = full.ListContinuable().Single();
            full.TryContinue(runId);

            Assert.AreEqual(SaveBuild.Demo, entry.Build);
            Assert.AreEqual(SaveBuild.Full, full.Selected.Run.Build);
            Assert.AreEqual("0.2.0", full.Selected.Run.GameVersion);
        }

        [Test]
        public void FullSave_IsNotListedInDemo()
        {
            var full = Runtime(build: SaveBuild.Full);
            full.StartNew();
            var bus = new EventBus();
            using (full.CreateAutoSaver(bus, true))
            {
                bus.Publish(new DayStarted(1));
            }

            Assert.AreEqual(0, Runtime(build: SaveBuild.Demo).ListContinuable().Count);
        }

        [Test]
        public void RestoreSelected_ForNewGame_LeavesSystemsAlone()
        {
            var runtime = Runtime();
            runtime.StartNew();
            var economy = new FakeEconomy { Clean = 1500 };
            runtime.Service.Register(economy);

            runtime.RestoreSelected();

            Assert.AreEqual(0, economy.RestoreCalls);
            Assert.AreEqual(1500, economy.Clean);
        }

        [Test]
        public void WithoutSelection_RestoreAndAutoSaverThrow()
        {
            var runtime = Runtime();

            Assert.Throws<System.InvalidOperationException>(() => runtime.RestoreSelected());
            Assert.Throws<System.InvalidOperationException>(() => runtime.CreateAutoSaver(new EventBus(), true));
        }

        [Test]
        public void Continue_ProvidesLatestBeforeFirstAutosave_NewRunClearsIt()
        {
            var first = Runtime();
            var run = first.StartNew().Run;
            first.Sync.SaveAsHost(first.Service.Capture(run));
            var second = Runtime();
            Assert.AreEqual(SaveReadStatus.Ok, second.TryContinue(run.RunId));
            var copy = SaveSerializer.Read(Encoding.UTF8.GetString(second.Sync.GetLatestSave()), SaveBuild.Demo);
            Assert.AreEqual(run.RunId, copy.File.RunId);
            second.StartNew();
            Assert.IsEmpty(second.Sync.GetLatestSave());
        }
    }
}
