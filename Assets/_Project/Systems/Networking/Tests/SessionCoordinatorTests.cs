using System;
using System.Collections.Generic;
using NUnit.Framework;
using MrWashee.Shared;

namespace MrWashee.Networking.Tests
{
    public class SessionCoordinatorTests
    {
        private const ulong HostKey = 1000;

        private sealed class FakeBackend : INetworkBackend
        {
            public readonly List<ulong> Rejected = new List<ulong>();

            public event Action<ulong> ClientConnected;
            public event Action<ulong> ClientDisconnected;
            public event Action HostConnectionLost;

            public void Reject(ulong platformId) => Rejected.Add(platformId);

            public void Connect(ulong key) => ClientConnected?.Invoke(key);

            public void Disconnect(ulong key) => ClientDisconnected?.Invoke(key);

            public void LoseHost() => HostConnectionLost?.Invoke();
        }

        private FakeBackend _backend;
        private EventBus _bus;
        private SessionCoordinator _session;
        private List<PlayerId> _joined;
        private List<PlayerId> _left;
        private int _hostLost;

        [SetUp]
        public void SetUp()
        {
            _backend = new FakeBackend();
            _bus = new EventBus();
            _session = new SessionCoordinator(new SessionRules(5), _bus, _backend);
            _joined = new List<PlayerId>();
            _left = new List<PlayerId>();
            _hostLost = 0;
            _bus.Subscribe<PlayerJoined>(e => _joined.Add(e.Player));
            _bus.Subscribe<PlayerLeft>(e => _left.Add(e.Player));
            _bus.Subscribe<HostDisconnected>(_ => _hostLost++);
        }

        [TearDown]
        public void TearDown()
        {
            _session.Dispose();
        }

        [Test]
        public void StartHosting_CountsTheHostAsTheFirstPlayer()
        {
            _session.StartHosting(HostKey);

            Assert.AreEqual(SessionState.Hosting, _session.State);
            Assert.AreEqual(1, _session.PlayerCount);
            Assert.AreEqual(new PlayerId(0), _session.HostPlayer);
        }

        [Test]
        public void ClientConnected_WhileHosting_PublishesPlayerJoined()
        {
            _session.StartHosting(HostKey);

            _backend.Connect(2001);

            Assert.AreEqual(2, _session.PlayerCount);
            Assert.AreEqual(1, _joined.Count);
            Assert.AreEqual(0, _backend.Rejected.Count);
        }

        [Test]
        public void ClientConnected_WhenFull_IsRejectedWithoutEvent()
        {
            _session.StartHosting(HostKey);
            for (ulong key = 2001; key <= 2004; key++)
            {
                _backend.Connect(key);
            }

            _backend.Connect(2005);

            Assert.AreEqual(5, _session.PlayerCount);
            Assert.AreEqual(4, _joined.Count);
            CollectionAssert.AreEqual(new ulong[] { 2005 }, _backend.Rejected);
        }

        [Test]
        public void ClientDisconnected_PublishesPlayerLeft_AndFreesTheSlot()
        {
            _session.StartHosting(HostKey);
            _backend.Connect(2001);
            var player = _joined[0];

            _backend.Disconnect(2001);

            Assert.AreEqual(1, _session.PlayerCount);
            CollectionAssert.AreEqual(new[] { player }, _left);
        }

        [Test]
        public void Rejoin_WithTheSameKey_GetsTheSamePlayerId()
        {
            _session.StartHosting(HostKey);
            _backend.Connect(2001);
            var first = _joined[0];
            _backend.Disconnect(2001);

            _backend.Connect(2001);

            Assert.AreEqual(2, _joined.Count);
            Assert.AreEqual(first, _joined[1]);
        }

        [Test]
        public void NewPlayers_GetDistinctPlayerIds()
        {
            _session.StartHosting(HostKey);

            _backend.Connect(2001);
            _backend.Connect(2002);

            Assert.AreNotEqual(_joined[0], _joined[1]);
            Assert.AreNotEqual(_session.HostPlayer, _joined[0]);
        }

        [Test]
        public void ClientConnected_WhileAlreadyActive_IsRejected()
        {
            _session.StartHosting(HostKey);
            _backend.Connect(2001);

            _backend.Connect(2001);

            Assert.AreEqual(1, _joined.Count);
            CollectionAssert.AreEqual(new ulong[] { 2001 }, _backend.Rejected);
        }

        [Test]
        public void ClientConnected_WithTheHostKey_IsRejected()
        {
            _session.StartHosting(HostKey);

            _backend.Connect(HostKey);

            Assert.AreEqual(0, _joined.Count);
            CollectionAssert.AreEqual(new ulong[] { HostKey }, _backend.Rejected);
        }

        [Test]
        public void ClientDisconnected_ForUnknownKey_IsIgnored()
        {
            _session.StartHosting(HostKey);

            _backend.Disconnect(9999);

            Assert.AreEqual(0, _left.Count);
            Assert.AreEqual(1, _session.PlayerCount);
        }

        [Test]
        public void ClientConnected_FromOutsideTheAllowedSet_IsRejected()
        {
            _session.Dispose();
            _session = new SessionCoordinator(new SessionRules(5), _bus, _backend, key => key == 2001);
            _session.StartHosting(HostKey);

            _backend.Connect(2002);
            _backend.Connect(2001);

            Assert.AreEqual(1, _joined.Count);
            CollectionAssert.AreEqual(new ulong[] { 2002 }, _backend.Rejected);
        }

        [Test]
        public void ClientConnected_BeforeHosting_IsRejected()
        {
            _backend.Connect(2001);

            Assert.AreEqual(0, _joined.Count);
            CollectionAssert.AreEqual(new ulong[] { 2001 }, _backend.Rejected);
        }

        [Test]
        public void HostConnectionLost_OnClient_PublishesHostDisconnectedAndEndsSession()
        {
            _session.StartAsClient();

            _backend.LoseHost();

            Assert.AreEqual(1, _hostLost);
            Assert.AreEqual(SessionState.Ended, _session.State);
            Assert.AreEqual(0, _session.PlayerCount);
        }

        [Test]
        public void HostConnectionLost_OnTheHost_IsIgnored()
        {
            _session.StartHosting(HostKey);

            _backend.LoseHost();

            Assert.AreEqual(0, _hostLost);
            Assert.AreEqual(SessionState.Hosting, _session.State);
        }

        [Test]
        public void StartHosting_Twice_Throws()
        {
            _session.StartHosting(HostKey);

            Assert.Throws<InvalidOperationException>(() => _session.StartHosting(HostKey));
        }

        [Test]
        public void Dispose_StopsListeningToTheBackend()
        {
            _session.StartHosting(HostKey);
            _session.Dispose();

            _backend.Connect(2001);

            Assert.AreEqual(0, _joined.Count);
            Assert.AreEqual(0, _backend.Rejected.Count);
        }

        [Test]
        public void TryGetPlayer_HostAndActiveClientsOnly()
        {
            _session.StartHosting(HostKey);
            _backend.Connect(2001);

            Assert.IsTrue(_session.TryGetPlayer(HostKey, out var host));
            Assert.AreEqual(_session.HostPlayer, host);
            Assert.IsTrue(_session.TryGetPlayer(2001, out var client));
            Assert.AreEqual(_joined[0], client);

            _backend.Disconnect(2001);
            Assert.IsFalse(_session.TryGetPlayer(2001, out _));
            Assert.IsFalse(_session.TryGetPlayer(9999, out _));
        }

        [Test]
        public void TryGetPlayer_NotHosting_False()
        {
            _session.StartAsClient();
            Assert.IsFalse(_session.TryGetPlayer(HostKey, out _));
        }
    }
}
