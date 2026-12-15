using System;
using System.Collections.Generic;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Networking.Tests
{
    public class SessionDirectoryTests
    {
        private const ulong HostKey = 1000;
        private const int HostConnection = 0;

        private sealed class FakeBackend : INetworkBackend
        {
            public event Action<ulong> ClientConnected;
            public event Action<ulong> ClientDisconnected;
            public event Action HostConnectionLost;

            public void Reject(ulong platformId) { }

            public void Connect(ulong key) => ClientConnected?.Invoke(key);

            public void Disconnect(ulong key) => ClientDisconnected?.Invoke(key);

            public void LoseHost() => HostConnectionLost?.Invoke();
        }

        private FakeBackend _backend;
        private SessionCoordinator _session;
        private Dictionary<int, ulong> _keys;
        private SessionDirectory _directory;

        [SetUp]
        public void SetUp()
        {
            _backend = new FakeBackend();
            _session = new SessionCoordinator(new SessionRules(5), new EventBus(), _backend);
            _keys = new Dictionary<int, ulong>();
            _directory = new SessionDirectory(_session, id => id == HostConnection, _keys.TryGetValue);
        }

        [TearDown]
        public void TearDown() => _session.Dispose();

        private void Connect(int connectionId, ulong key)
        {
            _keys[connectionId] = key;
            _backend.Connect(key);
        }

        [Test]
        public void HostsOwnClient_IsHostPlayer()
        {
            _session.StartHosting(HostKey);

            Assert.IsTrue(_directory.TryGetPlayerId(HostConnection, out var player));
            Assert.AreEqual(_session.HostPlayer, player);
        }

        [Test]
        public void RemoteClient_MapsToItsSessionPlayer()
        {
            _session.StartHosting(HostKey);
            Connect(7, 2001);
            Connect(9, 2002);

            Assert.IsTrue(_directory.TryGetPlayerId(7, out var first));
            Assert.IsTrue(_directory.TryGetPlayerId(9, out var second));
            Assert.AreNotEqual(first, second);
            Assert.AreNotEqual(_session.HostPlayer, first);
        }

        [Test]
        public void RejoiningPlayer_GetsSameIdOnNewConnection()
        {
            _session.StartHosting(HostKey);
            Connect(7, 2001);
            _directory.TryGetPlayerId(7, out var before);

            _backend.Disconnect(2001);
            Assert.IsFalse(_directory.TryGetPlayerId(7, out _));

            Connect(12, 2001);
            Assert.IsTrue(_directory.TryGetPlayerId(12, out var after));
            Assert.AreEqual(before, after);
        }

        [Test]
        public void UnknownConnection_IsNotFound()
        {
            _session.StartHosting(HostKey);
            Assert.IsFalse(_directory.TryGetPlayerId(42, out _));
        }

        [Test]
        public void OnClient_DirectoryAnswersNothing()
        {
            _session.StartAsClient();
            Assert.IsFalse(_directory.TryGetPlayerId(HostConnection, out _));
        }

        [Test]
        public void PlayerCount_FollowsSession()
        {
            _session.StartHosting(HostKey);
            Connect(7, 2001);
            Assert.AreEqual(2, _directory.PlayerCount);
        }
    }
}
