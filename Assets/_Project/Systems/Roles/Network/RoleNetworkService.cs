using System;
using System.Collections.Generic;
using FishNet.Connection;
using FishNet.Managing.Server;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using FishNet.Transporting;
using MrWashee.Shared;

namespace MrWashee.Roles
{
    /// <summary>
    /// Rol seçiminin ağ tarafı ve <see cref="IRoleService"/>'in oyundaki uygulaması.
    /// Kararı host'taki <see cref="RoleAssignments"/> verir; sonuç <c>SyncDictionary</c> ile herkese gider,
    /// her makinede aynı sorgu aynı cevabı verir. İstemci yalnızca istek yollar (docs/08).
    /// </summary>
    public sealed class RoleNetworkService : NetworkBehaviour, IRoleService
    {
        /// <summary>Oyuncu kimliği → rol (sayı). Yalnızca host yazar.</summary>
        private readonly SyncDictionary<int, int> _roles = new SyncDictionary<int, int>();

        /// <summary>FishNet bağlantı numarası → oyuncu kimliği. İstemci kendi kimliğini buradan bilir. Yalnızca host yazar.</summary>
        private readonly SyncDictionary<int, int> _connectionPlayers = new SyncDictionary<int, int>();

        private readonly RoleAssignments _assignments = new RoleAssignments();
        private readonly List<RoleId> _empty = new List<RoleId>();

        /// <summary>
        /// Bağlantıdan oturumdaki oyuncu kimliği. Atanmazsa sahnedeki <see cref="ISessionDirectoryProvider"/>
        /// (Networking'in <c>LobbyController</c>'ı) kullanılır; o da yoksa FishNet bağlantı numarası.
        /// </summary>
        public Func<NetworkConnection, PlayerId> PlayerIdResolver { get; set; }

        /// <summary>Host'ta rol değişince (olayları EventBus'a yayınlamak için).</summary>
        public event Action<RoleChanged> ChangedOnServer;

        /// <summary>Herhangi bir makinede rol listesi değişti (lobi ekranı yenilenir).</summary>
        public event Action RolesUpdated;

        /// <summary>Bu istemcinin isteği reddedildi (rol dolu). Lobi ekranı uyarı gösterir.</summary>
        public event Action<RoleId, ClaimResult> ClaimRejected;

        public IReadOnlyList<RoleId> EmptyRoles
        {
            get
            {
                _empty.Clear();
                foreach (var role in RoleIds.All)
                {
                    if (!TryGetPlayer(role, out _))
                    {
                        _empty.Add(role);
                    }
                }

                return _empty;
            }
        }

        /// <summary>Rol almış oyuncu sayısı.</summary>
        public int AssignedCount => _roles.Count;

        private void Awake()
        {
            _assignments.Changed += OnAssignmentChanged;
            _roles.OnChange += OnRolesChanged;
            _connectionPlayers.OnChange += OnRolesChanged;
        }

        private void OnDestroy()
        {
            _assignments.Changed -= OnAssignmentChanged;
            _roles.OnChange -= OnRolesChanged;
            _connectionPlayers.OnChange -= OnRolesChanged;
        }

        public override void OnStartServer()
        {
            base.OnStartServer();
            ServerManager.OnRemoteConnectionState += OnRemoteConnectionState;
            SceneManager.OnClientLoadedStartScenes += OnClientLoadedStartScenes;
            foreach (var connection in ServerManager.Clients.Values)
            {
                if (connection.LoadedStartScenes(true))
                {
                    OnClientLoadedStartScenes(connection, true);
                }
            }
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            if (ServerManager != null)
            {
                ServerManager.OnRemoteConnectionState -= OnRemoteConnectionState;
            }

            if (SceneManager != null)
            {
                SceneManager.OnClientLoadedStartScenes -= OnClientLoadedStartScenes;
            }
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            RolesUpdated?.Invoke();
        }

        /// <summary>Bu makinedeki oyuncunun kimliği; host henüz bildirmediyse false.</summary>
        public bool TryGetLocalPlayer(out PlayerId player)
        {
            player = default;
            var local = ClientManager != null ? ClientManager.Connection : null;
            if (local == null || !local.IsValid || !_connectionPlayers.TryGetValue(local.ClientId, out var value))
            {
                return false;
            }

            player = new PlayerId(value);
            return true;
        }

        public RoleId GetRole(PlayerId player) => _roles.TryGetValue(player.Value, out var role) ? (RoleId)role : RoleId.None;

        public bool TryGetPlayer(RoleId role, out PlayerId player)
        {
            foreach (var pair in _roles)
            {
                if (pair.Value == (int)role)
                {
                    player = new PlayerId(pair.Key);
                    return true;
                }
            }

            player = default;
            return false;
        }

        public bool CanActAs(PlayerId player, RoleId role)
        {
            var own = GetRole(player);
            if (own == RoleId.None || !RoleIds.IsPlayable(role))
            {
                return false;
            }

            return own == role || (own == RoleId.Bartender && !TryGetPlayer(role, out _));
        }

        /// <summary>Yerel oyuncu bir rol ister (lobi ekranındaki düğme).</summary>
        public void RequestRole(RoleId role) => RequestRoleServer((int)role);

        /// <summary>Yerel oyuncu rolünü bırakır.</summary>
        public void ReleaseRole() => ReleaseRoleServer();

        /// <summary>Host: oyuncu ayrıldı (Networking'in <c>PlayerLeft</c> olayından).</summary>
        [Server]
        public void HandlePlayerLeft(PlayerId player) => _assignments.PlayerLeft(player);

        /// <summary>Host: oyuncu katıldı ya da döndü (<c>PlayerJoined</c>). Eski rolü boşsa geri verilir.</summary>
        [Server]
        public void HandlePlayerJoined(PlayerId player) => _assignments.PlayerJoined(player);

        /// <summary>Host: tüm roller boşalır (kayıt yüklenince, docs/16).</summary>
        [Server]
        public void ClearAll() => _assignments.Clear();

        [ServerRpc(RequireOwnership = false)]
        private void RequestRoleServer(int role, NetworkConnection sender = null)
        {
            var result = _assignments.TryClaim(Resolve(sender), (RoleId)role);
            if (result != ClaimResult.Granted && sender != null)
            {
                NotifyRejected(sender, role, (int)result);
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void ReleaseRoleServer(NetworkConnection sender = null) => _assignments.Release(Resolve(sender));

        [TargetRpc]
        private void NotifyRejected(NetworkConnection target, int role, int result) =>
            ClaimRejected?.Invoke((RoleId)role, (ClaimResult)result);

        private PlayerId Resolve(NetworkConnection connection)
        {
            PlayerId player;
            if (PlayerIdResolver != null)
            {
                player = PlayerIdResolver(connection);
            }
            else if (connection == null)
            {
                return new PlayerId(-1);
            }
            else
            {
                player = SessionDirectoryLookup.Resolve(SessionDirectoryLookup.FindDirectory(), connection.ClientId);
            }

            if (connection != null && IsServerInitialized &&
                (!_connectionPlayers.TryGetValue(connection.ClientId, out var known) || known != player.Value))
            {
                _connectionPlayers[connection.ClientId] = player.Value;
            }

            return player;
        }

        /// <summary>Host: oyuncu bağlandı ya da döndü; kimliği kaydedilir, eski rolü boşsa geri verilir (docs/16).</summary>
        private void OnClientLoadedStartScenes(NetworkConnection connection, bool asServer)
        {
            if (asServer)
            {
                _assignments.PlayerJoined(Resolve(connection));
            }
        }

        /// <summary>Host: oyuncu ayrıldı; rolü boşalır.</summary>
        private void OnRemoteConnectionState(NetworkConnection connection, RemoteConnectionStateArgs args)
        {
            if (args.ConnectionState != RemoteConnectionState.Stopped ||
                !_connectionPlayers.TryGetValue(connection.ClientId, out var value))
            {
                return;
            }

            _connectionPlayers.Remove(connection.ClientId);
            _assignments.PlayerLeft(new PlayerId(value));
        }

        private void OnAssignmentChanged(RoleChanged change)
        {
            if (change.NewRole == RoleId.None)
            {
                _roles.Remove(change.Player.Value);
            }
            else
            {
                _roles[change.Player.Value] = (int)change.NewRole;
            }

            ChangedOnServer?.Invoke(change);
        }

        private void OnRolesChanged(SyncDictionaryOperation op, int key, int value, bool asServer) => RolesUpdated?.Invoke();
    }
}
