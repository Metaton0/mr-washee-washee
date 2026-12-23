using Newtonsoft.Json.Linq;

namespace MrWashee.Save
{
    /// <summary>
    /// v5 → v6 (#155, docs/26 §1): çamaşırhanenin sol bölümü (<c>room.laundromat_left</c>) artık duvarla kapalı başlar, build
    /// modunda açılır. Eski kayıtlarda orası hep açıktı: oda açık yazılır (<c>state.venue.rooms</c>'a eklenir), oyuncunun gördüğü
    /// mekan küçülmez ve ondan sonraki oda (gazino genişletme) açık kalır.
    /// </summary>
    public sealed class SaveV5ToV6 : ISaveMigration
    {
        /// <summary>Venue'nun <c>VenueRooms.LaundromatLeft</c>'i ile aynı (Save, Venue'ye bağlanmasın diye metin).</summary>
        public const string LaundromatLeftRoom = "room.laundromat_left";

        public int FromVersion => 5;

        public void Migrate(JObject root) => SaveV3ToV4.OpenRoom(root, LaundromatLeftRoom);
    }
}
