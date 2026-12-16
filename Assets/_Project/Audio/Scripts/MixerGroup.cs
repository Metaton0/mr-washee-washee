using System;

namespace MrWashee.Audio
{
    /// <summary>
    /// <c>MrWasheeMixer</c> grupları ([docs/22](../../../../docs/22-muzik-ve-ses.md#teknik)). Ayarlardaki ses
    /// sürgüleri bu gruplara bağlıdır.
    /// </summary>
    public enum MixerGroup
    {
        Music = 0,
        Sfx = 1,
        Ambience = 2,
        Voice = 3,
        Ui = 4,
    }

    /// <summary>
    /// Mixer'da dışa açık (exposed) parametre adları. Sabit metin id'dir: mixer asset'i ve kod bunlarla eşleşir,
    /// değiştirilirse ikisi birlikte değişir.
    /// </summary>
    public static class MixerParameters
    {
        /// <summary>Müzik grubundaki low-pass'in kesim frekansı (perde boğukluğu).</summary>
        public const string MusicLowpassCutoff = "MusicLowpassCutoff";

        /// <summary>Grubun ses parametresi (dB), ör. <c>MusicVolume</c>.</summary>
        public static string Volume(MixerGroup group)
        {
            switch (group)
            {
                case MixerGroup.Music: return "MusicVolume";
                case MixerGroup.Sfx: return "SfxVolume";
                case MixerGroup.Ambience: return "AmbienceVolume";
                case MixerGroup.Voice: return "VoiceVolume";
                case MixerGroup.Ui: return "UiVolume";
                default: throw new ArgumentOutOfRangeException(nameof(group), group, null);
            }
        }
    }
}
