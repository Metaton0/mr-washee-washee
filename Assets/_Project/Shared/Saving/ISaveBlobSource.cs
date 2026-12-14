namespace MrWashee.Shared
{
    /// <summary>
    /// Host tarafı: <c>Save</c> sisteminin ağa verdiği, taşınacak son kayıt. <c>Networking</c> bu baytları
    /// güvenilir kanaldan istemcilere yollar; kayıt formatını bilmez ([docs/16](../../../../docs/16-baglanti-kopmasi.md)).
    /// </summary>
    /// <remarks>Öneri: arayüz biçimi (tek bayt dizisi) docs/16 "Ajanlar için kurallar"dan türetildi.</remarks>
    public interface ISaveBlobSource
    {
        /// <summary>Son otomatik kaydın baytları; kayıt yoksa boş dizi.</summary>
        byte[] GetLatestSave();
    }
}
