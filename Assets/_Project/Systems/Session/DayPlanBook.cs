using System;
using System.Collections.Generic;
using MrWashee.DayCycle;

namespace MrWashee.Session
{
    /// <summary>
    /// Gün numarası → o günün planı (açık süre + gün olayları). Tanımı olmayan gün varsayılan süreyle, olaysız açılır.
    /// Düz C#.
    /// </summary>
    public sealed class DayPlanBook
    {
        private readonly Dictionary<int, DayPlan> _plans = new Dictionary<int, DayPlan>();
        private readonly float _defaultOpenSeconds;

        public DayPlanBook(IEnumerable<DayPlan> plans, float defaultOpenSeconds)
        {
            if (defaultOpenSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(defaultOpenSeconds), "Açık süre pozitif olmalı.");
            }

            _defaultOpenSeconds = defaultOpenSeconds;
            if (plans == null)
            {
                return;
            }

            foreach (var plan in plans)
            {
                if (plan != null)
                {
                    _plans[plan.DayNumber] = plan;
                }
            }
        }

        public DayPlan PlanFor(int dayNumber) =>
            _plans.TryGetValue(dayNumber, out var plan) ? plan : new DayPlan(dayNumber, _defaultOpenSeconds, Array.Empty<DayEventEntry>());
    }
}
