using System.Collections.Generic;
using System.Linq;
using System.Text;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace MrWashee.Save.Tests
{
    /// <summary>Shared ISaveBlobSource/ISaveBlobStore uygulaması: host son kaydı verir, istemci gelen kaydı saklar.</summary>
    public class SaveSyncTests
    {
        private MemoryFileSystem _fs;
        private SaveStorage _storage;
        private SaveSync _sync;
        private List<SaveReadStatus> _rejected;

        [SetUp]
        public void SetUp()
        {
            _fs = new MemoryFileSystem();
            _storage = new SaveStorage("root", _fs, 3, SaveBuild.Full);
            _sync = new SaveSync(_storage, maxSaveBytes: 262144);
            _rejected = new List<SaveReadStatus>();
            _sync.Rejected += _rejected.Add;
        }

        private static SaveFile Sample(int day = 2) =>
            new SaveFile(1, "0.1.0", SaveBuild.Demo, SaveTestData.RunA, 7, day, SaveTestData.T0, new JObject { ["economy"] = new JObject { ["clean"] = 10 } });

        [Test]
        public void GetLatestSave_BeforeAnySave_IsEmpty()
        {
            Assert.AreEqual(0, _sync.GetLatestSave().Length);
        }

        [Test]
        public void GetLatestSave_AfterHostSaved_ReturnsTheExactFileBytes()
        {
            _sync.SaveAsHost(Sample());

            var bytes = _sync.GetLatestSave();
            var onDisk = _fs.ReadAllText($"root/Saves/{SaveTestData.RunA}/day_2.json");

            Assert.AreEqual(onDisk, Encoding.UTF8.GetString(bytes));
        }

        [Test]
        public void GetLatestSave_ReturnsACopy()
        {
            _sync.SaveAsHost(Sample());

            var first = _sync.GetLatestSave();
            first[0] = 0;

            Assert.AreNotEqual(0, _sync.GetLatestSave()[0]);
        }

        [Test]
        public void StoreReceived_ValidSave_StoresItUnderItsRun()
        {
            var bytes = Encoding.UTF8.GetBytes(SaveSerializer.Serialize(Sample(day: 3)));

            _sync.StoreReceived(bytes);

            Assert.IsTrue(_fs.FileExists($"root/Saves/{SaveTestData.RunA}/day_3.json"));
            Assert.AreEqual(0, _rejected.Count);
            Assert.AreEqual(SaveReadStatus.Ok, _storage.LoadLatest(SaveTestData.RunA).Status);
        }

        [Test]
        public void StoreReceived_ThenNewHostContinues_FromTheSameDay()
        {
            // "Host düştükten sonra başka bir oyuncu kendi kopyasıyla aynı günden devam edebiliyor" (mantık tarafı)
            var hostSide = new SaveSync(new SaveStorage("host", _fs, 3, SaveBuild.Full), 262144);
            hostSide.SaveAsHost(Sample(day: 4));

            _sync.StoreReceived(hostSide.GetLatestSave());
            var loaded = _storage.LoadLatest(SaveTestData.RunA);

            Assert.AreEqual(SaveReadStatus.Ok, loaded.Status);
            Assert.AreEqual(4, loaded.File.Day);
            Assert.AreEqual(10, (int)loaded.File.State["economy"]["clean"]);
        }

        [Test]
        public void StoreReceived_Corrupt_IsRejectedAndNotWritten()
        {
            var json = SaveSerializer.Serialize(Sample()).Replace("\"clean\": 10", "\"clean\": 99");

            _sync.StoreReceived(Encoding.UTF8.GetBytes(json));

            CollectionAssert.AreEqual(new[] { SaveReadStatus.Corrupt }, _rejected);
            Assert.AreEqual(0, _fs.Files.Count);
        }

        [Test]
        public void StoreReceived_PathTraversalRunId_IsRejected()
        {
            var root = SaveTestData.ParseRoot(SaveSerializer.Serialize(Sample()));
            root.Remove("checksum");
            root["runId"] = "../../../evil";
            var bytes = Encoding.UTF8.GetBytes(SaveSerializer.WithChecksum(root).ToString());

            _sync.StoreReceived(bytes);

            CollectionAssert.AreEqual(new[] { SaveReadStatus.Invalid }, _rejected);
            Assert.AreEqual(0, _fs.Files.Count);
        }

        [Test]
        public void StoreReceived_TooLarge_IsRejected()
        {
            var small = new SaveSync(_storage, maxSaveBytes: 16);

            var rejected = new List<SaveReadStatus>();
            small.Rejected += rejected.Add;
            small.StoreReceived(Encoding.UTF8.GetBytes(SaveSerializer.Serialize(Sample())));

            CollectionAssert.AreEqual(new[] { SaveReadStatus.TooLarge }, rejected);
            Assert.AreEqual(0, _fs.Files.Count);
        }

        [Test]
        public void StoreReceived_NullOrEmpty_IsRejected()
        {
            _sync.StoreReceived(null);
            _sync.StoreReceived(new byte[0]);

            Assert.AreEqual(2, _rejected.Count);
            Assert.IsTrue(_rejected.All(r => r == SaveReadStatus.Corrupt));
        }

        [Test]
        public void StoreReceived_WhenDiskWriteFails_IsRejectedWithoutThrowing()
        {
            // Yazma hatası ağ katmanına istisna olarak sızmamalı.
            _fs.FailNextReplace = true;

            Assert.DoesNotThrow(() => _sync.StoreReceived(Encoding.UTF8.GetBytes(SaveSerializer.Serialize(Sample()))));

            CollectionAssert.AreEqual(new[] { SaveReadStatus.WriteFailed }, _rejected);
        }

        [Test]
        public void StoreReceived_InvalidUtf8_IsRejected()
        {
            _sync.StoreReceived(new byte[] { 0xC3, 0x28, 0xFF });

            CollectionAssert.AreEqual(new[] { SaveReadStatus.Corrupt }, _rejected);
        }
    }
}
