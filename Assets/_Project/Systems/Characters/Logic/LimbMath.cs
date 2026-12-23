using UnityEngine;

namespace MrWashee.Characters
{
    /// <summary>Kol ve bacak hesapları (düz C#): iki kemikli uzanma ve yumuşatma.</summary>
    public static class LimbMath
    {
        /// <summary>
        /// İki kemikli uzuvun (omuz-dirsek-el, kalça-diz-ayak) dirsek/diz yerini bulur. Hedef uzaksa uzuv düz uzanır.
        /// </summary>
        /// <param name="root">Omuz / kalça.</param>
        /// <param name="target">Elin / ayağın gitmesi istenen yer.</param>
        /// <param name="upper">Üst parça boyu (m).</param>
        /// <param name="lower">Alt parça boyu (m).</param>
        /// <param name="pole">Dirseğin / dizin bakacağı yön.</param>
        /// <param name="end">Elin / ayağın gerçekten ulaştığı yer.</param>
        /// <returns>Dirsek / diz yeri.</returns>
        public static Vector3 SolveJoint(Vector3 root, Vector3 target, float upper, float lower, Vector3 pole, out Vector3 end)
        {
            var to = target - root;
            var distance = Mathf.Clamp(to.magnitude, Mathf.Abs(upper - lower) + 0.001f, upper + lower - 0.001f);
            var direction = to.sqrMagnitude > 0.000001f ? to.normalized : Vector3.down;
            end = root + direction * distance;
            var along = (upper * upper - lower * lower + distance * distance) / (2f * distance);
            var height = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            var side = Vector3.ProjectOnPlane(pole, direction);
            if (side.sqrMagnitude < 0.000001f)
            {
                side = Vector3.ProjectOnPlane(Vector3.forward, direction);
            }

            return root + direction * along + side.normalized * height;
        }

        /// <summary>Kol hedefe yetmiyorsa ne kadar esner (1 = kendi boyu, en çok <paramref name="longest"/>).</summary>
        public static float Stretch(float distance, float length, float longest) =>
            length <= 0f ? 1f : Mathf.Clamp(distance / length, 1f, Mathf.Max(1f, longest));

        /// <summary>Sırtüstü devrilen kişinin kalçasının yerden yüksekliği (m): ayakları yerde kalır, zemine batmaz.</summary>
        /// <param name="standing">Ayakta kalçanın yüksekliği (m).</param>
        /// <param name="lying">Yatarken kalçanın yüksekliği (m).</param>
        /// <param name="tilt">Devrilme açısı (derece): 0 ayakta, 90 yerde.</param>
        public static float FallingHips(float standing, float lying, float tilt)
        {
            var angle = Mathf.Clamp(tilt, 0f, 90f) * Mathf.Deg2Rad;
            return standing * Mathf.Cos(angle) + lying * Mathf.Sin(angle);
        }

        /// <summary>Kare hızından bağımsız yaklaşma oranı (0-1).</summary>
        public static float Ease(float speed, float deltaTime) => 1f - Mathf.Exp(-Mathf.Max(0f, speed) * Mathf.Max(0f, deltaTime));

        /// <summary>Kişiye göre bir yöne bakış: yana (x) ve aşağı (y) derece, sınırlı. Arkada kalan hedefe bakılmaz.</summary>
        public static Vector2 Gaze(Vector3 localDirection, Vector2 limit)
        {
            if (localDirection.z <= 0f || localDirection.sqrMagnitude < 0.0001f)
            {
                return Vector2.zero;
            }

            var yaw = Mathf.Atan2(localDirection.x, localDirection.z) * Mathf.Rad2Deg;
            var flat = new Vector2(localDirection.x, localDirection.z).magnitude;
            var pitch = -Mathf.Atan2(localDirection.y, flat) * Mathf.Rad2Deg;
            return new Vector2(Mathf.Clamp(yaw, -limit.x, limit.x), Mathf.Clamp(pitch, -limit.y, limit.y));
        }

        /// <summary>-180..180 aralığında açı.</summary>
        public static float Signed(float degrees) => Mathf.DeltaAngle(0f, degrees);

        /// <summary>
        /// Bir lokmanın evresi: 0 = el masada, 1 = el ağızda. Döngünün <paramref name="biteShare"/> kadarı lokmadır.
        /// </summary>
        public static float Bite(float time, float period, float biteShare)
        {
            if (period <= 0f || biteShare <= 0f)
            {
                return 0f;
            }

            var phase = Mathf.Repeat(time, period) / period;
            if (phase >= biteShare)
            {
                return 0f;
            }

            return Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, Mathf.Sin(phase / biteShare * Mathf.PI) * 1.6f));
        }
    }
}
