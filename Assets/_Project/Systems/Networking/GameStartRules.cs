namespace MrWashee.Networking
{
    /// <summary>Lobiden mekana geçişin kuralları. Düz C#.</summary>
    public static class GameStartRules
    {
        /// <summary>"Oyunu başlat" yalnızca host'ta, oturum açıkken ve oyun henüz başlamamışken görünür ve çalışır.</summary>
        public static bool CanStart(bool isHost, bool sessionOpen, bool alreadyStarted) =>
            isHost && sessionOpen && !alreadyStarted;

        /// <summary>
        /// Aktif pencere ESC tuşunu almadıysa ilk basış fareyi bırakır (Player), fare zaten serbestken basılırsa oturumdan çıkılır.
        /// Duraklat menüsü olan sahnede kullanılmaz (<see cref="GameMenu"/>).
        /// </summary>
        public static bool ShouldLeaveOnEscape(bool inGame, bool cursorWasFreeBefore, int? frame = null) =>
            inGame && cursorWasFreeBefore && (!frame.HasValue || frame != _windowFrame);

        /// <summary>Bu karenin Esc tuşunu açık bir pencere aldı mı?</summary>
        public static bool IsEscapeClaimed(int frame) => frame == _windowFrame;

        private static int? _windowFrame;

        /// <summary>Pencere Update içinde kapansa da bu karenin Esc tuşu ona aittir.</summary>
        public static void ClaimEscape(int frame) => _windowFrame = frame;
    }
}
