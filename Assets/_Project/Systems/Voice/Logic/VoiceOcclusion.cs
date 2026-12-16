using System;

namespace MrWashee.Voice
{
    /// <summary>
    /// Duvar/perde kısması, düz C#: dinleyici ile konuşan, kapalı bir sınırın (perde/kapı) iki ayrı yanındaysa ses
    /// kısılır ve boğuklaşır (docs/15).
    /// </summary>
    public static class VoiceOcclusion
    {
        /// <param name="listenerSide">Dinleyicinin sınıra göre yanı (işaretli mesafe).</param>
        /// <param name="speakerSide">Konuşanın sınıra göre yanı.</param>
        /// <param name="boundaryClosed">Sınır kapalı mı.</param>
        public static bool Separates(float listenerSide, float speakerSide, bool boundaryClosed) =>
            boundaryClosed && (listenerSide >= 0f) != (speakerSide >= 0f);

        /// <summary>Ses çarpanı: ayrıysa <paramref name="wallVolume"/>, değilse 1.</summary>
        public static float Volume(bool separated, float wallVolume) =>
            separated ? Math.Max(0f, Math.Min(1f, wallVolume)) : 1f;

        /// <summary>Alçak geçiren filtrenin kesim frekansı (Hz).</summary>
        public static float CutoffHz(bool separated, float wallCutoffHz, float openCutoffHz) =>
            separated ? wallCutoffHz : openCutoffHz;
    }
}
