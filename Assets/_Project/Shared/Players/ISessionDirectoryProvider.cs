using UnityEngine;

namespace MrWashee.Shared
{
    /// <summary>
    /// Oturum rehberini (<see cref="ISessionDirectory"/>) veren sahne nesnesi. <c>Networking</c>'in
    /// <c>LobbyController</c>'ı uygular; Player ve Roles onu bu arayüzle bulur, Networking'e bağlanmaz.
    /// Oturum yokken (ör. ağsız "Mekanı gez") <see cref="Directory"/> null olur.
    /// </summary>
    public interface ISessionDirectoryProvider
    {
        ISessionDirectory Directory { get; }
    }

    /// <summary>
    /// Bağlantı numarasından oyuncu kimliği: rehber varsa ondan, yoksa bağlantı numarasının kendisi.
    /// </summary>
    public static class SessionDirectoryLookup
    {
        /// <summary>Düz C#: rehber kimliği bilmiyorsa ya da yoksa bağlantı numarasına düşer.</summary>
        public static PlayerId Resolve(ISessionDirectory directory, int connectionId)
        {
            if (directory != null && directory.TryGetPlayerId(connectionId, out var player))
            {
                return player;
            }

            return new PlayerId(connectionId);
        }

        /// <summary>Yüklü sahnelerdeki ilk sağlayıcının rehberi; yoksa null. Sık çağrılmamalı (sahneyi tarar).</summary>
        public static ISessionDirectory FindDirectory()
        {
            foreach (var behaviour in Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (behaviour is ISessionDirectoryProvider provider && provider.Directory != null)
                {
                    return provider.Directory;
                }
            }

            return null;
        }
    }
}
