using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>Fırlatma hızı. Hafif eşya tam hızla gider, ağır eşya kütlesiyle orantılı yavaşlar. Düz C#, test edilir.</summary>
    public static class ThrowMath
    {
        /// <summary>Kütleye göre fırlatma hızı (m/sn).</summary>
        public static float SpeedFor(float mass, GrabSettings settings)
        {
            var fraction = settings.ThrowReferenceMass / Mathf.Max(mass, 0.0001f);
            var minFraction = Mathf.Clamp01(settings.ThrowMinSpeedFraction);
            return settings.ThrowSpeed * Mathf.Clamp(fraction, minFraction, 1f);
        }

        /// <summary>
        /// Fırlatma yönü: eşya gözün altından, elden çıkar; bakılan çizgiyle <paramref name="focus"/> metre ötede buluşur ki
        /// nişan alınan yere gitsin.
        /// </summary>
        public static Vector3 Aim(Vector3 from, Vector3 eye, Vector3 lookDirection, float focus)
        {
            var look = lookDirection.sqrMagnitude > 0f ? lookDirection.normalized : Vector3.forward;
            var toFocus = eye + look * focus - from;
            return Vector3.Dot(toFocus, look) > 0.1f ? toFocus.normalized : look;
        }

        /// <summary>Bakılan yöne fırlatma hızı vektörü.</summary>
        public static Vector3 ThrowVelocity(Vector3 lookDirection, float mass, GrabSettings settings)
        {
            var direction = lookDirection.sqrMagnitude > 0f ? lookDirection.normalized : Vector3.forward;
            return direction * SpeedFor(mass, settings);
        }

        /// <summary>Host doğrulaması: istemcinin bildirdiği hız, izin verilenden (tolerans dahil) hızlı değil mi?</summary>
        public static bool IsPlausible(Vector3 velocity, GrabSettings settings)
        {
            var limit = settings.ThrowSpeed * (1f + Mathf.Max(0f, settings.HostThrowTolerance));
            return velocity.sqrMagnitude <= limit * limit;
        }
    }
}
