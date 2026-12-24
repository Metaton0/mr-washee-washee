namespace MrWashee.Networking
{
    /// <summary>Lobiden mekana geçişin kuralları. Düz C#.</summary>
    public static class GameStartRules
    {
        /// <summary>
        /// "Oyunu başlat" yalnızca host'ta, oturum açıkken, host'un kendi istemcisi de bağlıyken ve oyun henüz başlamamışken
        /// çalışır. Kendi istemcisi bağlı olmayan host mekana oyuncusuz ve kamerasız girer (siyah ekran).
        /// </summary>
        public static bool CanStart(bool isHost, bool sessionOpen, bool ownClientReady, bool alreadyStarted) =>
            isHost && sessionOpen && ownClientReady && !alreadyStarted;

        /// <summary>Host'un kendi istemcisi, biz oturumu kapatmadan durduysa oturum oynanamaz.</summary>
        public static bool IsOwnClientLost(bool isHost, bool sessionOpen, bool clientStopped) =>
            isHost && sessionOpen && clientStopped;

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
