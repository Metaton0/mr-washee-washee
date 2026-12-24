using System;
using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;

namespace MrWashee.DayCycle
{
    /// <summary>Havuzdaki bir olay: hangi günden sonra çıkabilir, ne sıklıkta.</summary>
    public readonly struct RandomEventOption
    {
        public string EventId { get; }

        public int FromDay { get; }

        public float Weight { get; }

        public RandomEventOption(string eventId, int fromDay, float weight)
        {
            EventId = eventId;
            FromDay = Math.Max(1, fromDay);
            Weight = Math.Max(0f, weight);
        }
    }

    /// <summary>
    /// Rastgele olaylar (docs/30, öneri), düz C#: hiçbir olay belli bir güne bağlı değildir; her gün kaç olay, hangileri ve ne zaman,
    /// oyunun tohumundan çekilir. Aynı tohum aynı olayları verir (kayıttan devam eden gün değişmez), her yeni oyun başka çıkar.
    /// Senaryolu olayların (çete, polis…) yerini almaz, onlara eklenir.
    /// </summary>
    public sealed class RandomEvents
    {
        private readonly List<RandomEventOption> _options;
        private readonly float[] _chances;
        private readonly float _windowStart;
        private readonly float _windowEnd;
        private readonly float _gapSeconds;

        /// <param name="chances">Günün 1., 2., … olayının çıkma şansı (0-1); önceki çıkmadıysa sonrakine bakılmaz.</param>
        /// <param name="windowStart">En erken an, açık sürenin oranı.</param>
        /// <param name="windowEnd">En geç an, açık sürenin oranı.</param>
        /// <param name="gapSeconds">Aynı günün başka bir olayına en az uzaklık (sn). Yer yoksa olay o gün çıkmaz.</param>
        public RandomEvents(IEnumerable<RandomEventOption> options, IEnumerable<float> chances, float windowStart, float windowEnd, float gapSeconds)
        {
            _options = (options ?? Enumerable.Empty<RandomEventOption>()).Where(o => !string.IsNullOrEmpty(o.EventId) && o.Weight > 0f).ToList();
            _chances = (chances ?? Enumerable.Empty<float>()).ToArray();
            _windowStart = Math.Max(0f, Math.Min(1f, windowStart));
            _windowEnd = Math.Max(_windowStart, Math.Min(1f, windowEnd));
            _gapSeconds = Math.Max(0f, gapSeconds);
        }

        /// <summary>Günün planına o günün rastgele olaylarını ekler. Olay çıkmadıysa planın kendisi döner.</summary>
        public DayPlan AddTo(DayPlan plan, RunSeed seed)
        {
            if (plan == null)
            {
                throw new ArgumentNullException(nameof(plan));
            }

            var ids = PickFor(plan.DayNumber, seed);
            if (ids.Count == 0)
            {
                return plan;
            }

            var random = seed.CreateRandom("DayCycle/eventTimes/day" + plan.DayNumber);
            var events = new List<DayEventEntry>(plan.Events);
            foreach (var id in ids)
            {
                // Günün senaryosunda zaten varsa ikinci kez gelmez.
                if (plan.Events.All(e => e.EventId != id) && TryPlace(plan.OpenDurationSeconds, events, random, out var time))
                {
                    events.Add(new DayEventEntry(time, id));
                }
            }

            return new DayPlan(plan.DayNumber, plan.OpenDurationSeconds, events);
        }

        /// <summary>
        /// O günün olayları. Dünkü olay bugün tekrar etmez; dünü bilmek için ilk günden itibaren aynı zarlar atılır.
        /// </summary>
        public IReadOnlyList<string> PickFor(int dayNumber, RunSeed seed)
        {
            var yesterday = new List<string>();
            for (var day = 1; day <= dayNumber; day++)
            {
                var random = seed.CreateRandom("DayCycle/events/day" + day);
                var today = new List<string>();
                foreach (var chance in _chances)
                {
                    if (random.NextDouble() >= chance)
                    {
                        break;
                    }

                    var id = Draw(day, today, yesterday, random);
                    if (id == null)
                    {
                        break;
                    }

                    today.Add(id);
                }

                yesterday = today;
            }

            return yesterday;
        }

        private string Draw(int day, List<string> today, List<string> yesterday, Random random)
        {
            var pool = _options.Where(o => o.FromDay <= day && !today.Contains(o.EventId) && !yesterday.Contains(o.EventId)).ToList();
            var roll = random.NextDouble() * pool.Sum(o => (double)o.Weight);
            foreach (var option in pool)
            {
                roll -= option.Weight;
                if (roll < 0d)
                {
                    return option.EventId;
                }
            }

            return pool.Count > 0 ? pool[pool.Count - 1].EventId : null;
        }

        private bool TryPlace(float openSeconds, List<DayEventEntry> events, Random random, out float time)
        {
            const int tries = 24;
            for (var i = 0; i < tries; i++)
            {
                var at = openSeconds * (_windowStart + ((float)random.NextDouble() * (_windowEnd - _windowStart)));
                if (events.All(e => Math.Abs(e.TimeSeconds - at) >= _gapSeconds))
                {
                    time = at;
                    return true;
                }
            }

            time = 0f;
            return false;
        }
    }
}
