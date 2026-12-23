namespace MrWashee.Venue
{
    /// <summary>
    /// Duvar yıkılınca açılan odalar (docs/26 §3, #143). Kayıtta oda id'si durur (<c>state.venue.rooms</c>), duvarın konumu değil.
    /// Oda kökü (<see cref="RoomObjectName"/>) odanın prefab'ında kapalı durur; yıkılan duvar parçası <see cref="WallObjectName"/>.
    /// İkisini Venue kurulumu (<c>VenueLayoutSetup</c>) kurar.
    /// </summary>
    public static class VenueRooms
    {
        /// <summary>
        /// Gazinonun arka-sağ bölümü (3. masa ve CCTV yeri, #155): mekan küçük başlar, bu bölüm L biçimli ara duvarla kapalıdır.
        /// Bar ve ona giden sol koridor hep açıktır.
        /// </summary>
        public const string CasinoBack = "room.casino_back";

        /// <summary>
        /// Çamaşırhanenin arka-sol bölümü (bekleme köşesi, #155): L biçimli ara duvarla kapalı başlar. Tezgahın arkası hep açıktır.
        /// </summary>
        public const string LaundromatLeft = "room.laundromat_left";

        /// <summary>Gazino genişletme: gazinonun sağ duvarının arkası.</summary>
        public const string CasinoExtension = "room.casino_ext";

        private const string Prefix = "room.";

        /// <summary>Odanın sahnedeki kökü (kapalı durur, açılınca etkinleşir).</summary>
        public static string RoomObjectName(string roomId) => "Room_" + Short(roomId);

        /// <summary>Yıkılan duvar parçası (oda açılınca kapanır).</summary>
        public static string WallObjectName(string roomId) => "Wall_Breakable_" + Short(roomId);

        private static string Short(string roomId) =>
            !string.IsNullOrEmpty(roomId) && roomId.StartsWith(Prefix) ? roomId.Substring(Prefix.Length) : roomId ?? string.Empty;
    }
}
