using System;

namespace MrWashee.Networking
{
    /// <summary>Kayıt baytlarını güvenilir kanaldan taşıyan katman (FishNet uygulaması ayrı; testlerde sahte).</summary>
    public interface ISaveBlobChannel
    {
        /// <summary>Host: bayt dizisini tüm istemcilere gönderir.</summary>
        void SendToAll(byte version, byte[] data);

        /// <summary>İstemci: host'tan mesaj geldi.</summary>
        event Action<byte, byte[]> Received;
    }
}
