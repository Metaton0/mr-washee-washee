using System;
using MrWashee.Shared;

namespace MrWashee.Networking
{
    /// <summary>
    /// <see cref="ISessionDirectory"/>'nin uygulaması: bağlantı numarası → platform kimliği → oturum oyuncusu.
    /// Host'un kendi istemcisi host oyuncusudur. Düz C#; FishNet'e bağlanan iki fonksiyonla kurulur (test edilebilir).
    /// </summary>
    public sealed class SessionDirectory : ISessionDirectory
    {
        public delegate bool PlatformIdLookup(int connectionId, out ulong platformId);

        private readonly SessionCoordinator _session;
        private readonly Func<int, bool> _isLocalClient;
        private readonly PlatformIdLookup _platformId;

        public SessionDirectory(SessionCoordinator session, Func<int, bool> isLocalClient, PlatformIdLookup platformId)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _isLocalClient = isLocalClient ?? throw new ArgumentNullException(nameof(isLocalClient));
            _platformId = platformId ?? throw new ArgumentNullException(nameof(platformId));
        }

        /// <summary>FishNet arka ucuyla kurar.</summary>
        public static SessionDirectory For(SessionCoordinator session, FishNetBackend backend) =>
            new SessionDirectory(session, backend.IsLocalClient, backend.TryGetPlatformId);

        public int PlayerCount => _session.PlayerCount;

        public bool TryGetPlayerId(int connectionId, out PlayerId player)
        {
            player = default;
            if (_session.State != SessionState.Hosting)
            {
                return false;
            }

            if (_isLocalClient(connectionId))
            {
                player = _session.HostPlayer;
                return true;
            }

            return _platformId(connectionId, out var key) && _session.TryGetPlayer(key, out player);
        }
    }
}
