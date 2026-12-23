using System;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>Eşya nasıl tutulur (docs/13).</summary>
    public enum HoldStyle
    {
        /// <summary>Boyuna göre: ince eşya tek elle, gerisi iki elle.</summary>
        Auto,

        /// <summary>Sağ elle, tutma noktasından (sopa, şişe).</summary>
        OneHand,

        /// <summary>İki elle, yanlarından (sandalye, koli).</summary>
        TwoHands,

        /// <summary>Yere serilmiş kişi: iki elle yakasından, yüzü tutana dönük, aşağı sarkar.</summary>
        Collar
    }

    /// <summary>Bir elin eşyayı tuttuğu yer: avucun değdiği nokta ve başparmağın yönü.</summary>
    public readonly struct HandGrip
    {
        public HandGrip(Vector3 point, Vector3 thumb)
        {
            Point = point;
            Thumb = thumb;
        }

        public Vector3 Point { get; }

        public Vector3 Thumb { get; }

        /// <summary>Eşyaya göre olan tutma yerini dünyaya çevirir.</summary>
        public HandGrip At(Pose item) => new HandGrip(item.position + item.rotation * Point, item.rotation * Thumb);
    }

    /// <summary>Tutulan eşyanın biçimi, kendi yerine ve dönüşüne göre (ölçek hesaba katılmış, m).</summary>
    public readonly struct HoldShape
    {
        public HoldShape(HoldStyle style, Bounds bounds, Vector3 gripPoint, Vector3 tip)
        {
            Style = style;
            Bounds = bounds;
            GripPoint = gripPoint;
            Tip = tip.sqrMagnitude > 0.0001f ? tip.normalized : Vector3.up;
        }

        public HoldStyle Style { get; }

        public Bounds Bounds { get; }

        /// <summary>Tek elde sapın, yakada boynun yeri.</summary>
        public Vector3 GripPoint { get; }

        /// <summary>Tek elde tutulan eşyanın elden yukarı çıkan ucu.</summary>
        public Vector3 Tip { get; }
    }

    /// <summary>Eşyanın elde duruş sayıları (<see cref="PlayerConfig"/>). Yerler göze göre: x sağ, y yukarı, z öne (m).</summary>
    [Serializable]
    public struct HoldSettings
    {
        [Tooltip("İki elle tutulan eşyanın yakın yüzü gözden bu kadar önde, üstü göz hizasının bu kadar altında (m).")]
        [Min(0.1f)] public float Near;
        [Min(0f)] public float TopBelowEye;

        [Tooltip("Eller eşyanın üstünden bu kadar aşağıda, yakın yüzünden bu kadar içeride tutar (m).")]
        [Min(0f)] public float GripBelowTop;
        [Min(0f)] public float GripInset;

        [Tooltip("İki yanı da bundan ince eşya tek elle tutulur (m).")]
        [Min(0f)] public float OneHandSize;

        [Tooltip("Tek elle tutulan eşyanın sapının yeri (m) ve ucunun yatması (derece).")]
        public Vector3 OneHandPoint;
        public Vector3 OneHandTilt;

        [Tooltip("Yakadan tutulan kişinin yakasının yeri ve iki elin arası (m).")]
        public Vector3 CollarPoint;
        [Min(0f)] public float CollarSpread;

        [Tooltip("Eşya bakışı en çok bu kadar izler: yukarı, aşağı (derece). İlki iki elle, ikincisi tek elle tutulan. Kişi izlemez.")]
        public Vector2 PitchLimit;
        public Vector2 OneHandPitchLimit;

        [Tooltip("Alınan eşyanın ele gelme süresi (sn).")]
        [Min(0f)] public float PullSeconds;
    }

    /// <summary>Tutulan eşya nerede durur, eller nereden tutar. Düz C#, test edilir.</summary>
    public static class HoldRules
    {
        /// <summary><see cref="HoldStyle.Auto"/> ise eşyanın boyuna bakar; tutma noktası verilmediyse ortası, ucu uzun kenarıdır.</summary>
        public static HoldShape Resolve(HoldStyle style, Bounds bounds, Vector3 gripPoint, Vector3 tip, float oneHandSize)
        {
            if (style != HoldStyle.Auto)
            {
                return new HoldShape(style, bounds, gripPoint, tip);
            }

            var size = bounds.size;
            var longest = size.y >= size.x && size.y >= size.z ? 1 : size.x >= size.z ? 0 : 2;
            var thin = true;
            for (var axis = 0; axis < 3; axis++)
            {
                thin &= axis == longest || size[axis] <= oneHandSize;
            }

            var along = Vector3.zero;
            along[longest] = 1f;
            return new HoldShape(thin ? HoldStyle.OneHand : HoldStyle.TwoHands, bounds, bounds.center, along);
        }

        /// <summary>
        /// Eşyanın duracağı yer ve dönüş. Her zaman tutanla birlikte döner; bakışı sınırlı izler: büyük eşya aşağı bakınca
        /// ekranı kapatmasın, eşya hiçbir bakışta gövdenin arkasına ya da kolun yetmediği yere gitmesin.
        /// </summary>
        /// <param name="swing">Tek elde tutulan eşyanın sallanması, göze göre (<see cref="MeleeSwing"/>).</param>
        public static Pose ItemPose(in HoldShape shape, Vector3 eye, float yaw, float pitch, in HoldSettings settings, Pose? swing = null)
        {
            var limit = shape.Style == HoldStyle.OneHand ? settings.OneHandPitchLimit : settings.PitchLimit;
            var limited = Mathf.Clamp(pitch, -limit.x, limit.y);
            switch (shape.Style)
            {
                case HoldStyle.OneHand:
                {
                    var view = Quaternion.Euler(limited, yaw, 0f);
                    var offset = swing ?? Pose.identity;
                    var rotation = view * offset.rotation * Quaternion.Euler(settings.OneHandTilt) * Quaternion.FromToRotation(shape.Tip, Vector3.up);
                    return new Pose(eye + view * (settings.OneHandPoint + offset.position) - rotation * shape.GripPoint, rotation);
                }

                case HoldStyle.Collar:
                {
                    var rotation = Quaternion.Euler(0f, yaw + 180f, 0f);
                    return new Pose(eye + Quaternion.Euler(0f, yaw, 0f) * settings.CollarPoint - rotation * shape.GripPoint, rotation);
                }

                default:
                {
                    var rotation = Quaternion.Euler(limited, yaw, 0f);
                    var center = new Vector3(0f, -settings.TopBelowEye - shape.Bounds.extents.y, settings.Near + shape.Bounds.extents.z);
                    return new Pose(eye + rotation * (center - shape.Bounds.center), rotation);
                }
            }
        }

        /// <summary>Bu el eşyayı tutuyor mu; tutuyorsa nereden (eşyaya göre).</summary>
        /// <param name="right">Tutanın sağ eli mi.</param>
        public static bool TryGetGrip(in HoldShape shape, bool right, in HoldSettings settings, out HandGrip grip)
        {
            var side = right ? 1f : -1f;
            switch (shape.Style)
            {
                case HoldStyle.OneHand:
                    grip = new HandGrip(shape.GripPoint, shape.Tip);
                    return right;
                case HoldStyle.Collar:
                    // Kişinin yüzü tutana dönük: tutanın sağı onun solu.
                    grip = new HandGrip(shape.GripPoint + Vector3.left * (side * settings.CollarSpread * 0.5f), Vector3.up);
                    return true;
                default:
                    var box = shape.Bounds;
                    grip = new HandGrip(
                        new Vector3(
                            box.center.x + box.extents.x * side,
                            Mathf.Max(box.center.y, box.max.y - settings.GripBelowTop),
                            Mathf.Min(box.center.z, box.min.z + settings.GripInset)),
                        Vector3.up);
                    return true;
            }
        }

        /// <summary>
        /// Bileğin yeri ve dönüşü (z parmaklar, y elin sırtı): avuç tutma noktasında, avuç içi eşyaya bakar, kol omuzdan gelir.
        /// </summary>
        /// <param name="palm">Avucun değdiği noktanın sağ bileğe göre yeri; sol elde aynalanır.</param>
        public static Pose Wrist(HandGrip grip, bool right, Vector3 shoulder, Vector3 palm)
        {
            var arm = grip.Point - shoulder;
            arm = arm.sqrMagnitude > 0.0001f ? arm.normalized : Vector3.forward;
            var thumb = Vector3.ProjectOnPlane(grip.Thumb, arm);
            thumb = thumb.sqrMagnitude > 0.0001f ? thumb.normalized : Vector3.up;
            var back = Vector3.Cross(arm, right ? -thumb : thumb);
            var rotation = Quaternion.LookRotation(arm, back);
            var contact = right ? palm : new Vector3(-palm.x, palm.y, palm.z);
            return new Pose(grip.Point - rotation * contact, rotation);
        }

        /// <summary>Eşya bulunduğu yerden ele yumuşak gelir.</summary>
        public static Pose Pull(Pose from, Pose to, float elapsed, float seconds)
        {
            var t = seconds <= 0f ? 1f : Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / seconds));
            return new Pose(Vector3.Lerp(from.position, to.position, t), Quaternion.Slerp(from.rotation, to.rotation, t));
        }
    }
}
