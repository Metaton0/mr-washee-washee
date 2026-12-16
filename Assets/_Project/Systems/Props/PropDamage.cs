using System;

namespace MrWashee.Props
{
    /// <summary>
    /// Tek bir eşyanın hasarı, düz C# (host). Çarpmalar sayılır; yeterince sert vuruş birikince eşya kırılır.
    /// </summary>
    public sealed class PropDamage
    {
        private float _lastHitTime = float.NegativeInfinity;

        public PropDamage(PropDamageRules rules)
        {
            Rules = rules ?? throw new ArgumentNullException(nameof(rules));
        }

        public PropDamageRules Rules { get; }

        /// <summary>Sayılan sert vuruşlar.</summary>
        public int Hits { get; private set; }

        public bool IsBroken { get; private set; }

        /// <summary>Host: bir çarpma bildirir.</summary>
        /// <param name="impactSpeed">Çarpma hızı (m/sn).</param>
        /// <param name="time">Şimdiki zaman (sn); sekmeleri ayıklamak için.</param>
        /// <returns>Eşya bu çarpmayla kırıldıysa <c>true</c>.</returns>
        public bool RegisterImpact(float impactSpeed, float time)
        {
            if (IsBroken || !(impactSpeed >= Rules.MinImpactSpeed))
            {
                return false;
            }

            if (time - _lastHitTime < Rules.HitCooldownSeconds)
            {
                return false;
            }

            _lastHitTime = time;
            Hits++;
            if (Hits < Rules.HitsToBreak)
            {
                return false;
            }

            IsBroken = true;
            return true;
        }

        /// <summary>Host: eşyayı sağlam hale getirir (yeni gün).</summary>
        public void Repair()
        {
            Hits = 0;
            IsBroken = false;
            _lastHitTime = float.NegativeInfinity;
        }
    }
}
