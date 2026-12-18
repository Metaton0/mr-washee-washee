namespace MrWashee.Shared
{
    /// <summary>
    /// Yerel oyuncunun sesli sohbet ayarları ve kimin konuştuğu. Uygulama <c>Voice</c> sisteminde; başka sistemler
    /// ses kütüphanesini (MetaVoiceChat) doğrudan çağırmaz, bunu kullanır (docs/15). Ayarlar yalnızca bu makineyi etkiler.
    /// </summary>
    public interface IVoiceService
    {
        /// <summary>Mikrofonum kapalı: kimse beni duymaz.</summary>
        bool IsMicMuted { get; set; }

        /// <summary>Kimseyi duymuyorum.</summary>
        bool IsDeafened { get; set; }

        /// <summary>Bas-konuş açık mı? Kapalıysa açık mikrofon (varsayılan, docs/15).</summary>
        bool PushToTalk { get; set; }

        /// <summary>Diğer oyuncuların ses seviyesi, 0-1.</summary>
        float OutputVolume { get; set; }

        /// <summary>Oyuncu şu an konuşuyor mu (bu makinenin duyduğuna göre)?</summary>
        bool IsSpeaking(PlayerId player);

        /// <summary>Bir oyuncuyu yalnızca kendim için sustururum.</summary>
        void SetPlayerMuted(PlayerId player, bool muted);

        bool IsPlayerMuted(PlayerId player);
    }
}
