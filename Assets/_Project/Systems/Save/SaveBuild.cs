namespace MrWashee.Save
{
    /// <summary>
    /// Kaydın hangi sürümde alındığı (docs/19 <c>build</c> alanı). Tam sürüm iki türü de açar,
    /// demo yalnızca demo kaydını açar.
    /// </summary>
    public static class SaveBuild
    {
        public const string Demo = "demo";
        public const string Full = "full";

        public static bool IsKnown(string build) => build == Demo || build == Full;

        /// <summary><paramref name="gameBuild"/> sürümündeki oyun <paramref name="saveBuild"/> kaydını açabilir mi.</summary>
        public static bool CanOpen(string gameBuild, string saveBuild) =>
            IsKnown(saveBuild) && (gameBuild == Full || saveBuild == Demo);
    }
}
