using UnityEngine;

namespace MrWashee.Characters
{
    /// <summary>
    /// Eli bir nesnenin üstüne koyan duruşlar (düz C#). Yerler kişiye göredir (x sağ, y yukarı, z öne); avuç verilen noktaya
    /// değer, kol omuzdan gelir.
    /// </summary>
    public static class CarryPoses
    {
        /// <summary>Avucun bileğe göre yeri: parmaklar boyunca ve avuç içine doğru; yumruk ve parmak ucu (m, el modelinden).</summary>
        public const float PalmAlong = 0.085f;
        public const float PalmDepth = 0.03f;
        public const float Knuckles = 0.095f;
        public const float Fingertips = 0.165f;

        /// <summary>Avuç yüzeyinin bilek ekseninden derinliği ve parmak kalınlığının yarısı (m): sarılan el bunlarla değer.</summary>
        public const float PalmSurface = 0.02f;
        public const float FingerRadius = 0.0105f;

        /// <summary>Avuçtaki yuvarlak şeyin ekseninin bileğe göre yeri (el ekseninde: x yana, y avuca, z parmaklar).</summary>
        public static Vector3 HeldAxis(float radius) => new Vector3(0f, PalmSurface + radius, PalmAlong);

        /// <summary>Avuç <paramref name="point"/> noktasında, <paramref name="palm"/> yönüne bakar; parmaklar koldan ileri.</summary>
        public static HandPose Touch(Vector3 point, Vector3 palm, Vector3 shoulder, float curl)
        {
            palm = palm.sqrMagnitude > 0.0001f ? palm.normalized : Vector3.down;
            var fingers = Vector3.ProjectOnPlane(point - shoulder, palm);
            fingers = fingers.sqrMagnitude > 0.0001f ? fingers.normalized : Vector3.ProjectOnPlane(Vector3.forward, palm).normalized;
            return new HandPose(point - fingers * PalmAlong - palm * PalmDepth, fingers, palm, curl);
        }

        /// <summary>El bir sapı ya da kenarı tutar: başparmak <paramref name="thumb"/> yönünde, avuç içeri bakar.</summary>
        public static HandPose Grip(Vector3 point, Vector3 thumb, bool right, Vector3 shoulder, float curl)
        {
            var arm = point - shoulder;
            arm = arm.sqrMagnitude > 0.0001f ? arm.normalized : Vector3.forward;
            thumb = Vector3.ProjectOnPlane(thumb, arm);
            thumb = thumb.sqrMagnitude > 0.0001f ? thumb.normalized : Vector3.up;
            return Touch(point, Vector3.Cross(arm, right ? thumb : -thumb), shoulder, curl);
        }

        /// <summary>İki el kutunun iki yanında: üstünden <paramref name="belowTop"/>, yakın yüzünden <paramref name="inset"/> içeride.</summary>
        /// <param name="shoulder">Sağ omuz; sol aynalanır.</param>
        public static SeatActing Box(Bounds box, Vector3 shoulder, float belowTop, float inset, float curl)
        {
            var y = Mathf.Max(box.center.y, box.max.y - belowTop);
            var z = Mathf.Min(box.center.z, box.min.z + inset);
            var left = new Vector3(-shoulder.x, shoulder.y, shoulder.z);
            return new SeatActing
            {
                Right = Grip(new Vector3(box.max.x, y, z), Vector3.up, true, shoulder, curl),
                Left = Grip(new Vector3(box.min.x, y, z), Vector3.up, false, left, curl)
            };
        }

        /// <summary>Yumruk: parmak boğumları hedefte.</summary>
        public static HandPose Punch(Vector3 target, Vector3 shoulder, bool right)
        {
            var arm = target - shoulder;
            arm = arm.sqrMagnitude > 0.0001f ? arm.normalized : Vector3.forward;
            var palm = Vector3.ProjectOnPlane(Vector3.down, arm);
            palm = palm.sqrMagnitude > 0.0001f ? palm.normalized : (right ? Vector3.left : Vector3.right);
            return new HandPose(target - arm * Knuckles, arm, palm, 1f);
        }

        /// <summary>Yumruk kurma: vuracak el geride, öbürü çenenin önünde.</summary>
        /// <param name="shoulder">Sağ omuz; sol aynalanır.</param>
        /// <param name="cocked">Vuracak sağ el, kendi omzuna göre.</param>
        /// <param name="guard">Koruyan sol el, kendi omzuna göre.</param>
        public static SeatActing WindUp(bool left, Vector3 shoulder, HandPose cocked, HandPose guard, float lean)
        {
            var right = shoulder;
            shoulder.x = -shoulder.x;
            return new SeatActing
            {
                Right = (left ? guard.Mirrored() : cocked).Moved(right),
                Left = (left ? cocked.Mirrored() : guard).Moved(shoulder),
                Lean = lean
            };
        }

        /// <summary>İtme: avuç hedefe dayanır, parmaklar yukarı.</summary>
        public static HandPose Push(Vector3 target, Vector3 shoulder)
        {
            var arm = target - shoulder;
            arm.y = 0f;
            arm = arm.sqrMagnitude > 0.0001f ? arm.normalized : Vector3.forward;
            return new HandPose(target - arm * PalmDepth - Vector3.up * PalmAlong, Vector3.up, arm, 0.1f);
        }

        /// <summary>Dokunma: parmak uçları noktada, avuç aşağı.</summary>
        public static HandPose Point(Vector3 target, Vector3 shoulder)
        {
            var arm = target - shoulder;
            arm = arm.sqrMagnitude > 0.0001f ? arm.normalized : Vector3.forward;
            var palm = Vector3.ProjectOnPlane(Vector3.down, arm);
            palm = palm.sqrMagnitude > 0.0001f ? palm.normalized : Vector3.back;
            return new HandPose(target - arm * Fingertips, arm, palm, 0.1f);
        }
    }
}
