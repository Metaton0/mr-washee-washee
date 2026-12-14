using System;

namespace MrWashee.Networking
{
    /// <summary>
    /// Oturumun kabul kuralları (düz C#, Unity'ye bağımlı değil). Şimdilik yalnızca kapasite:
    /// 1-5 oyuncu ([docs/09](../../../../docs/09-ag.md)). Kapasite <see cref="SteamConfig"/>'ten gelir.
    /// </summary>
    public sealed class SessionRules
    {
        /// <summary>Oturumdaki en fazla oyuncu sayısı (host dahil).</summary>
        public int MaxPlayers { get; }

        /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxPlayers"/> 1'den küçükse.</exception>
        public SessionRules(int maxPlayers)
        {
            if (maxPlayers < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxPlayers), "En az 1 oyuncu olmalı.");
            }

            MaxPlayers = maxPlayers;
        }

        /// <summary>Şu an <paramref name="currentPlayers"/> oyuncu varken yeni bir oyuncu katılabilir mi?</summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="currentPlayers"/> negatifse.</exception>
        public bool CanJoin(int currentPlayers)
        {
            if (currentPlayers < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(currentPlayers));
            }

            return currentPlayers < MaxPlayers;
        }
    }
}
