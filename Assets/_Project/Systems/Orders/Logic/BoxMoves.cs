using System;
using MrWashee.Characters;
using UnityEngine;

namespace MrWashee.Orders
{
    /// <summary>Kuryenin ve hırsızın koliyle yaptığı (ağda bayt olarak gider).</summary>
    public enum BoxAct : byte
    {
        None = 0,
        Carry = 1,

        /// <summary>Eğilip yere bırakır.</summary>
        PutDown = 2,

        /// <summary>Eğilip yerden kaldırır.</summary>
        PickUp = 3,

        /// <summary>Yere serilince elinden düştü: koli yerde, eller boş.</summary>
        Dropped = 4
    }

    /// <summary>Koliyi tutan kişinin duruşu; yerler kişiye göre (x sağ, y yukarı, z öne).</summary>
    public struct BoxPose
    {
        public SeatActing Hands;

        /// <summary>Çömelme (m).</summary>
        public float Squat;

        /// <summary>Kolinin ortası.</summary>
        public Pose Box;
    }

    /// <summary>
    /// Koliyi iki elle taşıma, yere bırakma, yerden kaldırma (#187, düz C#). Eller hep kolinin iki yanındadır; yere uzanırken kişi
    /// çömelir ve öne eğilir. Sayılar kurye ve hırsız prefab'ında.
    /// </summary>
    [Serializable]
    public sealed class BoxMoves
    {
        [Tooltip("Kolinin boyu (m).")]
        [SerializeField] private Vector3 _size = new Vector3(0.6f, 0.4f, 0.45f);

        [Tooltip("Taşırken kolinin ortası (m).")]
        [SerializeField] private Vector3 _carry = new Vector3(0f, 1.02f, 0.42f);

        [Tooltip("Ellerin yeri: kolinin üstünden aşağı, yakın yüzünden içeri (m).")]
        [SerializeField] private Vector2 _grip = new Vector2(0.17f, 0.12f);

        [SerializeField, Range(0f, 1f)] private float _curl = 0.35f;

        [Tooltip("Yere bırakma ve yerden kaldırma süresi (sn); kaldırırken sürenin bu payı eğilmeye gider.")]
        [SerializeField, Min(0.05f)] private float _putSeconds = 0.7f;
        [SerializeField, Min(0.05f)] private float _pickSeconds = 0.7f;
        [SerializeField, Range(0.05f, 0.9f)] private float _bendShare = 0.4f;

        [Tooltip("Bıraktıktan sonra doğrulup yürüyene kadar (sn).")]
        [SerializeField, Min(0f)] private float _riseSeconds = 0.3f;

        [Tooltip("Yerdeki koliye uzanırken çömelme (m) ve öne eğilme (derece); yüksekteki koliye daha az.")]
        [SerializeField, Min(0f)] private float _squat = 0.45f;
        [SerializeField] private float _lean = 42f;

        public Vector3 Size => _size;

        public float RiseSeconds => _riseSeconds;

        /// <summary>Kaldırmaya başladıktan kaç sn sonra eller kolide.</summary>
        public float GrabSeconds => _pickSeconds * _bendShare;

        /// <summary>Hareketin süresi (sn); taşıma sürer, 0.</summary>
        public float SecondsOf(BoxAct act) => act == BoxAct.PutDown ? _putSeconds : act == BoxAct.PickUp ? _pickSeconds : 0f;

        /// <summary>Yerdeki koli hangi yanından tutulur (çeyrek dönüş): enine duran kısa yanlarından. Kalan açı kaldırırken düzelir.</summary>
        public static int QuartersOf(Quaternion box) => Mathf.RoundToInt(Yaw(box) / 90f);

        /// <param name="seconds">Harekete başlayalı geçen süre.</param>
        /// <param name="ground">Kolinin yerdeki (bırakılacağı ya da alındığı) ortası; taşırken önemsiz.</param>
        /// <param name="quarters">Elde duruşu (<see cref="QuartersOf"/>); taşıyan dönse de değişmez.</param>
        /// <param name="shoulder">Sağ omuz; sol aynalanır.</param>
        public BoxPose Pose(BoxAct act, float seconds, Pose ground, int quarters, Vector3 shoulder)
        {
            var size = quarters % 2 == 0 ? _size : new Vector3(_size.z, _size.y, _size.x);
            var carry = new Pose(_carry, Quaternion.Euler(0f, quarters * 90f, 0f));
            var away = 0f; // 0 = elde, 1 = yerde
            var bend = 0f;
            if (act == BoxAct.PutDown)
            {
                away = bend = Smooth(seconds / _putSeconds);
            }
            else if (act == BoxAct.PickUp)
            {
                var time = seconds / _pickSeconds;
                away = 1f - Smooth(Mathf.InverseLerp(_bendShare, 1f, time));
                bend = Smooth(time / _bendShare) * away;
            }

            // Yüksekteki (rafta, başka kolinin üstünde) koliye o kadar eğilmez.
            bend *= Mathf.InverseLerp(_carry.y, _size.y * 0.5f, ground.position.y);
            var pose = new BoxPose
            {
                Squat = _squat * bend,
                Box = new Pose(Vector3.Lerp(carry.position, ground.position, away), Quaternion.Slerp(carry.rotation, ground.rotation, away))
            };
            var skew = Quaternion.Euler(0f, Yaw(pose.Box.rotation) - quarters * 90f, 0f);
            var toBox = Quaternion.Inverse(skew);
            var hands = CarryPoses.Box(new Bounds(Vector3.zero, size), toBox * (shoulder - pose.Box.position), _grip.x, _grip.y, _curl);
            pose.Hands = new SeatActing
            {
                Right = Turned(hands.Right, skew, pose.Box.position),
                Left = Turned(hands.Left, skew, pose.Box.position),
                Lean = _lean * bend
            };
            return pose;
        }

        /// <summary>Elden düşen koli: <paramref name="from"/>'dan yerdeki yerine iner.</summary>
        /// <param name="gravity">Yerçekimi (m/sn², artı).</param>
        public static Pose Fall(Pose from, Pose ground, float seconds, float gravity)
        {
            var height = from.position.y - ground.position.y;
            var fallen = 0.5f * gravity * seconds * seconds;
            if (fallen >= height)
            {
                return ground;
            }

            var share = Mathf.Sqrt(fallen / height);
            var at = Vector3.Lerp(from.position, ground.position, share);
            at.y = from.position.y - fallen;
            return new Pose(at, Quaternion.Slerp(from.rotation, ground.rotation, share));
        }

        private static HandPose Turned(HandPose hand, Quaternion turn, Vector3 around) =>
            new HandPose(around + turn * hand.Wrist, turn * hand.Fingers, turn * hand.Palm, hand.Curl);

        private static float Yaw(Quaternion rotation)
        {
            var forward = rotation * Vector3.forward;
            return Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
        }

        private static float Smooth(float share) => Mathf.SmoothStep(0f, 1f, share);
    }
}
