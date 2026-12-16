using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>
    /// Hangi gün hangi tipten kaç müşteri gelir ve gün içine nasıl dağılır (docs/10 demo akışı tablosu).
    /// Yeni gün ya da tip: yeni satır; kod değişmez.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Customers/Arrival Config", fileName = "CustomerArrivalConfig")]
    public sealed class CustomerArrivalConfig : ScriptableObject
    {
        [Serializable]
        public struct TypeCount
        {
            public CustomerTypeDefinition Type;
            [Min(0)] public int Count;
        }

        [Serializable]
        public struct DayArrivals
        {
            [Min(1)] public int DayNumber;
            public TypeCount[] Counts;
        }

        [Tooltip("Gün başına adetler (5 oyuncu). docs/10: 1. gün 10 çamaşır + 6 eski müşteri …")]
        [SerializeField] private DayArrivals[] _days = Array.Empty<DayArrivals>();

        [Tooltip("İlk müşterinin en erken geliş zamanı (sn, gün başından). Öneri.")]
        [SerializeField, Min(0f)] private float _firstArrivalSeconds = 10f;

        [Tooltip("Son müşterinin en geç gelişi, açık kalma süresinin oranı. Öneri: 0,85 (son müşteri kapanıştan önce işini bitirsin).")]
        [SerializeField, Range(0.1f, 1f)] private float _lastArrivalFraction = 0.85f;

        [Tooltip("Gün tabloda yoksa kullanılan satır: son tanımlı gün. Öneri.")]
        [SerializeField] private bool _repeatLastDay = true;

        public float FirstArrivalSeconds => _firstArrivalSeconds;

        public float LastArrivalFraction => _lastArrivalFraction;

        /// <summary>Tablodaki tüm tipler (tekrarsız).</summary>
        public IEnumerable<CustomerTypeDefinition> Types
        {
            get
            {
                var seen = new HashSet<CustomerTypeDefinition>();
                foreach (var day in _days)
                {
                    if (day.Counts == null)
                    {
                        continue;
                    }

                    foreach (var entry in day.Counts)
                    {
                        if (entry.Type != null && seen.Add(entry.Type))
                        {
                            yield return entry.Type;
                        }
                    }
                }
            }
        }

        /// <summary>Günün adetleri; gün yoksa (ve <c>_repeatLastDay</c>) en büyük numaralı günün satırı.</summary>
        public List<ArrivalCount> CountsFor(int dayNumber)
        {
            var result = new List<ArrivalCount>();
            DayArrivals? chosen = null;
            foreach (var day in _days)
            {
                if (day.DayNumber == dayNumber)
                {
                    chosen = day;
                    break;
                }

                if (_repeatLastDay && day.DayNumber < dayNumber && (chosen == null || day.DayNumber > chosen.Value.DayNumber))
                {
                    chosen = day;
                }
            }

            if (chosen?.Counts == null)
            {
                return result;
            }

            foreach (var entry in chosen.Value.Counts)
            {
                if (entry.Type != null)
                {
                    result.Add(new ArrivalCount(entry.Type.Id, entry.Count));
                }
            }

            return result;
        }

        /// <summary>Testler ve editör araçları için.</summary>
        public void SetDays(DayArrivals[] days) => _days = days ?? Array.Empty<DayArrivals>();
    }
}
