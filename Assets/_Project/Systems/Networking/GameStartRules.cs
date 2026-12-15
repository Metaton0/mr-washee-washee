namespace MrWashee.Networking
{
    /// <summary>Lobiden mekana geçişin kuralları. Düz C#.</summary>
    public static class GameStartRules
    {
        /// <summary>"Oyunu başlat" yalnızca host'ta, oturum açıkken ve oyun henüz başlamamışken görünür ve çalışır.</summary>
        public static bool CanStart(bool isHost, bool sessionOpen, bool alreadyStarted) =>
            isHost && sessionOpen && !alreadyStarted;

        /// <summary>
        /// Oyundayken ESC: ilk basış fareyi bırakır (Player), fare zaten serbestken basılırsa oturumdan çıkılır.
        /// &gt; Öneri: duraklat menüsü gelene kadar geçici.
        /// </summary>
        public static bool ShouldLeaveOnEscape(bool inGame, bool cursorWasFreeBefore) => inGame && cursorWasFreeBefore;
    }
}
