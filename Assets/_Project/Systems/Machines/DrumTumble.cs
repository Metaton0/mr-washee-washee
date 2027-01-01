using System;
using UnityEngine;

namespace MrWashee.Machines
{
    /// <summary>Makinenin camında görünen çamaşır (yalnızca görünüş).</summary>
    public enum LaundryLoad
    {
        /// <summary>İçinde çamaşır yok (boş, bozuk ya da para yıkıyor).</summary>
        None = 0,

        /// <summary>Çamaşır dönüyor.</summary>
        Turning = 1,

        /// <summary>Çamaşır içinde ama elektrik yok.</summary>
        Stopped = 2
    }

    /// <summary>Camda dönen çamaşırın ayarları. Yerler makineye göredir: önü -x, kovanın ekseni x.</summary>
    [Serializable]
    public struct TumbleSettings
    {
        [Tooltip("Çamaşır (Cloth_*) ve köpük (Foam_*) parçaları.")]
        public GameObject Model;

        [Tooltip("Kovanın ortası (makineye göre, m).")]
        public Vector3 Center;

        [Tooltip("Çamaşırın ve köpüğün döndüğü yarıçap (m).")]
        [Min(0f)] public float ClothRadius;
        [Min(0f)] public float FoamRadius;

        [Tooltip("Parçaların kovanın derinliğine yayılması (m).")]
        [Min(0f)] public float Depth;

        [Tooltip("Parçaların boyu (oran).")]
        [Min(0.1f)] public float Scale;

        [Tooltip("Saniyede tur.")]
        [Min(0f)] public float TurnsPerSecond;

        [Tooltip("Tepeye gelen çamaşır ne kadar içeri düşer (0 = düşmez).")]
        [Range(0f, 1f)] public float Fall;

        [Tooltip("Dönmenin hızlanma ve durma süresi (sn).")]
        [Min(0.01f)] public float SpinUpSeconds;
    }

    /// <summary>Kovanda dönen çamaşır: kovan kaldırır, tepeden içeri dökülür; köpük altta çalkalanır. Düz C#, test edilir.</summary>
    public static class DrumTumble
    {
        /// <param name="turn">Kovanın dönüşü (radyan).</param>
        public static Pose Cloth(int index, int count, float turn, in TumbleSettings settings)
        {
            var angle = turn * (1f + 0.15f * (index % 3)) + index * 2.4f;
            var top = Mathf.Clamp01(Mathf.Sin(angle));
            var radius = settings.ClothRadius * (1f - settings.Fall * top * top);
            var at = new Vector3(Lane(index, count, settings), Mathf.Sin(angle) * radius, Mathf.Cos(angle) * radius);
            var turned = Quaternion.Euler(90f - angle * Mathf.Rad2Deg, 25f * Mathf.Sin(angle * 1.7f + index), 20f * Mathf.Cos(angle * 1.3f + index));
            return new Pose(settings.Center + at, turned);
        }

        public static Vector3 Foam(int index, int count, float turn, in TumbleSettings settings)
        {
            var angle = turn * -0.35f + index * 0.63f;
            return settings.Center + new Vector3(Lane(index * 3 % count, count, settings),
                -Mathf.Abs(Mathf.Cos(angle)) * settings.FoamRadius, Mathf.Sin(angle) * settings.FoamRadius);
        }

        private static float Lane(int index, int count, in TumbleSettings settings) => ((index + 0.5f) / count - 0.5f) * settings.Depth;
    }
}
