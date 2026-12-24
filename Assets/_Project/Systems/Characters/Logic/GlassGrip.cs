using System;
using UnityEngine;

namespace MrWashee.Characters
{
    /// <summary>Elde tutulan bardağın ölçüleri (m): gövde yarıçapı, boy ve elin tabandan yüksekliği.</summary>
    [Serializable]
    public struct GlassShape
    {
        [Min(0.005f)] public float Radius;
        [Min(0.01f)] public float Height;
        [Min(0f)] public float Grip;

        public GlassShape(float radius, float height, float grip)
        {
            Radius = radius;
            Height = height;
            Grip = grip;
        }
    }

    /// <summary>
    /// Bardak ile onu saran sağ elin birbirine göre yeri (#191, düz C#). El bardaktan, bardak elden aynı kuralla bulunur;
    /// bu yüzden bardak avuca girmez, elden de ayrılmaz. Bardağın pozu: köken taban ortası, y yukarı, z parmakların yönü;
    /// avuç bardağın +x yanındadır, kulp öbür yanda kalır.
    /// </summary>
    public static class GlassGrip
    {
        /// <summary>Bu pozdaki bardağı saran el.</summary>
        public static HandPose Hand(Pose glass, GlassShape shape, float share)
        {
            var fingers = glass.rotation * Vector3.forward;
            var palm = glass.rotation * Vector3.left;
            var axis = glass.position + glass.rotation * Vector3.up * shape.Grip;
            var wrist = axis - Quaternion.LookRotation(fingers, palm) * CarryPoses.HeldAxis(shape.Radius);
            return new HandPose(wrist, fingers, palm, 0.3f).Holding(shape.Radius, share);
        }

        /// <summary>Bu elin tuttuğu bardağın pozu (<see cref="Hand"/> tersi).</summary>
        /// <param name="hand">Elin dönüşü: z parmaklar, y avuç içi.</param>
        /// <param name="left">Sol elde (başparmak öbür yanda).</param>
        public static Pose Glass(Vector3 wrist, Quaternion hand, GlassShape shape, bool left = false)
        {
            var up = hand * (left ? Vector3.left : Vector3.right);
            var axis = wrist + hand * CarryPoses.HeldAxis(shape.Radius);
            return new Pose(axis - up * shape.Grip, Quaternion.LookRotation(hand * Vector3.forward, up));
        }

        /// <summary>İçerken: bardak kişiye doğru yatar, kenarı dudakta durur.</summary>
        /// <param name="yaw">Parmakların yönü (derece; eksi sola).</param>
        public static Pose AtMouth(Vector3 mouth, float tilt, float yaw, GlassShape shape)
        {
            var lean = Quaternion.AngleAxis(-tilt, Vector3.right);
            var position = mouth - lean * new Vector3(0f, shape.Height, -shape.Radius);
            return new Pose(position, lean * Quaternion.AngleAxis(yaw, Vector3.up));
        }

        /// <summary>Sol elde yiyecek (#191): ucu ağıza gelir, el alt ucunu kağıdından tutar.</summary>
        /// <param name="rest">Yiyeceğin iki lokma arası yeri (alt ucu).</param>
        /// <param name="bite">0 aşağıda, 1 ağızda.</param>
        /// <param name="length">Yiyeceğin kalan boyu (m).</param>
        public static HandPose Food(Vector3 rest, Vector3 mouth, float bite, float restTilt, float biteTilt, float length, GlassShape shape)
        {
            // Sağ el için kurulur, aynalanır.
            rest.x = -rest.x;
            mouth.x = -mouth.x;
            var tip = new GlassShape(0f, length, 0f);
            var up = AtMouth(mouth, biteTilt, -55f, tip);
            var lean = Quaternion.AngleAxis(-restTilt, Vector3.right) * Quaternion.AngleAxis(-30f, Vector3.up);
            var food = new Pose(Vector3.Lerp(rest, up.position, bite), Quaternion.Slerp(lean, up.rotation, bite));
            return Hand(food, shape, 1f).Mirrored();
        }

        /// <summary>
        /// Uzanan el: bardağın üstünden dolaşır, yanına açık parmakla iner, sonra sarar. 0 = eski duruş, 1 = tutuyor.
        /// </summary>
        /// <param name="lift">Bardağın üstünden aşma yüksekliği (m).</param>
        /// <param name="aside">Sarmadan önce avucun bardaktan uzaklığı (m).</param>
        public static HandPose Reach(HandPose from, HandPose grab, float t, float lift, float aside)
        {
            const float close = 0.75f;
            var open = grab.Moved(-grab.Palm.normalized * aside).Holding(grab.HoldRadius, 0f);
            open.Curl = 0.1f;
            if (t >= close)
            {
                return HandPose.Lerp(open, grab, Mathf.SmoothStep(0f, 1f, (t - close) / (1f - close)));
            }

            var way = Mathf.Clamp01(t / close);
            return HandPose.Lerp(from, open, Mathf.SmoothStep(0f, 1f, way)).Moved(Vector3.up * (Mathf.Sin(way * Mathf.PI) * lift));
        }
    }
}
