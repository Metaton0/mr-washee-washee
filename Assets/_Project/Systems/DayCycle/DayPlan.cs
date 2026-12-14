using System;
using System.Collections.Generic;
using System.Linq;

namespace MrWashee.DayCycle
{
    /// <summary>
    /// Bir günün çalışma zamanı verisi (düz C#): numara, açık kalma süresi ve zamana göre sıralı olaylar.
    /// <see cref="DayDefinition"/> (ScriptableObject) bunu üretir; testler doğrudan kurar.
    /// </summary>
    public sealed class DayPlan
    {
        public int DayNumber { get; }

        public float OpenDurationSeconds { get; }

        public IReadOnlyList<DayEventEntry> Events { get; }

        /// <exception cref="ArgumentOutOfRangeException">Gün numarası 1'den küçükse ya da süre pozitif değilse.</exception>
        /// <exception cref="ArgumentException">Olay listesinde boş eleman varsa.</exception>
        public DayPlan(int dayNumber, float openDurationSeconds, IEnumerable<DayEventEntry> events)
        {
            if (dayNumber < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(dayNumber), "Gün numarası 1'den başlar.");
            }

            if (openDurationSeconds <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(openDurationSeconds), "Açık kalma süresi pozitif olmalı.");
            }

            var list = events == null ? new List<DayEventEntry>() : events.ToList();
            if (list.Any(e => e == null))
            {
                throw new ArgumentException("Olay listesinde boş eleman var.", nameof(events));
            }

            DayNumber = dayNumber;
            OpenDurationSeconds = openDurationSeconds;

            // OrderBy kararlıdır: aynı zamandaki olaylar listedeki sırasını korur.
            Events = list.OrderBy(e => e.TimeSeconds).ToList().AsReadOnly();
        }
    }
}
