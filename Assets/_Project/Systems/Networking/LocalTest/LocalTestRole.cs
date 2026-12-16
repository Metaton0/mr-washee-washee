using System.Collections.Generic;

namespace MrWashee.Networking
{
    /// <summary>Editor'de Steam'siz yerel çok oyunculu denemede bu örneğin rolü.</summary>
    public enum LocalTestRole
    {
        /// <summary>Deneme kapalı: normal Steam akışı.</summary>
        None,
        /// <summary>Lobiyi Tugboat ile host olarak açar.</summary>
        Host,
        /// <summary>127.0.0.1'deki host'a katılır.</summary>
        Client,
    }

    /// <summary>Yerel denemenin kararları. Düz C#.</summary>
    public static class LocalTestRules
    {
        public const string HostTag = "Host";
        public const string ClientTag = "Client";

        /// <summary>
        /// Rol: kapalıysa ya da Editor değilse <see cref="LocalTestRole.None"/>. Multiplayer Play Mode etiketi
        /// ("Host" / "Client") varsa o. Etiket yoksa sanal oyuncular istemci; ana Editor, Steam açık değilse host,
        /// Steam açıksa normal Steam akışı (Editor'de Steam lobisi denemesi bozulmasın).
        /// </summary>
        public static LocalTestRole Decide(bool enabled, bool isEditor, bool isMainEditor, IEnumerable<string> tags, bool steamAvailable = false)
        {
            if (!enabled || !isEditor)
            {
                return LocalTestRole.None;
            }

            if (tags != null)
            {
                foreach (var tag in tags)
                {
                    if (string.Equals(tag, HostTag, System.StringComparison.OrdinalIgnoreCase))
                    {
                        return LocalTestRole.Host;
                    }

                    if (string.Equals(tag, ClientTag, System.StringComparison.OrdinalIgnoreCase))
                    {
                        return LocalTestRole.Client;
                    }
                }
            }

            if (!isMainEditor)
            {
                return LocalTestRole.Client;
            }

            return steamAvailable ? LocalTestRole.None : LocalTestRole.Host;
        }

        /// <summary>İstemci host henüz açılmadıysa yeniden dener (host ve sanal oyuncu aynı anda Play'e girer).</summary>
        public static bool ShouldRetry(int attemptsSoFar, int maxAttempts) => attemptsSoFar < maxAttempts;

        /// <summary>
        /// Tugboat adresinde Steam kimliği yok; oturum anahtarı olarak bağlantı numarası + 1 kullanılır (0 geçersiz).
        /// Host'un anahtarı hiçbir bağlantıyla çakışmasın diye en büyük değer.
        /// </summary>
        public static ulong KeyFor(int connectionId) => (ulong)connectionId + 1UL;

        public const ulong HostKey = ulong.MaxValue;
    }
}
