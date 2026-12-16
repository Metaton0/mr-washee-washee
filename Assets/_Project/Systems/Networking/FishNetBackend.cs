using System;
using System.Collections.Generic;
using FishNet.Connection;
using FishNet.Managing;
using FishNet.Managing.Server;
using FishNet.Transporting;

namespace MrWashee.Networking
{
    /// <summary>
    /// <see cref="INetworkBackend"/>'in FishNet uygulaması. FishySteamworks bağlantı adresi olarak
    /// Steam kimliğini verir; oturum bu kimlikle oyuncuyu tanır. Host'un kendi istemcisi (clientHost) sayılmaz.
    /// </summary>
    public sealed class FishNetBackend : INetworkBackend, IDisposable
    {
        private readonly NetworkManager _manager;
        private readonly Dictionary<int, ulong> _keyByConnection = new Dictionary<int, ulong>();
        private bool _leaving;

        public event Action<ulong> ClientConnected;
        public event Action<ulong> ClientDisconnected;
        public event Action HostConnectionLost;

        public FishNetBackend(NetworkManager manager)
        {
            _manager = manager ?? throw new ArgumentNullException(nameof(manager));
            _manager.ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
            _manager.ClientManager.OnClientConnectionState += OnClientConnectionState;
        }

        /// <summary>Bilerek ayrılıyoruz: bağlantının kapanması "host koptu" sayılmaz.</summary>
        public void MarkLeaving() => _leaving = true;

        public void Reject(ulong platformId)
        {
            foreach (var pair in _keyByConnection)
            {
                if (pair.Value == platformId && _manager.ServerManager.Clients.TryGetValue(pair.Key, out var connection))
                {
                    connection.Disconnect(true);
                    return;
                }
            }

            // Henüz haritalanmamış bağlantı: adrese göre bul.
            foreach (var connection in _manager.ServerManager.Clients.Values)
            {
                if (TryGetKey(connection, out var key) && key == platformId)
                {
                    connection.Disconnect(true);
                    return;
                }
            }
        }

        /// <summary>Host: bu bağlantı host'un kendi istemcisi mi?</summary>
        public bool IsLocalClient(int connectionId) =>
            _manager.ServerManager.Clients.TryGetValue(connectionId, out var connection) && connection.IsLocalClient;

        /// <summary>Host: bağlantının platform (Steam) kimliği.</summary>
        public bool TryGetPlatformId(int connectionId, out ulong platformId) =>
            _keyByConnection.TryGetValue(connectionId, out platformId);

        public void Dispose()
        {
            if (_manager == null)
            {
                return;
            }

            _manager.ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
            _manager.ClientManager.OnClientConnectionState -= OnClientConnectionState;
        }

        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState == RemoteConnectionState.Started)
            {
                if (connection.IsLocalClient || !TryGetKey(connection, out var key))
                {
                    return;
                }

                _keyByConnection[connection.ClientId] = key;
                ClientConnected?.Invoke(key);
            }
            else if (_keyByConnection.TryGetValue(args.ConnectionId, out var stoppedKey))
            {
                _keyByConnection.Remove(args.ConnectionId);
                ClientDisconnected?.Invoke(stoppedKey);
            }
        }

        private void OnClientConnectionState(ClientConnectionStateArgs args)
        {
            if (args.ConnectionState != LocalConnectionState.Stopped || _manager.IsServerStarted)
            {
                return;
            }

            if (_leaving)
            {
                _leaving = false;
                return;
            }

            HostConnectionLost?.Invoke();
        }

        private static bool TryGetKey(NetworkConnection connection, out ulong key)
        {
            key = 0;
            var address = connection.GetAddress();
            return !string.IsNullOrEmpty(address) && ulong.TryParse(address, out key) && key != 0;
        }
    }
}
