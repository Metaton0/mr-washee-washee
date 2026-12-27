namespace MrWashee.Venue
{
    /// <summary>
    /// Mekan prefab'larındaki boş yer işaretlerinin (Transform) adları. Diğer sistemler bu adlarla bulur;
    /// hepsi prefab kökünün altındaki <see cref="Root"/> nesnesinin çocuklarıdır.
    /// </summary>
    public static class VenueAnchors
    {
        /// <summary>Yer işaretlerinin toplandığı çocuk nesne.</summary>
        public const string Root = "Anchors";

        // Çamaşırhane (Laundromat.prefab)
        public const string EntranceDoor = "EntranceDoor";
        public const string CounterWorker = "CounterWorker";
        public const string CounterCustomer = "CounterCustomer";
        public const string PasswordNote = "PasswordNote";
        public const string CurtainPassage = "CurtainPassage";
        public const string MachineSlotPrefix = "MachineSlot_";
        public const string PlayerSpawnPrefix = "PlayerSpawn_";

        /// <summary>Bekleme sandalyesi: minderin zemindeki izdüşümü; ileri yönü oturanın baktığı yön.</summary>
        public const string WaitingChairPrefix = "WaitingChair_";

        // Gazino odası (BackRoom.prefab)
        public const string TableSlotPrefix = "TableSlot_";

        // Bar (Bar.prefab)
        public const string BartenderSpot = "BartenderSpot";
        public const string BarServePoint = "BarServePoint";

        /// <summary>Müşterinin oturduğu bar taburesi; ileri yönü tezgaha bakar.</summary>
        public const string BarStoolPrefix = "BarStool_";

        /// <summary>Numaralı yer adı, 1'den başlar: <c>Numbered(MachineSlotPrefix, 1)</c> → <c>MachineSlot_1</c>.</summary>
        public static string Numbered(string prefix, int number) => prefix + number;
    }
}
