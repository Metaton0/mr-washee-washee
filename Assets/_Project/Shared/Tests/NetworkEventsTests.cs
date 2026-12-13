using System.Collections.Generic;
using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public class NetworkEventsTests
    {
        [Test]
        public void PlayerJoined_PublishedOnBus_ReachesListenerWithPlayerId()
        {
            // Arrange
            var bus = new EventBus();
            PlayerId? received = null;
            bus.Subscribe<PlayerJoined>(e => received = e.Player);

            // Act
            bus.Publish(new PlayerJoined(new PlayerId(3)));

            // Assert
            Assert.AreEqual(new PlayerId(3), received);
        }

        [Test]
        public void PlayerLeft_PublishedOnBus_ReachesListenerWithPlayerId()
        {
            var bus = new EventBus();
            var left = new List<PlayerId>();
            bus.Subscribe<PlayerLeft>(e => left.Add(e.Player));

            bus.Publish(new PlayerLeft(new PlayerId(2)));

            CollectionAssert.AreEqual(new[] { new PlayerId(2) }, left);
        }

        [Test]
        public void HostDisconnected_PublishedOnBus_CallsListener()
        {
            var bus = new EventBus();
            var calls = 0;
            bus.Subscribe<HostDisconnected>(_ => calls++);

            bus.Publish(new HostDisconnected());

            Assert.AreEqual(1, calls);
        }

        [Test]
        public void JoinAndLeave_AreSeparateEvents()
        {
            var bus = new EventBus();
            var joins = 0;
            var leaves = 0;
            bus.Subscribe<PlayerJoined>(_ => joins++);
            bus.Subscribe<PlayerLeft>(_ => leaves++);

            bus.Publish(new PlayerJoined(new PlayerId(1)));

            Assert.AreEqual(1, joins);
            Assert.AreEqual(0, leaves);
        }

        [Test]
        public void PlayerId_WithSameValue_IsEqual()
        {
            Assert.AreEqual(new PlayerId(5), new PlayerId(5));
            Assert.AreNotEqual(new PlayerId(5), new PlayerId(6));
            Assert.AreEqual(new PlayerId(5).GetHashCode(), new PlayerId(5).GetHashCode());
        }

        [Test]
        public void SaveBlobStore_ReceivesBytesFromSource()
        {
            // Arrange: host tarafı bayt verir, istemci tarafı saklar (docs/16: ağ yalnızca taşır).
            var source = new FakeSaveSource(new byte[] { 1, 2, 3 });
            var store = new FakeSaveStore();

            // Act
            store.StoreReceived(source.GetLatestSave());

            // Assert
            CollectionAssert.AreEqual(new byte[] { 1, 2, 3 }, store.Stored);
        }

        private sealed class FakeSaveSource : ISaveBlobSource
        {
            private readonly byte[] _bytes;

            public FakeSaveSource(byte[] bytes)
            {
                _bytes = bytes;
            }

            public byte[] GetLatestSave() => _bytes;
        }

        private sealed class FakeSaveStore : ISaveBlobStore
        {
            public byte[] Stored { get; private set; }

            public void StoreReceived(byte[] saveBytes)
            {
                Stored = saveBytes;
            }
        }
    }
}
