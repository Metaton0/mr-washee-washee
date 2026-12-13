namespace MrWashee.Shared
{
    /// <summary>
    /// İstemci tarafı: ağdan gelen kaydı kendi diskine saklar. İstemci kaydı değiştirmez, yalnızca saklar;
    /// kayda yalnızca host yazar ([docs/16](../../../../docs/16-baglanti-kopmasi.md)). Uygulayan: <c>Save</c>.
    /// </summary>
    /// <remarks>Öneri: arayüz biçimi (tek bayt dizisi) docs/16 "Ajanlar için kurallar"dan türetildi.</remarks>
    public interface ISaveBlobStore
    {
        /// <summary>Host'tan gelen kaydı olduğu gibi saklar.</summary>
        void StoreReceived(byte[] saveBytes);
    }
}
