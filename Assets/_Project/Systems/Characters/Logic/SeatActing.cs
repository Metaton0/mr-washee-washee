using System;
using UnityEngine;

namespace MrWashee.Characters
{
    /// <summary>Bir elin duruşu, kişiye göre (x sağ, y yukarı, z öne).</summary>
    [Serializable]
    public struct HandPose
    {
        [Tooltip("Bileğin yeri (m).")]
        public Vector3 Wrist;

        [Tooltip("Parmakların gösterdiği yön.")]
        public Vector3 Fingers;

        [Tooltip("Avuç içinin baktığı yön.")]
        public Vector3 Palm;

        [Tooltip("Parmakların kapanması: 0 açık, 1 yumruk.")]
        [Range(0f, 1f)] public float Curl;

        public HandPose(Vector3 wrist, Vector3 fingers, Vector3 palm, float curl)
        {
            Wrist = wrist;
            Fingers = fingers;
            Palm = palm;
            Curl = curl;
        }

        /// <summary>Öbür ele aynalar.</summary>
        public HandPose Mirrored() => new HandPose(Flip(Wrist), Flip(Fingers), Flip(Palm), Curl);

        public HandPose Moved(Vector3 offset) => new HandPose(Wrist + offset, Fingers, Palm, Curl);

        public static HandPose Lerp(HandPose a, HandPose b, float t) => new HandPose(
            Vector3.LerpUnclamped(a.Wrist, b.Wrist, t),
            Vector3.Slerp(a.Fingers.normalized, b.Fingers.normalized, t),
            Vector3.Slerp(a.Palm.normalized, b.Palm.normalized, t),
            Mathf.Lerp(a.Curl, b.Curl, t));

        private static Vector3 Flip(Vector3 v) => new Vector3(-v.x, v.y, v.z);
    }

    /// <summary>Otururken üst gövdenin tamamı: iki el, eğilme, bakış.</summary>
    [Serializable]
    public struct SeatActing
    {
        public HandPose Left;
        public HandPose Right;

        [Tooltip("Öne eğilme (derece).")]
        public float Lean;

        [Tooltip("Başın öne eğilmesi (derece).")]
        public float Nod;

        [Tooltip("Başın yana dönmesi (derece); bakış hedefine eklenir.")]
        public float Turn;

        public static SeatActing Lerp(SeatActing a, SeatActing b, float t) => new SeatActing
        {
            Left = HandPose.Lerp(a.Left, b.Left, t),
            Right = HandPose.Lerp(a.Right, b.Right, t),
            Lean = Mathf.Lerp(a.Lean, b.Lean, t),
            Nod = Mathf.Lerp(a.Nod, b.Nod, t),
            Turn = Mathf.Lerp(a.Turn, b.Turn, t)
        };
    }
}
