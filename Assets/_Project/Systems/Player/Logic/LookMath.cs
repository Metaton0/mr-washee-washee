using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>Fareyle bakış hesapları. Düz C#, test edilir.</summary>
    public static class LookMath
    {
        /// <summary>
        /// Fare hareketini (piksel) bakış açısına ekler. Yaw 0-360 arasında tutulur,
        /// pitch ±<paramref name="pitchLimit"/> ile sınırlanır (eksi = yukarı).
        /// </summary>
        public static Vector2 Apply(float yaw, float pitch, Vector2 mouseDelta, float sensitivity, float pitchLimit)
        {
            var newYaw = Mathf.Repeat(yaw + mouseDelta.x * sensitivity, 360f);
            var newPitch = Mathf.Clamp(pitch - mouseDelta.y * sensitivity, -pitchLimit, pitchLimit);
            return new Vector2(newYaw, newPitch);
        }

        /// <summary>Yaw/pitch'ten bakış yönü (birim vektör).</summary>
        public static Vector3 Forward(float yaw, float pitch) => Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward;
    }
}
