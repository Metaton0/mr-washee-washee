using Newtonsoft.Json.Linq;

namespace MrWashee.Save
{
    /// <summary>
    /// v3 → v4 (#155, docs/26 §1): mekan artık küçük başlar, gazinonun arka bölümü (<c>room.casino_back</c>) build modunda
    /// açılır. Eski kayıtlarda gazino baştan büyüktü: bu oda açık yazılır (<c>state.venue.rooms</c>'a eklenir), oyuncunun
    /// gördüğü mekan küçülmez. Oda zaten varsa ya da <c>state.venue</c> başka biçimdeyse yalnızca eksik olan eklenir.
    /// </summary>
    public sealed class SaveV3ToV4 : ISaveMigration
    {
        public const string VenueKey = "venue";
        public const string RoomsKey = "rooms";

        /// <summary>Venue'nun <c>VenueRooms.CasinoBack</c>'i ile aynı (Save, Venue'ye bağlanmasın diye metin).</summary>
        public const string CasinoBackRoom = "room.casino_back";

        public int FromVersion => 3;

        public void Migrate(JObject root) => OpenRoom(root, CasinoBackRoom);

        /// <summary>Odayı <c>state.venue.rooms</c>'a açık yazar; zaten yazılıysa dokunmaz.</summary>
        internal static void OpenRoom(JObject root, string roomId)
        {
            if (!(root["state"] is JObject state))
            {
                state = new JObject();
                root["state"] = state;
            }

            if (!(state[VenueKey] is JObject venue))
            {
                venue = new JObject();
                state[VenueKey] = venue;
            }

            if (!(venue[RoomsKey] is JArray rooms))
            {
                rooms = new JArray();
                venue[RoomsKey] = rooms;
            }

            foreach (var room in rooms)
            {
                if (room.Type == JTokenType.String && (string)room == roomId)
                {
                    return;
                }
            }

            rooms.Add(roomId);
        }
    }
}
