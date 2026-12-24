namespace MrWashee.Voice
{
    /// <summary>Mikrofonun ne zaman açılacağı. Düz C#.</summary>
    public static class MicRules
    {
        /// <summary>
        /// Duyacak başka oyuncu yoksa mikrofon açılmaz: tek başına oynayanın mikrofonu dinlenmez ve takılan bir
        /// mikrofon sürücüsü oyunu durduramaz.
        /// </summary>
        public static bool NeedsMic(int connectedPlayers) => connectedPlayers > 1;
    }
}
