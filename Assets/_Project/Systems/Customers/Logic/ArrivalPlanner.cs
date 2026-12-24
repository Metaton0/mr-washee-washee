using System;
using System.Collections.Generic;

namespace MrWashee.Customers
{
    /// <summary>Planlanan bir geliş: gün başından kaç saniye sonra, hangi tip.</summary>
    public readonly struct PlannedArrival
    {
        public float Time { get; }

        public string TypeId { get; }

        public PlannedArrival(float time, string typeId)
        {
            Time = time;
            TypeId = typeId;
        }
    }

    /// <summary>Bir günde bir tipten kaç müşteri gelir (docs/10 demo akışı tablosu).</summary>
    public readonly struct ArrivalCount
    {
        public string TypeId { get; }

        public int Count { get; }

        public ArrivalCount(string typeId, int count)
        {
            TypeId = typeId;
            Count = Math.Max(0, count);
        }
    }

    /// <summary>
    /// Gün içi geliş sırası: adetler oyuncu sayısı çarpanıyla ölçeklenir, zamanlar açık kalma penceresine
    /// tohumlu rastgele dağılır (docs/11 "Gün içi geliş sırası ... seed ile üretilir"). Düz C#.
    /// </summary>
    public static class ArrivalPlanner
    {
        /// <summary>
        /// Ölçeklenmiş adet. &gt; Öneri: en yakın tam sayıya yuvarlanır; tabloda 0'dan büyükse en az 1 müşteri gelir.
        /// </summary>
        public static int ScaledCount(int count, float flowMultiplier)
        {
            if (count <= 0)
            {
                return 0;
            }

            var scaled = (int)Math.Round(count * Math.Max(0f, flowMultiplier), MidpointRounding.AwayFromZero);
            return Math.Max(1, scaled);
        }

        /// <summary>Birlikte gelen grup: <paramref name="count"/> kişi, <paramref name="seconds"/> içine eşit aralıkla.</summary>
        public static List<PlannedArrival> Group(string typeId, int count, float start, float seconds)
        {
            var plan = new List<PlannedArrival>();
            for (var i = 0; i < count; i++)
            {
                plan.Add(new PlannedArrival(count > 1 ? start + (Math.Max(0f, seconds) * i / (count - 1)) : start, typeId));
            }

            return plan;
        }

        /// <summary>Geliş planı, zamana göre sıralı. Aynı tohum ve girdi aynı planı verir.</summary>
        /// <param name="windowStart">İlk gelişin en erken zamanı (sn).</param>
        /// <param name="windowEnd">Son gelişin en geç zamanı (sn); açık kalma süresini aşmamalı.</param>
        public static List<PlannedArrival> Build(IReadOnlyList<ArrivalCount> counts, float flowMultiplier,
            float windowStart, float windowEnd, Random random)
        {
            if (counts == null)
            {
                throw new ArgumentNullException(nameof(counts));
            }

            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }

            var start = Math.Max(0f, windowStart);
            var end = Math.Max(start, windowEnd);
            var plan = new List<PlannedArrival>();
            foreach (var entry in counts)
            {
                if (string.IsNullOrEmpty(entry.TypeId))
                {
                    continue;
                }

                var n = ScaledCount(entry.Count, flowMultiplier);
                for (var i = 0; i < n; i++)
                {
                    var time = start + (float)random.NextDouble() * (end - start);
                    plan.Add(new PlannedArrival(time, entry.TypeId));
                }
            }

            // Kararlı sıralama: eşit zamanda ekleme sırası korunur.
            var indexed = new List<KeyValuePair<int, PlannedArrival>>();
            for (var i = 0; i < plan.Count; i++)
            {
                indexed.Add(new KeyValuePair<int, PlannedArrival>(i, plan[i]));
            }

            indexed.Sort((a, b) =>
            {
                var byTime = a.Value.Time.CompareTo(b.Value.Time);
                return byTime != 0 ? byTime : a.Key.CompareTo(b.Key);
            });

            plan.Clear();
            foreach (var pair in indexed)
            {
                plan.Add(pair.Value);
            }

            return plan;
        }
    }
}
