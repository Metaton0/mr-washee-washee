using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Orders
{
    /// <summary>Kuryenin paketi bırakacağı yer (#187, düz C#): teslim noktası doluysa bir yanı.</summary>
    public static class DropSpots
    {
        /// <param name="step">Yan yana iki paketin ortaları arası, yönüyle (m).</param>
        /// <param name="taken">Yerdeki paketler ve yoldaki kuryelerin bırakacağı yerler.</param>
        public static Vector3 Free(Vector3 drop, Vector3 step, IReadOnlyList<Vector3> taken)
        {
            var spot = drop;
            for (var i = 0; i <= taken.Count * 2 && IsTaken(spot, step.magnitude, taken); i++)
            {
                spot += step;
            }

            return spot;
        }

        private static bool IsTaken(Vector3 spot, float room, IReadOnlyList<Vector3> taken)
        {
            foreach (var other in taken)
            {
                var gap = other - spot;
                gap.y = 0f;
                if (gap.magnitude < room * 0.95f)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
