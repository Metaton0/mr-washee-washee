using System;
using MrWashee.Shared;

namespace MrWashee.Networking
{
    /// <summary>
    /// Kaydı host'tan istemcilere taşır (docs/16). Kayıt formatını bilmez, yalnızca bayt taşır;
    /// kayda yalnızca host yazar, istemci olduğu gibi saklar. Düz C#.
    /// </summary>
    public sealed class SaveBlobTransfer : IDisposable
    {
        private readonly ISaveBlobSource _source;
        private readonly ISaveBlobStore _store;
        private readonly ISaveBlobChannel _channel;
        private readonly bool _isHost;
        private readonly int _maxBytes;

        /// <summary>Alınan mesaj reddedildi (neden ile). Günlük/hata gösterimi için.</summary>
        public event Action<SaveBlobResult> Rejected;

        public SaveBlobTransfer(
            ISaveBlobSource source,
            ISaveBlobStore store,
            ISaveBlobChannel channel,
            bool isHost,
            int maxBytes)
        {
            if (maxBytes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBytes), "En büyük boyut en az 1 bayt olmalı.");
            }

            _source = source ?? throw new ArgumentNullException(nameof(source));
            _store = store ?? throw new ArgumentNullException(nameof(store));
            _channel = channel ?? throw new ArgumentNullException(nameof(channel));
            _isHost = isHost;
            _maxBytes = maxBytes;
            _channel.Received += OnReceived;
        }

        /// <summary>Host: <c>Save</c>'in son kaydını tüm istemcilere gönderir.</summary>
        public SaveBlobResult PublishLatest() => PublishLatest(_channel.SendToAll);

        /// <summary>Hazır olan istemciye aynı sürüm ve boyut kurallarıyla tek kopya yollar.</summary>
        public SaveBlobResult PublishLatest(Action<byte, byte[]> send)
        {
            if (!_isHost)
            {
                return SaveBlobResult.NotHost;
            }

            var bytes = _source.GetLatestSave();
            if (bytes == null || bytes.Length == 0)
            {
                return SaveBlobResult.NoSave;
            }

            if (bytes.Length > _maxBytes)
            {
                return SaveBlobResult.TooLarge;
            }

            send(SaveBlobProtocol.Version, bytes);
            return SaveBlobResult.Sent;
        }

        public void Dispose() => _channel.Received -= OnReceived;

        private void OnReceived(byte version, byte[] data)
        {
            if (_isHost)
            {
                return; // Host'un kendi istemcisi: kayıt zaten onda.
            }

            if (version != SaveBlobProtocol.Version)
            {
                Rejected?.Invoke(SaveBlobResult.UnknownVersion);
                return;
            }

            if (data == null || data.Length == 0)
            {
                Rejected?.Invoke(SaveBlobResult.NoSave);
                return;
            }

            if (data.Length > _maxBytes)
            {
                Rejected?.Invoke(SaveBlobResult.TooLarge);
                return;
            }

            _store.StoreReceived((byte[])data.Clone());
        }
    }
}
