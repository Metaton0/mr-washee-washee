using System;
using System.IO;
using System.Text;
using MrWashee.Shared;

namespace MrWashee.Save
{
    /// <summary>
    /// <c>Shared</c> kayıt taşıma arayüzlerinin <c>Save</c> tarafı (docs/16 "Kayıt dağıtımı"). Ağ katmanını bilmez:
    /// host'ta <see cref="ISaveBlobSource"/> son kaydın baytlarını verir; istemcide <see cref="ISaveBlobStore"/>
    /// gelen kaydı doğrulayıp kendi diskine yazar. Böylece host düşerse başka bir oyuncu aynı günden devam edebilir.
    /// </summary>
    public sealed class SaveSync : ISaveBlobSource, ISaveBlobStore
    {
        private static readonly Encoding StrictUtf8 = new UTF8Encoding(false, true);

        private readonly SaveStorage _storage;
        private readonly int _maxSaveBytes;
        private byte[] _latest = new byte[0];

        /// <summary>İstemci: gelen kayıt reddedildi (bozuk, geçersiz, büyük…). Log/uyarı için.</summary>
        public event Action<SaveReadStatus> Rejected;

        public SaveSync(SaveStorage storage, int maxSaveBytes)
        {
            if (maxSaveBytes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxSaveBytes));
            }

            _storage = storage ?? throw new ArgumentNullException(nameof(storage));
            _maxSaveBytes = maxSaveBytes;
        }

        /// <summary>Host: kaydı diske yazar ve ağa verilecek son kayıt yapar.</summary>
        public void SaveAsHost(SaveFile file)
        {
            var json = _storage.Write(file);
            _latest = Encoding.UTF8.GetBytes(json);
        }

        /// <summary>Oyun seçilince önceki oturumun ağ kopyasını değiştirir.</summary>
        internal void Select(SaveFile file) =>
            _latest = file == null ? Array.Empty<byte>() : Encoding.UTF8.GetBytes(SaveSerializer.Serialize(file));

        /// <inheritdoc />
        public byte[] GetLatestSave() => (byte[])_latest.Clone();

        /// <inheritdoc />
        /// <remarks>
        /// Ağdan gelen veri güvenilmez: boyut, UTF-8, checksum, sürüm ve <c>runId</c> (klasör adı) doğrulanır;
        /// geçmeyen kayıt yazılmaz. Geçen kayıt host'un yazdığı metinle aynen saklanır, istemci değiştirmez.
        /// </remarks>
        public void StoreReceived(byte[] saveBytes)
        {
            if (saveBytes == null || saveBytes.Length == 0)
            {
                Rejected?.Invoke(SaveReadStatus.Corrupt);
                return;
            }

            if (saveBytes.Length > _maxSaveBytes)
            {
                Rejected?.Invoke(SaveReadStatus.TooLarge);
                return;
            }

            string json;
            try
            {
                json = StrictUtf8.GetString(saveBytes);
            }
            catch (DecoderFallbackException)
            {
                Rejected?.Invoke(SaveReadStatus.Corrupt);
                return;
            }

            var result = SaveSerializer.Read(json, _storage.GameBuild);
            if (result.Status != SaveReadStatus.Ok)
            {
                Rejected?.Invoke(result.Status);
                return;
            }

            try
            {
                _storage.WriteText(result.File.RunId, result.File.Day, json);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException || e is ArgumentException)
            {
                // Ağ katmanına istisna sızmasın; oyun sürer, istemci yalnızca yedeği kaçırır.
                Rejected?.Invoke(SaveReadStatus.WriteFailed);
            }
        }
    }
}
