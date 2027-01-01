using System;
using UnityEngine;

namespace MrWashee.Combat
{
    /// <summary>Sersemleyenin başında dönen ördeklerin sayıları (<see cref="CombatConfig"/>).</summary>
    [Serializable]
    public struct DizzySettings
    {
        [Tooltip("Dönen plastik ördek modeli (gagası +z) ve sarı çizginin malzemesi.")]
        public GameObject Duck;
        public Material Line;

        [Min(1)] public int Count;

        [Tooltip("Ördeğin büyüklüğü (modelin oranı).")]
        [Min(0.01f)] public float DuckScale;

        [Tooltip("Halkanın yarıçapı ve baş kemiğinden yüksekliği (m).")]
        [Min(0.01f)] public float Radius;
        public float Height;

        [Tooltip("Dönüş hızı (derece/sn), ördeklerin inip kalkması (m) ve halkanın yatması (derece).")]
        public float Speed;
        [Min(0f)] public float Bob;
        public float Tilt;

        [Tooltip("Sarı çizgi: her ördeğin arkasındaki yayın boyu (derece), kalınlığı (m) ve rengi (saydamlığı en koyu yeridir).")]
        [Range(0f, 180f)] public float LineArc;
        [Min(0f)] public float LineWidth;
        public Color LineColor;

        [Tooltip("Belirme ve kaybolma süresi (sn).")]
        [Min(0.01f)] public float ShowSeconds;
        [Min(0.01f)] public float HideSeconds;

        [Tooltip("Sersemi sen taşırken halkanın büyüklüğü (oran): önünü kapatmasın.")]
        [Range(0.1f, 1f)] public float CarriedScale;
    }

    /// <summary>Baş dönmesi halkası: klasik çizgi film bayılması. Düz C#, test edilir.</summary>
    public static class DizzyOrbit
    {
        /// <summary>Bu durumda baş dönüyor mu: yerde ve kalkarken. Kısa sendelemede dönmez.</summary>
        public static bool IsDizzy(CombatState state) => state == CombatState.Down || state == CombatState.GettingUp;

        /// <summary>Halkanın üstünde bir yer (halkaya göre, m).</summary>
        public static Vector3 Point(float degrees, in DizzySettings settings)
        {
            var angle = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle)) * settings.Radius;
        }

        /// <summary>Ördeğin halkadaki yeri: eşit aralıklı, gittiği yöne bakar, sırayla inip kalkar.</summary>
        public static Pose Duck(int index, float seconds, in DizzySettings settings)
        {
            var degrees = Degrees(index, settings);
            var bob = Mathf.Sin(seconds * 5f + index * 2.1f) * settings.Bob;
            return new Pose(Point(degrees, settings) + Vector3.up * bob, Quaternion.Euler(0f, degrees + (settings.Speed >= 0f ? 90f : -90f), 0f));
        }

        /// <summary>Ördeğin arkasındaki çizginin <paramref name="share"/> yeri (0 ördekte, 1 kuyruğun ucunda).</summary>
        public static Vector3 Trail(int index, float share, in DizzySettings settings) =>
            Point(Degrees(index, settings) - (settings.Speed >= 0f ? 1f : -1f) * settings.LineArc * share, settings);

        private static float Degrees(int index, in DizzySettings settings) => 360f * index / Mathf.Max(1, settings.Count);
    }
}
