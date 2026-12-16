using System.Collections.Generic;

namespace MrWashee.Networking
{
    /// <summary>
    /// Bu örnek yerel denemede ne olacak? Multiplayer Play Mode paketi varsa ana Editor / sanal oyuncu ve etiketleri
    /// ondan okunur; paket yoksa tek Editor host olur. Build'de her zaman <see cref="LocalTestRole.None"/>.
    /// </summary>
    public static class LocalMultiplayerTest
    {
        public static LocalTestRole CurrentRole(LocalMultiplayerTestConfig config, bool steamAvailable) =>
            CurrentRole(config != null && config.Enabled, steamAvailable);

        /// <summary>Ayar dosyası olmadan (ör. Player'ın deneme sahnesi): yalnızca açık/kapalı.</summary>
        public static LocalTestRole CurrentRole(bool enabled, bool steamAvailable)
        {
#if UNITY_EDITOR
            return LocalTestRules.Decide(enabled, true, IsMainEditor(), Tags(), steamAvailable);
#else
            return LocalTestRole.None;
#endif
        }

        private static bool IsMainEditor()
        {
#if UNITY_EDITOR && MRWASHEE_MPPM
            return Unity.Multiplayer.PlayMode.CurrentPlayer.IsMainEditor;
#else
            return true;
#endif
        }

        private static IEnumerable<string> Tags()
        {
#if UNITY_EDITOR && MRWASHEE_MPPM
            return Unity.Multiplayer.PlayMode.CurrentPlayer.Tags;
#else
            return null;
#endif
        }
    }
}
