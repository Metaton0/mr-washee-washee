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
