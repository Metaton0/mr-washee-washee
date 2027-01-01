using UnityEngine;

namespace MrWashee.Shared
{
    /// <summary>
    /// Bu makinedeki oyuncunun numarası ve rolü (yalnızca ekranda ne görüneceğini seçmek için; karar her zaman host'un).
    /// Sahnedeki sağlayıcıları bir kez bulup saklar.
    /// </summary>
    public static class LocalPlayerInfo
    {
        private const float RetrySeconds = 1f;

        private static MonoBehaviour _provider;
        private static MonoBehaviour _roles;
        private static float _retryAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            _provider = null;
            _roles = null;
            _retryAt = 0f;
        }

        /// <summary>Sahnedeki rol servisi; yoksa null.</summary>
        public static IRoleService Roles
        {
            get
            {
                Find();
                return _roles != null ? (IRoleService)_roles : null;
            }
        }

        /// <param name="connectionId">Yerel bağlantının numarası.</param>
        public static PlayerId IdOf(int connectionId)
        {
            Find();
            return SessionDirectoryLookup.Resolve(_provider != null ? ((ISessionDirectoryProvider)_provider).Directory : null, connectionId);
        }

        private static void Find()
        {
            if ((_provider != null && _roles != null) || Time.unscaledTime < _retryAt)
            {
                return;
            }

            _retryAt = Time.unscaledTime + RetrySeconds;
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (behaviour is ISessionDirectoryProvider)
                {
                    _provider = behaviour;
                }

                if (behaviour is IRoleService)
                {
                    _roles = behaviour;
                }
            }
        }
    }
}
