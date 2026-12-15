using System;
using FishNet.Broadcast;
using FishNet.Managing;
using FishNet.Transporting;

namespace MrWashee.Networking
{
    /// <summary>Kayıt baytı mesajı (FishNet Broadcast). Sürüm + ham bayt dizisi; kayıt formatını bilmez.</summary>
    public struct SaveBlobBroadcast : IBroadcast
    {
        public byte Version;
        public byte[] Data;
    }

    /// <summary><see cref="ISaveBlobChannel"/>'in FishNet uygulaması: host'tan tüm istemcilere güvenilir kanal.</summary>
    public sealed class FishNetSaveChannel : ISaveBlobChannel, IDisposable
    {
        private readonly NetworkManager _manager;

        public event Action<byte, byte[]> Received;

        public FishNetSaveChannel(NetworkManager manager)
        {
            _manager = manager ?? throw new ArgumentNullException(nameof(manager));
            _manager.ClientManager.RegisterBroadcast<SaveBlobBroadcast>(OnBroadcast);
        }

        public void SendToAll(byte version, byte[] data)
        {
            if (!_manager.IsServerStarted)
            {
                return;
            }

            _manager.ServerManager.Broadcast(new SaveBlobBroadcast { Version = version, Data = data }, true, Channel.Reliable);
        }

        public void Dispose() => _manager.ClientManager.UnregisterBroadcast<SaveBlobBroadcast>(OnBroadcast);

        private void OnBroadcast(SaveBlobBroadcast message, Channel channel) => Received?.Invoke(message.Version, message.Data);
    }
}
