using FishNet.Managing;
using UnityEngine;

namespace MrWashee.Networking
{
    /// <summary>Host'ta <see cref="SessionServicesConfig"/>'teki servisleri global olarak doğurur.</summary>
    public static class SessionServices
    {
        public static void SpawnAll(NetworkManager manager, SessionServicesConfig config)
        {
            if (manager == null || config == null || !manager.IsServerStarted)
            {
                return;
            }

            foreach (var prefab in config.Services)
            {
                if (prefab == null)
                {
                    continue;
                }

                var service = Object.Instantiate(prefab);
                // Global: sahne değişse de yaşar ve her istemciye görünür (lobi + mekan).
                service.SetIsGlobal(true);
                manager.ServerManager.Spawn(service);
            }
        }
    }
}
