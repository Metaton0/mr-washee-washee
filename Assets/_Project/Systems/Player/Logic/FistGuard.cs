using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Ekrandaki ellerin duruşu (#159): boşta ekranın altındadır ve görünmez, vururken gard alır, bir süre sonra iner.
    /// E'ye basınca sağ el uzanır. Yalnızca görsel. Düz C#, test edilir.
    /// </summary>
    public sealed class FistGuard
    {
        private float _hold;
        private float _reach = -1f;

        /// <summary>Gard: 0 = eller aşağıda, 1 = yukarıda.</summary>
        public float Weight { get; private set; }

        public bool IsReaching => _reach >= 0f;

        /// <summary>Uzanan elin ilerlemesi: 0 → 1 → 0.</summary>
        public float Reach { get; private set; }

        /// <summary>Elin ekranın altına inme payı: 0 = işte (gard, uzanma ya da taşıma), 1 = tamamen aşağıda, görünmez.</summary>
        public static float Lowered(float guard, float reach, float carry) =>
            (1f - Mathf.Clamp01(guard)) * (1f - Mathf.Clamp01(reach)) * (1f - Mathf.Clamp01(carry));

        public void Raise(float seconds) => _hold = Mathf.Max(_hold, seconds);

        public void BeginReach()
        {
            if (!IsReaching)
            {
                _reach = 0f;
            }
        }

        public void Tick(float deltaTime, float raiseSeconds, float lowerSeconds, float reachSeconds)
        {
            _hold = Mathf.Max(0f, _hold - deltaTime);
            var up = _hold > 0f;
            var seconds = up ? raiseSeconds : lowerSeconds;
            Weight = seconds <= 0f ? (up ? 1f : 0f) : Mathf.MoveTowards(Weight, up ? 1f : 0f, deltaTime / seconds);
            if (!IsReaching)
            {
                return;
            }

            _reach += reachSeconds <= 0f ? 1f : deltaTime / reachSeconds;
            Reach = Mathf.Sin(Mathf.Clamp01(_reach) * Mathf.PI);
            if (_reach >= 1f)
            {
                _reach = -1f;
                Reach = 0f;
            }
        }
    }
}
