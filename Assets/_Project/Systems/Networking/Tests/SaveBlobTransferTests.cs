using System;
using System.Collections.Generic;
using NUnit.Framework;
using MrWashee.Shared;

namespace MrWashee.Networking.Tests
{
    public class SaveBlobTransferTests
    {
        private const int MaxBytes = 16;

        private sealed class FakeSource : ISaveBlobSource
        {
            public byte[] Save = Array.Empty<byte>();
            public byte[] GetLatestSave() => Save;
        }

        private sealed class FakeStore : ISaveBlobStore
        {
            public readonly List<byte[]> Stored = new List<byte[]>();
            public void StoreReceived(byte[] saveBytes) => Stored.Add(saveBytes);
        }

        private sealed class FakeChannel : ISaveBlobChannel
        {
            public readonly List<(byte Version, byte[] Data)> Sent = new List<(byte, byte[])>();
            public event Action<byte, byte[]> Received;
            public void SendToAll(byte version, byte[] data) => Sent.Add((version, data));
            public void Receive(byte version, byte[] data) => Received?.Invoke(version, data);
        }

        private FakeSource _source;
        private FakeStore _store;
        private FakeChannel _channel;

        [SetUp]
        public void SetUp()
        {
            _source = new FakeSource();
            _store = new FakeStore();
            _channel = new FakeChannel();
        }

        private SaveBlobTransfer Create(bool isHost) =>
            new SaveBlobTransfer(_source, _store, _channel, isHost, MaxBytes);

        [Test]
        public void PublishLatest_OnHost_SendsTheSaveBytesToEveryone()
        {
            _source.Save = new byte[] { 1, 2, 3 };
            var transfer = Create(isHost: true);

            var result = transfer.PublishLatest();

            Assert.AreEqual(SaveBlobResult.Sent, result);
            Assert.AreEqual(1, _channel.Sent.Count);
            Assert.AreEqual(SaveBlobProtocol.Version, _channel.Sent[0].Version);
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, _channel.Sent[0].Data);
        }

        [Test]
        public void PublishLatest_WithoutSave_SendsNothing()
        {
            var transfer = Create(isHost: true);

            Assert.AreEqual(SaveBlobResult.NoSave, transfer.PublishLatest());
            Assert.AreEqual(0, _channel.Sent.Count);
        }

        [Test]
        public void PublishLatest_WhenTooLarge_IsRefused()
        {
            _source.Save = new byte[MaxBytes + 1];
            var transfer = Create(isHost: true);

            Assert.AreEqual(SaveBlobResult.TooLarge, transfer.PublishLatest());
            Assert.AreEqual(0, _channel.Sent.Count);
        }

        [Test]
        public void PublishLatest_AtTheLimit_IsSent()
        {
            _source.Save = new byte[MaxBytes];
            var transfer = Create(isHost: true);

            Assert.AreEqual(SaveBlobResult.Sent, transfer.PublishLatest());
        }

        [Test]
        public void PublishLatest_OnClient_IsRefused()
        {
            _source.Save = new byte[] { 1 };
            var transfer = Create(isHost: false);

            Assert.AreEqual(SaveBlobResult.NotHost, transfer.PublishLatest());
            Assert.AreEqual(0, _channel.Sent.Count);
        }

        [Test]
        public void Received_OnClient_StoresTheBytes()
        {
            using var transfer = Create(isHost: false);

            _channel.Receive(SaveBlobProtocol.Version, new byte[] { 9, 8, 7 });

            Assert.AreEqual(1, _store.Stored.Count);
            CollectionAssert.AreEqual(new byte[] { 9, 8, 7 }, _store.Stored[0]);
        }

        [Test]
        public void Received_OnClient_StoresACopy()
        {
            using var transfer = Create(isHost: false);
            var data = new byte[] { 1, 2 };

            _channel.Receive(SaveBlobProtocol.Version, data);
            data[0] = 99;

            Assert.AreEqual(1, _store.Stored[0][0]);
        }

        [Test]
        public void Received_OnHost_IsIgnored()
        {
            using var transfer = Create(isHost: true);

            _channel.Receive(SaveBlobProtocol.Version, new byte[] { 1 });

            Assert.AreEqual(0, _store.Stored.Count);
        }

        [TestCase(0)]
        [TestCase(2)]
        [TestCase(255)]
        public void Received_WithUnknownVersion_IsRejected(byte version)
        {
            using var transfer = Create(isHost: false);
            SaveBlobResult? rejected = null;
            transfer.Rejected += r => rejected = r;

            _channel.Receive(version, new byte[] { 1 });

            Assert.AreEqual(0, _store.Stored.Count);
            Assert.AreEqual(SaveBlobResult.UnknownVersion, rejected);
        }

        [Test]
        public void Received_WithEmptyOrNullData_IsRejected()
        {
            using var transfer = Create(isHost: false);
            var rejections = new List<SaveBlobResult>();
            transfer.Rejected += rejections.Add;

            _channel.Receive(SaveBlobProtocol.Version, null);
            _channel.Receive(SaveBlobProtocol.Version, Array.Empty<byte>());

            Assert.AreEqual(0, _store.Stored.Count);
            CollectionAssert.AreEqual(new[] { SaveBlobResult.NoSave, SaveBlobResult.NoSave }, rejections);
        }

        [Test]
        public void Received_WhenTooLarge_IsRejected()
        {
            using var transfer = Create(isHost: false);
            SaveBlobResult? rejected = null;
            transfer.Rejected += r => rejected = r;

            _channel.Receive(SaveBlobProtocol.Version, new byte[MaxBytes + 1]);

            Assert.AreEqual(0, _store.Stored.Count);
            Assert.AreEqual(SaveBlobResult.TooLarge, rejected);
        }

        [Test]
        public void Dispose_StopsListening()
        {
            var transfer = Create(isHost: false);
            transfer.Dispose();

            _channel.Receive(SaveBlobProtocol.Version, new byte[] { 1 });

            Assert.AreEqual(0, _store.Stored.Count);
        }

        [Test]
        public void Constructor_RejectsNonPositiveLimit()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() =>
                new SaveBlobTransfer(_source, _store, _channel, true, 0));
        }

        [Test]
        public void LateJoin_OnlyRequesterGetsMostRecentSave()
        {
            using var host = Create(true);
            _source.Save = new byte[] { 1 };
            host.PublishLatest();
            _source.Save = new byte[] { 2 };
            byte[] received = null;
            Assert.AreEqual(SaveBlobResult.Sent, host.PublishLatest((version, data) => received = data));
            CollectionAssert.AreEqual(_source.Save, received);
            Assert.AreEqual(1, _channel.Sent.Count);
        }
    }
}
