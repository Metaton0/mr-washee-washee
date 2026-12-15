using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Save.Tests
{
    /// <summary>
    /// Otomatik kayıt (docs/16): oyun oturumu henüz kurulmadığı için gün olayları doğrudan yayınlanır
    /// (DayCycle bu olayları kendi testlerinde yayınlıyor).
    /// </summary>
    public class AutoSaverTests
    {
        private const string Root = "root";

        private MemoryFileSystem _fs;
        private SaveStorage _storage;
        private SaveService _service;
        private SaveSync _sync;
        private EventBus _bus;
        private FakeEconomy _economy;
        private DateTime _now;

        [SetUp]
        public void SetUp()
        {
            _fs = new MemoryFileSystem();
            _storage = new SaveStorage(Root, _fs, keepDaysPerRun: 3, gameBuild: SaveBuild.Demo);
            _now = SaveTestData.T0;
            _service = new SaveService(() => _now);
            _sync = new SaveSync(_storage, 262144);
            _bus = new EventBus();
            _economy = new FakeEconomy { Clean = 1500 };
            _service.Register(_economy);
        }

        private AutoSaver Host() => new AutoSaver(_bus, _service, _sync, SaveTestData.Meta(day: 1), isAuthority: true);

        private string DayPath(int day) => $"{Root}/Saves/{SaveTestData.RunA}/day_{day}.json";

        [Test]
        public void DayStarted_OnHost_WritesThatDay()
        {
            using (Host())
            {
                _bus.Publish(new DayStarted(1));
            }

            Assert.IsTrue(_fs.FileExists(DayPath(1)));
            var loaded = _storage.LoadLatest(SaveTestData.RunA).File;
            Assert.AreEqual(1, loaded.Day);
            Assert.AreEqual(1500, (int)loaded.State["economy"]["clean"]);
        }

        [Test]
        public void DayReportConfirmed_OnHost_WritesNextDayStart()
        {
            // docs/16: hesap onayındaki kayıt ertesi günün başlangıcıyla aynı durumdur.
            using (Host())
            {
                _economy.Dirty = 220;
                _bus.Publish(new DayEnded(1));
                _bus.Publish(new DayReportConfirmed(1));
            }

            Assert.IsTrue(_fs.FileExists(DayPath(2)));
            Assert.IsFalse(_fs.FileExists(DayPath(1)));
            Assert.AreEqual(220, (int)_storage.LoadLatest(SaveTestData.RunA).File.State["economy"]["dirty"]);
        }

        [Test]
        public void DayEnded_BeforeReportIsConfirmed_DoesNotSave()
        {
            // Gün sonu kaydı hesap ekranının onayında alınır (#10), gün bitince değil.
            using (Host())
            {
                _bus.Publish(new DayEnded(1));
            }

            Assert.AreEqual(0, _fs.Files.Count);
        }

        [Test]
        public void Saved_RaisedWithTheWrittenFile_AndSyncHasItsBytes()
        {
            var saved = new List<SaveFile>();
            using (var saver = Host())
            {
                saver.Saved += saved.Add;
                _bus.Publish(new DayStarted(1));
            }

            Assert.AreEqual(1, saved.Count);
            var bytes = _sync.GetLatestSave();
            Assert.Greater(bytes.Length, 0);
            Assert.AreEqual(SaveReadStatus.Ok, SaveSerializer.Read(System.Text.Encoding.UTF8.GetString(bytes), SaveBuild.Demo).Status);
        }

        [Test]
        public void OnClient_WritesNothing()
        {
            using (new AutoSaver(_bus, _service, _sync, SaveTestData.Meta(day: 1), isAuthority: false))
            {
                _bus.Publish(new DayStarted(1));
                _bus.Publish(new DayReportConfirmed(1));
            }

            Assert.AreEqual(0, _fs.Files.Count);
        }

        [Test]
        public void DayEventTriggered_MidDay_DoesNotSave()
        {
            using (Host())
            {
                _bus.Publish(new DayEventTriggered(1, "police_visit"));
            }

            Assert.AreEqual(0, _fs.Files.Count);
        }

        [Test]
        public void AfterDispose_DoesNotSave()
        {
            Host().Dispose();

            _bus.Publish(new DayStarted(1));

            Assert.AreEqual(0, _fs.Files.Count);
        }

        [Test]
        public void DayReportConfirmed_AtMaxDay_DoesNotSave()
        {
            using (Host())
            {
                _bus.Publish(new DayReportConfirmed(SaveFormat.MaxDay));
            }

            Assert.AreEqual(0, _fs.Files.Count);
        }

        [Test]
        public void WriteFailure_RaisesFailedAndDoesNotThrow()
        {
            var failures = new List<Exception>();
            var saved = 0;
            _fs.FailNextReplace = true;
            using (var saver = Host())
            {
                saver.Failed += failures.Add;
                saver.Saved += _ => saved++;

                Assert.DoesNotThrow(() => _bus.Publish(new DayStarted(1)));
            }

            Assert.AreEqual(1, failures.Count);
            Assert.IsInstanceOf<IOException>(failures[0]);
            Assert.AreEqual(0, saved);
        }

        [Test]
        public void FullDemoWeek_KeepsLastThreeDays()
        {
            using (Host())
            {
                for (var day = 1; day <= 5; day++)
                {
                    _now = SaveTestData.T0.AddMinutes(day * 20);
                    _bus.Publish(new DayStarted(day));
                    _now = _now.AddMinutes(12);
                    _bus.Publish(new DayEnded(day));
                    _bus.Publish(new DayReportConfirmed(day));
                }
            }

            var days = _fs.Files.Keys.Select(Path.GetFileName).OrderBy(n => n).ToArray();
            CollectionAssert.AreEqual(new[] { "day_4.json", "day_5.json", "day_6.json" }, days);
            Assert.AreEqual(6, _storage.LoadLatest(SaveTestData.RunA).File.Day);
        }
    }
}
