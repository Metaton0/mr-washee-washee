using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>Önizleme yürüyücüsünün hesapları. Düz C#, test edilir.</summary>
    public static class PreviewWalkerMath
    {
        /// <summary>Yukarı/aşağı bakış açısını sınırlar (derece; eksi = yukarı).</summary>
        public static float ClampPitch(float pitch, float limit) => Mathf.Clamp(pitch, -limit, limit);

        /// <summary>
        /// Tuş girdisini (x = sağ/sol, y = ileri/geri) bakılan yöne göre yatay hıza çevirir.
        /// Çapraz yürüyüş düz yürüyüşten hızlı olmaz.
        /// </summary>
        public static Vector3 HorizontalVelocity(Vector2 input, float yawDegrees, float speed)
        {
            var clamped = Vector2.ClampMagnitude(input, 1f);
            var rotation = Quaternion.Euler(0f, yawDegrees, 0f);
            var direction = rotation * new Vector3(clamped.x, 0f, clamped.y);
            return direction * speed;
        }
    }
}
