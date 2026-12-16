using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Networking
{
    /// <summary>
    /// Oturumun oyuncu listesini yönetir. Düz C#; yalnızca host oyuncu ekler/çıkarır
    /// (docs/16: gerçek host göçü yok, host düşerse oturum biter).
    /// </summary>
    public sealed class SessionCoordinator : IDisposable
    {
        private readonly SessionRules _rules;
        private readonly EventBus _bus;
        private readonly INetworkBackend _backend;
        private readonly Func<ulong, bool> _isAllowed;
        private readonly Dictionary<ulong, PlayerId> _assigned = new Dictionary<ulong, PlayerId>();
        private readonly HashSet<ulong> _active = new HashSet<ulong>();
        private ulong _hostKey;
        private int _nextId;
        private bool _disposed;

        public SessionState State { get; private set; } = SessionState.Idle;

        /// <summary>Host'un oyuncu kimliği (yalnızca host modunda anlamlı).</summary>
        public PlayerId HostPlayer { get; private set; }

        /// <summary>Oturumdaki oyuncu sayısı (host dahil).</summary>
        public int PlayerCount => State == SessionState.Hosting ? _active.Count + 1 : 0;

        /// <param name="isAllowed">Verilirse yalnızca <c>true</c> dönen kimliklerin bağlantısı kabul edilir (ör. Steam lobisi üyesi).</param>
        public SessionCoordinator(SessionRules rules, EventBus bus, INetworkBackend backend, Func<ulong, bool> isAllowed = null)
        {
            _isAllowed = isAllowed;
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _backend = backend ?? throw new ArgumentNullException(nameof(backend));
            _backend.ClientConnected += OnClientConnected;
            _backend.ClientDisconnected += OnClientDisconnected;
            _backend.HostConnectionLost += OnHostConnectionLost;
        }

        /// <summary>
        /// Host: platform kimliği (Steam) oturumda hangi oyuncu? Host'un kendisi de dahil; yalnızca şu an bağlı olanlar.
        /// </summary>
        public bool TryGetPlayer(ulong platformId, out PlayerId player)
        {
            player = default;
            if (State != SessionState.Hosting)
            {
                return false;
            }

            if (platformId == _hostKey)
            {
                player = HostPlayer;
                return true;
            }

            return _active.Contains(platformId) && _assigned.TryGetValue(platformId, out player);
        }

        public void StartHosting(ulong hostPlatformId)
        {
            if (State != SessionState.Idle)
            {
                throw new InvalidOperationException("Oturum zaten başlatıldı.");
            }

            _hostKey = hostPlatformId;
            HostPlayer = new PlayerId(_nextId++);
            State = SessionState.Hosting;
        }

        public void StartAsClient()
        {
            if (State != SessionState.Idle)
            {
                throw new InvalidOperationException("Oturum zaten başlatıldı.");
            }

            State = SessionState.Client;
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _backend.ClientConnected -= OnClientConnected;
            _backend.ClientDisconnected -= OnClientDisconnected;
            _backend.HostConnectionLost -= OnHostConnectionLost;
        }

        private void OnClientConnected(ulong key)
        {
            if (State != SessionState.Hosting
                || key == _hostKey
                || (_isAllowed != null && !_isAllowed(key))
                || _active.Contains(key)
                || !_rules.CanJoin(PlayerCount))
            {
                _backend.Reject(key);
                return;
            }

            if (!_assigned.TryGetValue(key, out var player))
            {
                player = new PlayerId(_nextId++);
                _assigned[key] = player;
            }

            _active.Add(key);
            _bus.Publish(new PlayerJoined(player));
        }

        private void OnClientDisconnected(ulong key)
        {
            if (State != SessionState.Hosting || !_active.Remove(key))
            {
                return;
            }

            _bus.Publish(new PlayerLeft(_assigned[key]));
        }

        private void OnHostConnectionLost()
        {
            if (State != SessionState.Client)
            {
                return;
            }

            State = SessionState.Ended;
            _bus.Publish(new HostDisconnected());
        }
    }
}
