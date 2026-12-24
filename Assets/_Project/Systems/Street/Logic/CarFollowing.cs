using System;
using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>Sürüş ayarı: akıllı sürücü modeli (IDM) sayıları.</summary>
    [Serializable]
    public sealed class DrivingTuning
    {
        [Tooltip("Düz yolda gidilen hız (m/sn).")]
        [Min(0.5f)] public float cruiseSpeed = 6.2f;

        [Tooltip("Araçtan araca hız farkı (±oran).")]
        [Range(0f, 0.5f)] public float speedSpread = 0.12f;

        [Tooltip("Hızlanma (m/sn²).")]
        [Min(0.1f)] public float acceleration = 1.6f;

        [Tooltip("Rahat fren (m/sn²).")]
        [Min(0.1f)] public float comfortBrake = 2.2f;

        [Tooltip("En sert fren (m/sn²).")]
        [Min(0.5f)] public float hardBrake = 7f;

        [Tooltip("Dururken öndekine bırakılan boşluk (m).")]
        [Min(0.2f)] public float standGap = 1.4f;

        [Tooltip("Öndekiyle zaman aralığı (sn).")]
        [Min(0.1f)] public float headway = 1.2f;

        [Tooltip("Dönüşte yana ivme sınırı (m/sn²).")]
        [Min(0.1f)] public float corneringGrip = 2.1f;
    }

    /// <summary>IDM: serbest yolda hedef hıza çıkar, öndekine hız ve mesafeye göre yumuşak yaklaşır.</summary>
    public static class CarFollowing
    {
        /// <summary>İvme (m/sn²). <paramref name="gap"/> sonsuzsa önü boştur.</summary>
        public static float Acceleration(DrivingTuning t, float speed, float wanted, float gap, float leaderSpeed)
        {
            // Hedefin üstündeyse (virajdan önce) rahat frenle iner; altındaysa IDM'in serbest yol terimi.
            var free = speed > wanted ? -Mathf.Min(t.comfortBrake, (speed - wanted) * 3f) / t.acceleration
                : 1f - Mathf.Pow(speed / Mathf.Max(0.01f, wanted), 4f);
            var push = 0f;
            if (!float.IsInfinity(gap))
            {
                var closing = speed * (speed - leaderSpeed) / (2f * Mathf.Sqrt(t.acceleration * t.comfortBrake));
                var target = t.standGap + Mathf.Max(0f, speed * t.headway + closing);
                var ratio = target / Mathf.Max(0.05f, gap);
                push = ratio * ratio;
            }

            return Mathf.Clamp(t.acceleration * (free - push), -t.hardBrake, t.acceleration);
        }

        /// <summary>Durma çizgisine yaklaşırken: çizgide biter, zaman aralığı bırakılmaz.</summary>
        public static float StopAt(DrivingTuning t, float speed, float distance)
        {
            if (distance <= 0.05f)
            {
                return -t.hardBrake;
            }

            var needed = speed * speed / (2f * distance);
            // Rahat frenden azı yeterliyken fren yapmaz; hafif erken başlayıp yumuşak biter.
            return needed < t.comfortBrake * 0.55f ? t.acceleration : -Mathf.Min(needed * 1.08f, t.hardBrake);
        }

        /// <summary>Bu hızdan rahat frenle durma mesafesi (m).</summary>
        public static float StoppingDistance(DrivingTuning t, float speed) => speed * speed / (2f * t.comfortBrake);
    }
}
