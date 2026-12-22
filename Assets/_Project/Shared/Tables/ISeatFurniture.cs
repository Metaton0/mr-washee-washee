using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Shared
{
    /// <summary>Müşterinin altına çekebildiği sandalye (#159). Yalnızca host çağırır; yeri ağdan herkese gider.</summary>
    public interface ISeatFurniture
    {
        /// <summary>Sandalyenin şu anki yeri.</summary>
        Vector3 Position { get; }

        /// <summary>Elde tutulmuyor, kırılmamış ve başkası oturmuyor mu.</summary>
        bool IsFree { get; }

        /// <summary>Sandalyeyi oturanın altına koyar; kalkana kadar altında kalır, itilmez.</summary>
        void PullUnder(Transform occupant);

        /// <summary>Oturan kalktı: sandalye yeniden serbest.</summary>
        void StandUp();
    }

    /// <summary>Sandalye seçimi.</summary>
    public static class SeatFurniture
    {
        /// <summary>Verilen yere en yakın boş sandalye; <paramref name="reach"/> içinde yoksa <c>null</c>.</summary>
        public static ISeatFurniture Nearest(IEnumerable<ISeatFurniture> chairs, Vector3 position, float reach)
        {
            ISeatFurniture best = null;
            foreach (var chair in chairs)
            {
                var distance = Vector3.Distance(chair.Position, position);
                if (chair.IsFree && distance <= reach)
                {
                    best = chair;
                    reach = distance;
                }
            }

            return best;
        }
    }
}
