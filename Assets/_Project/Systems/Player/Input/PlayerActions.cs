namespace MrWashee.Player
{
    /// <summary>
    /// <c>MrWasheeControls.inputactions</c> içindeki action map ve action adları (docs/21).
    /// Kodda tuş adı yazılmaz, her zaman bu adlar kullanılır. Ad değişirse test kırılır.
    /// </summary>
    public static class PlayerActions
    {
        public const string AssetPath = "Assets/_Project/Systems/Player/Input/MrWasheeControls.inputactions";

        public const string PlayerMap = "Player";
        public const string DeviceMap = "Device";
        public const string MenuMap = "Menu";

        public const string Move = "Move";
        public const string Look = "Look";
        public const string Run = "Run";
        public const string Jump = "Jump";
        public const string Crouch = "Crouch";
        public const string Interact = "Interact";
        public const string Punch = "Punch";
        public const string Push = "Push";
        public const string Notebook = "Notebook";
        public const string PushToTalk = "PushToTalk";
        public const string Pause = "Pause";

        /// <summary>Fare tekerleği: seçenek listesinde satır değiştirir.</summary>
        public const string Scroll = "Scroll";

        /// <summary>Player map'inde bulunması gereken tüm action'lar.</summary>
        public static readonly string[] PlayerMapActions =
        {
            Move, Look, Run, Jump, Crouch, Interact, Punch, Push, Notebook, PushToTalk, Pause, Scroll,
        };

        public const string DeviceExit = "Exit";
        public const string DevicePrevious = "Previous";
        public const string DeviceNext = "Next";
        public const string DeviceSelect = "Select";
        public const string DeviceSlot1 = "Slot1";
        public const string DeviceSlot2 = "Slot2";
        public const string DeviceSlot3 = "Slot3";

        /// <summary>Device map'i: monitör/kasa kullanırken (docs/21, CCTV ve yazar kasa).</summary>
        public static readonly string[] DeviceMapActions =
        {
            DeviceExit, DevicePrevious, DeviceNext, DeviceSelect, DeviceSlot1, DeviceSlot2, DeviceSlot3,
        };

        public const string MenuBack = "Back";

        public static readonly string[] MenuMapActions = { MenuBack };
    }
}
