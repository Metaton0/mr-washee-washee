using System;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>Aletle çalışmanın (İngiliz anahtarı) sayıları (<see cref="PlayerConfig"/>).</summary>
    [Serializable]
    public struct ToolSettings
    {
        [Tooltip("İngiliz anahtarının modeli. Köken ağzın ortası, sap +y, vidanın ekseni z.")]
        public GameObject Wrench;

        [Tooltip("Elin sapı tuttuğu yer: ağızdan uzaklığı (m, modelin kendi ölçüsünde).")]
        [Min(0.01f)] public float Grip;

        [Tooltip("Bir çevirme (sn) ve bunun ne kadarının çekiş olduğu; kalanı başa dönüş.")]
        [Min(0.1f)] public float StrokeSeconds;
        [Range(0.1f, 0.9f)] public float PullShare;

        [Tooltip("Sapın çekiş başındaki ve sonundaki açısı (derece; 0 yukarı, 90 sağ).")]
        public Vector2 Angles;

        [Tooltip("Başa dönerken anahtarın vidadan kalkması (m).")]
        [Min(0f)] public float Lift;

        [Tooltip("Elde belirme ve kaybolma süresi (sn).")]
        [Min(0.01f)] public float ShowSeconds;

        [Tooltip("İşten bu kadar uzaklaşan (m, yatay) ya da bu kadar başka yöne dönen (derece) eli çeker. Tamir yine sürer.")]
        [Min(0.1f)] public float MaxDistance;
        [Range(1f, 180f)] public float MaxTurn;

        [Tooltip("Ekranda: anahtarın gözden en çok uzaklığı (m), bakışın ortasından en çok sapması (derece), göze dönme payı ve büyüklüğü.")]
        [Min(0.1f)] public float OwnDistance;
        [Range(0f, 45f)] public float OwnAngle;
        [Range(0f, 1f)] public float OwnFacing;
        [Min(0.1f)] public float OwnScale;

        [Tooltip("Karakterde: anahtarın omuzdan en çok uzaklığı (m), çömelme (m) ve öne eğilme (derece).")]
        [Min(0.1f)] public float ArmDistance;
        [Min(0f)] public float Squat;
        public float Lean;
    }

    /// <summary>İngiliz anahtarının vidadaki hareketi: çek, kaldır, başa dön. Düz C#, test edilir.</summary>
    public static class WrenchTurn
    {
        /// <summary>Sapın <paramref name="seconds"/> anındaki açısı (derece) ve vidadan kalkma payı (0-1).</summary>
        public static float Angle(float seconds, in ToolSettings settings, out float lift)
        {
            var phase = Mathf.Repeat(seconds / settings.StrokeSeconds, 1f);
            var pull = settings.PullShare;
            if (phase < pull)
            {
                lift = 0f;
                return Mathf.Lerp(settings.Angles.x, settings.Angles.y, Mathf.SmoothStep(0f, 1f, phase / pull));
            }

            var back = (phase - pull) / (1f - pull);
            lift = Mathf.Sin(back * Mathf.PI);
            return Mathf.Lerp(settings.Angles.y, settings.Angles.x, Mathf.SmoothStep(0f, 1f, back));
        }

        /// <summary>
        /// Anahtarın yeri: ağzı <paramref name="bolt"/> noktasında, sapı <paramref name="normal"/> ekseninde döner. Oyuncudan
        /// bakınca saat yönünde çekilir.
        /// </summary>
        /// <param name="normal">Yüzeyden oyuncuya bakan yön.</param>
        /// <param name="up">Açının sıfırı (sap yukarı).</param>
        public static Pose Place(Vector3 bolt, Vector3 normal, Vector3 up, float seconds, in ToolSettings settings)
        {
            var angle = Angle(seconds, settings, out var lift);
            normal = normal.normalized;
            var turn = Quaternion.AngleAxis(angle, normal);
            return new Pose(bolt + normal * (settings.Lift * lift), turn * Quaternion.LookRotation(normal, up));
        }

        /// <summary>Sağ elin tuttuğu yer: sapta, başparmak ağza doğru.</summary>
        public static HandGrip Grip(Pose wrench, float scale, in ToolSettings settings) =>
            new HandGrip(wrench.position + wrench.rotation * (Vector3.up * (settings.Grip * scale)), wrench.rotation * Vector3.down);

        /// <summary>Oyuncu işinin başında mı: yakında ve ona dönük. Yükseklik farkı sayılmaz.</summary>
        public static bool IsAtWork(Vector3 body, Vector3 forward, Vector3 point, in ToolSettings settings)
        {
            var to = point - body;
            to.y = 0f;
            forward.y = 0f;
            return to.magnitude <= settings.MaxDistance && Vector3.Angle(forward, to) <= settings.MaxTurn;
        }

        /// <summary>
        /// Uzaktaki vida, aynı çizgide elin yettiği yere gelir: gözden bakınca yine vidanın üstünde görünür. Bakış başka yere
        /// kaydıysa <paramref name="maxAngle"/> kadar yaklaşır, ekranda kalır.
        /// </summary>
        /// <param name="point">Göze (ya da omuza) göre yer.</param>
        /// <param name="ahead">Bakılan yön.</param>
        public static Vector3 WithinReach(Vector3 point, Vector3 ahead, float maxDistance, float maxAngle)
        {
            var direction = Vector3.RotateTowards(ahead.normalized, point.normalized, maxAngle * Mathf.Deg2Rad, 0f);
            return direction * Mathf.Min(point.magnitude, maxDistance);
        }
    }
}
