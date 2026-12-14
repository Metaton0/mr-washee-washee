using System;

namespace MrWashee.Networking
{
    /// <summary>
    /// Ağ taşıma katmanının soyutlaması. FishNet/Steam uygulaması ayrı bir PR'da gelir;
    /// testler sahte bir uygulama kullanır. İstemci anahtarı (platformId) Steam kimliğidir.
    /// </summary>
    public interface INetworkBackend
    {
        /// <summary>Host tarafında: bir istemci bağlandı.</summary>
        event Action<ulong> ClientConnected;

        /// <summary>Host tarafında: bir istemci ayrıldı.</summary>
        event Action<ulong> ClientDisconnected;

        /// <summary>İstemci tarafında: host bağlantısı koptu.</summary>
        event Action HostConnectionLost;

        /// <summary>Host tarafında: bir istemcinin bağlantısını reddeder (oturum dolu vb.).</summary>
        void Reject(ulong platformId);
    }
}
