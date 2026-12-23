using System;
using MrWashee.Characters;
using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>Alarmda masadaki müşterinin tepkisi (#164, öneri). Sayılar ağdan gider, değiştirilmez.</summary>
    public enum PanicAct : byte
    {
        None = 0,

        /// <summary>Elleri havada donup kalır.</summary>
        Freeze = 1,

        /// <summary>Masanın altına girer.</summary>
        Hide = 2,

        /// <summary>Çamaşır katlıyormuş gibi yapar.</summary>
        Fold = 3,
    }

    public static class PanicActs
    {
        /// <summary>Aynı müşteri hep aynı tepkiyi verir; yan yana gelen numaralar farklı davranır.</summary>
        public static PanicAct For(int customerId) => (PanicAct)(1 + Math.Abs(customerId) % 3);
    }

    /// <summary>Alarm tepkilerinin duruşları. Yükseklikler masa üstüne, <see cref="_chest"/> başa göredir.</summary>
    [Serializable]
    public sealed class PanicMoves
    {
        [Tooltip("Donan: sağ elin başa göre yeri (m); sol el aynalanır.")]
        [SerializeField] private Vector3 _handsUp = new Vector3(0.27f, 0.12f, 0.14f);

        [Tooltip("Donanın titremesi: genlik (m), hız.")]
        [SerializeField] private Vector2 _tremble = new Vector2(0.006f, 38f);

        [Tooltip("Katlayan: ellerin masa üstünden yüksekliği, öne uzaklığı, yana açıklığı (m).")]
        [SerializeField] private Vector3 _fold = new Vector3(0.21f, 0.16f, 0.30f);

        [Tooltip("Bir katlamanın süresi (sn).")]
        [SerializeField, Min(0.2f)] private float _foldSeconds = 1.5f;

        [Tooltip("Masanın altına giren: kalçanın inişi, öne kayması (m), öne eğilme (derece), girişin süresi (sn).")]
        [SerializeField] private Vector4 _crawl = new Vector4(0.74f, 0.30f, 98f, 0.7f);

        public float CrawlDrop => _crawl.x;
        public float CrawlForward => _crawl.y;
        public float CrawlSeconds => Mathf.Max(0.05f, _crawl.w);

        /// <summary>Katlamanın ilerlemesi 0-1 (0 açık, 1 katlı); tişörtün şekli de bunu izler.</summary>
        public float FoldPhase(float time)
        {
            var t = Mathf.Repeat(time / _foldSeconds, 1f);
            return t < 0.45f ? Mathf.SmoothStep(0f, 1f, t / 0.45f) : t < 0.7f ? 1f : Mathf.SmoothStep(1f, 0f, (t - 0.7f) / 0.3f);
        }

        /// <summary>İki elin ortası, kişiye göre: katlanan tişörtün yeri.</summary>
        public Vector3 FoldPoint(float top, float time) => new Vector3(0f, top + _fold.y - 0.07f * FoldPhase(time), _fold.z);

        public SeatActing Pose(PanicAct act, float top, Vector3 head, float time)
        {
            switch (act)
            {
                case PanicAct.Freeze:
                {
                    var shake = Mathf.Sin(time * _tremble.y) * _tremble.x;
                    var hand = new HandPose(head + _handsUp + Vector3.up * shake, new Vector3(-0.1f, 1f, 0.05f), new Vector3(0f, 0.05f, 1f), 0.04f);
                    var left = new HandPose(head + _handsUp - Vector3.up * shake, hand.Fingers, hand.Palm, hand.Curl).Mirrored();
                    left.Wrist.x = head.x - _handsUp.x;
                    return new SeatActing { Left = left, Right = hand, Lean = -8f, Nod = -4f, Turn = shake * 300f };
                }

                case PanicAct.Fold:
                {
                    var phase = FoldPhase(time);
                    var point = FoldPoint(top, time);
                    var right = new HandPose(point + new Vector3(Mathf.Lerp(_fold.x, 0.08f, phase), 0.02f + 0.05f * Mathf.Sin(phase * Mathf.PI), -0.03f),
                        new Vector3(-0.35f, -0.1f, 0.9f), new Vector3(-0.7f, -0.7f, 0f), 0.45f);
                    return new SeatActing { Left = right.Mirrored(), Right = right, Lean = 10f, Nod = 14f, Turn = Mathf.Sin(time * 1.7f) * 16f };
                }

                case PanicAct.Hide:
                {
                    // Başını elleriyle örter.
                    var hand = new HandPose(head + new Vector3(0.1f, 0.05f, -0.02f), new Vector3(-0.7f, 0.2f, -0.6f), new Vector3(-0.5f, -0.8f, 0f), 0.3f);
                    var left = hand.Mirrored();
                    left.Wrist.x = head.x - 0.1f;
                    return new SeatActing { Left = left, Right = hand, Lean = _crawl.z, Nod = 22f };
                }

                default:
                    return default;
            }
        }
    }
}
