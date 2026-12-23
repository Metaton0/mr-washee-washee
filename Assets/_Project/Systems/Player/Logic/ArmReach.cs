using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>Ekrandaki elin bir hedefe uzanması: bileğin yeri ve kolun esnemesi. Düz C#, test edilir.</summary>
    public readonly struct ArmReach
    {
        private ArmReach(Vector3 wrist, float stretch)
        {
            Wrist = wrist;
            Stretch = stretch;
        }

        public Vector3 Wrist { get; }

        /// <summary>Kolun boyuna esnemesi (1 = kendi boyu).</summary>
        public float Stretch { get; }

        /// <summary>Bu dönüşteki elin ucunu tam hedefe getiren bilek yeri (el, kolun çizgisinden biraz yatık durur).</summary>
        /// <param name="tip">Elin ucunun bileğe göre yeri (esnemeden).</param>
        public Vector3 WristFor(Vector3 shoulder, Quaternion hand, Vector3 tip)
        {
            var end = Wrist + (Wrist - shoulder).normalized * (tip.z * Stretch);
            return end - hand * new Vector3(tip.x, tip.y, tip.z * Stretch);
        }

        /// <summary>
        /// Elin ucu (yumruk, parmak ucu) hedefe değecek biçimde uzanır. Hedef erişimden uzaksa o yönde en ileri noktaya gider;
        /// çok yakınsa bilek <paramref name="shortest"/>'ten geri çekilmez.
        /// </summary>
        /// <param name="shoulder">Omuz (göze göre).</param>
        /// <param name="target">Değilecek nokta (göze göre).</param>
        /// <param name="tip">Elin ucunun bilekten uzaklığı (m).</param>
        /// <param name="armLength">Kolun esnemeden yettiği boy (m).</param>
        /// <param name="stretch">Vuruşta kolun en az esnemesi (oran).</param>
        /// <param name="shortest">Bileğin omuza en yakın olabileceği uzaklık (m).</param>
        /// <param name="farthest">Hedefin gözden en uzak kabul edildiği yer (m).</param>
        public static ArmReach Toward(Vector3 shoulder, Vector3 target, float tip, float armLength, float stretch, float shortest, float farthest)
        {
            target = Vector3.ClampMagnitude(target, farthest);
            var line = target - shoulder;
            var length = line.magnitude;
            var direction = length > 0.0001f ? line / length : Vector3.forward;
            var scale = Mathf.Max(1f + stretch, length / (armLength + tip));
            var wrist = length - tip * scale;
            if (wrist < shortest)
            {
                wrist = shortest;
                scale = Mathf.Clamp((length - wrist) / Mathf.Max(0.0001f, tip), 1f, scale);
            }

            return new ArmReach(shoulder + direction * wrist, scale);
        }
    }
}
