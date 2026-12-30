using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>İtme kuralının sayıları (<see cref="SpringDoorConfig"/>).</summary>
    public readonly struct SpringDoorRules
    {
        public SpringDoorRules(float pushReach, float holdReach, float minApproachSpeed, float lookAheadSeconds, float maxReach)
        {
            PushReach = pushReach;
            HoldReach = holdReach;
            MinApproachSpeed = minApproachSpeed;
            LookAheadSeconds = lookAheadSeconds;
            MaxReach = maxReach;
        }

        public float PushReach { get; }
        public float HoldReach { get; }
        public float MinApproachSpeed { get; }
        public float LookAheadSeconds { get; }
        public float MaxReach { get; }
    }

    /// <summary>
    /// Yaylı kapıyı kimin hangi yöne ittiğine karar verir (#199, Öneri). Düz C#, yalnızca host çalıştırır.
    /// Kapı gelenin önünden öbür yana açılır; geçiş bitene kadar (kapı ağzı boşalana kadar) yönünü değiştirmez.
    /// </summary>
    public sealed class SpringDoorLogic
    {
        private int _candidate;
        private bool _held;

        /// <summary>+1: kanat +Z'ye açılıyor, −1: −Z'ye, 0: kimse itmiyor (yay kapatır).</summary>
        public int Direction { get; private set; }

        /// <summary>Fizik adımının başında çağrılır.</summary>
        public void Begin()
        {
            _candidate = 0;
            _held = false;
        }

        /// <param name="depth">Kapı düzlemine uzaklık (m); − sokak/ön yüz, + içerisi.</param>
        /// <param name="speed">Aynı eksende hız (m/sn).</param>
        public void Add(float depth, float speed, SpringDoorRules rules)
        {
            var distance = Mathf.Abs(depth);
            var approach = depth < 0f ? speed : -speed;
            var reach = Mathf.Min(rules.PushReach + Mathf.Max(0f, approach) * rules.LookAheadSeconds, rules.MaxReach);
            var pushes = distance <= rules.HoldReach || (distance <= reach && approach >= rules.MinApproachSpeed);
            // Geçip uzaklaşan kişi kanadın süpürdüğü yerden çıkana kadar kapı üstüne kapanmaz.
            if (!pushes && !(Direction != 0 && distance <= rules.PushReach && depth * Direction > 0f))
            {
                return;
            }

            _held = true;
            if (_candidate == 0)
            {
                // Kapı düzleminin üstündeyken yönü hız söyler.
                _candidate = distance < 0.05f && Mathf.Abs(speed) > 0.01f ? (speed > 0f ? 1 : -1) : (depth < 0f ? 1 : -1);
            }
        }

        /// <summary>Fizik adımının sonunda çağrılır; güncel yönü döner.</summary>
        public int End()
        {
            Direction = !_held ? 0 : Direction != 0 ? Direction : _candidate;
            return Direction;
        }
    }
}
