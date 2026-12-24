using UnityEngine;

namespace MrWashee.Characters
{
    /// <summary>Kapı eşiğine göre bir noktanın ne kadar dışarıda olduğu (#191). Düz C#.</summary>
    public static class OutdoorShare
    {
        /// <param name="z">Kişinin yeri; sokak -z yönündedir.</param>
        /// <param name="threshold">Eşiğin yeri (dünya z).</param>
        /// <param name="blend">İç ışıktan dış ışığa geçişin uzunluğu (m).</param>
        /// <returns>0 içeride, 1 dışarıda.</returns>
        public static float At(float z, float threshold, float blend) =>
            blend <= 0f ? (z < threshold ? 1f : 0f) : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((threshold - z) / blend));
    }
}
