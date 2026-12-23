using UnityEngine;

namespace MrWashee.Characters
{
    /// <summary>Kısa bir el hareketi (yumruk, itme, dokunma): çıkar, değer, döner. Düz C#, test edilir.</summary>
    public sealed class ReachMotion
    {
        /// <summary>El bu payda hedefe varır, bu paya kadar orada kalır: düşük kare hızında da değdiği kare çizilir.</summary>
        private const float Arrives = 0.35f;
        private const float Leaves = 0.55f;

        private float _elapsed = -1f;
        private float _seconds;

        public bool Active => _elapsed >= 0f;

        /// <summary>0 = el yerinde, 1 = hedefte.</summary>
        public float Weight
        {
            get
            {
                if (!Active)
                {
                    return 0f;
                }

                var t = Mathf.Clamp01(_elapsed / _seconds);
                return t < Arrives ? Mathf.SmoothStep(0f, 1f, t / Arrives)
                    : t <= Leaves ? 1f
                    : Mathf.SmoothStep(1f, 0f, (t - Leaves) / (1f - Leaves));
            }
        }

        public void Begin(float seconds)
        {
            _seconds = Mathf.Max(0.01f, seconds);
            _elapsed = 0f;
        }

        public void Tick(float deltaTime)
        {
            if (!Active)
            {
                return;
            }

            _elapsed += deltaTime;
            if (_elapsed >= _seconds)
            {
                _elapsed = -1f;
            }
        }

        /// <summary>Kol yetmiyorsa gövdenin hedefe atılacağı yol (yatay, en çok <paramref name="longest"/> m).</summary>
        public static Vector3 Lunge(Vector3 shoulder, Vector3 target, float armLength, float longest)
        {
            var to = target - shoulder;
            var height = to.y;
            to.y = 0f;
            var distance = to.magnitude;
            if (distance < 0.0001f)
            {
                return Vector3.zero;
            }

            var reach = Mathf.Sqrt(Mathf.Max(0f, armLength * armLength - height * height));
            return to / distance * Mathf.Clamp(distance - reach, 0f, longest);
        }
    }
}
