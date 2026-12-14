using Newtonsoft.Json.Linq;

namespace MrWashee.Shared
{
    /// <summary>
    /// Kayda katılan bir sistem ([docs/19](../../../../docs/19-kayit.md#ajanlar-için-kurallar)). <c>Save</c> sistemi
    /// her <see cref="ISaveable"/>'ın durumunu <c>state.&lt;SaveKey&gt;</c> altına yazar; içini bilmez.
    /// Yalnızca host kaydeder; yükleme host'ta yapılır, istemciler durumu ağdan alır.
    /// </summary>
    public interface ISaveable
    {
        /// <summary>
        /// Kayıttaki alt nesnenin adı (ör. <c>economy</c>, <c>suspicion</c>). Sabit metin id'dir: bir kez yayına
        /// çıktıysa değiştirilmez (docs/19 taşınabilirlik kuralı 1).
        /// </summary>
        string SaveKey { get; }

        /// <summary>
        /// Kaydedilecek durumu döner (Newtonsoft ile serileştirilebilir düz nesne). Sayı değil durum kaydedilir:
        /// "CCTV aldı" yazılır, fiyatı yazılmaz (docs/19 kural 5).
        /// </summary>
        object Capture();

        /// <summary>
        /// Kayıttaki durumu geri yükler. Tanımadığı alanı yok sayar, eksik alanı varsayılanla doldurur; kayıtta bu
        /// sistemin alt nesnesi hiç yoksa <paramref name="state"/> <c>null</c> gelir (docs/19 kural 2).
        /// </summary>
        void Restore(JToken state);
    }
}
