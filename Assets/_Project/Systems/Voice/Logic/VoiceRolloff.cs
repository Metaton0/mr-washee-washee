using UnityEngine;

namespace MrWashee.Voice
{
    /// <summary>
    /// Yakınlık sesi için mesafe sönüm eğrisi (AudioSource "Custom Rolloff"): yakında tam ses, sonra doğrusal azalır,
    /// duyma mesafesinde sıfır (MetaVoiceChat: son nokta sıfır olmalı). Eğrinin x ekseni 0-1, duyma mesafesine oranlı.
    /// </summary>
    public static class VoiceRolloff
    {
        public static Keyframe[] CreateKeys(float fullVolumeDistance, float hearingDistance)
        {
            var max = Mathf.Max(0.01f, hearingDistance);
            var full = Mathf.Clamp(fullVolumeDistance / max, 0f, 0.99f);
            var slope = -1f / (1f - full);
            return new[]
            {
                new Keyframe(0f, 1f, 0f, 0f),
                new Keyframe(full, 1f, 0f, slope),
                new Keyframe(1f, 0f, slope, 0f),
            };
        }

        public static AnimationCurve CreateCurve(float fullVolumeDistance, float hearingDistance) =>
            new AnimationCurve(CreateKeys(fullVolumeDistance, hearingDistance));
    }
}
