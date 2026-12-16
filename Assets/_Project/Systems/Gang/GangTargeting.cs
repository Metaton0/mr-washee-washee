using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Gang
{
    /// <summary>Çetecinin hedef adayı: bir oyuncu.</summary>
    public readonly struct GangTargetCandidate
    {
        public GangTargetCandidate(PlayerId player, bool isBrawler, bool isDown, float distance)
        {
            Player = player;
            IsBrawler = isBrawler;
            IsDown = isDown;
            Distance = distance;
        }

        public PlayerId Player { get; }

        public bool IsBrawler { get; }

        public bool IsDown { get; }

        public float Distance { get; }
    }

    /// <summary>docs/11 "Çete": adamlar önce kavgacıya, sonra en yakın oyuncuya gider. Yerdeki oyuncuya vurulmaz.</summary>
    public static class GangTargeting
    {
        /// <returns>Hedef yoksa (herkes yerde ya da kimse yok) <c>false</c>.</returns>
        public static bool TryPick(IReadOnlyList<GangTargetCandidate> candidates, out PlayerId target)
        {
            target = default;
            if (candidates == null)
            {
                return false;
            }

            var found = false;
            var bestBrawler = false;
            var bestDistance = float.MaxValue;
            foreach (var c in candidates)
            {
                if (c.IsDown)
                {
                    continue;
                }

                var better = !found
                    || (c.IsBrawler && !bestBrawler)
                    || (c.IsBrawler == bestBrawler && c.Distance < bestDistance);
                if (better)
                {
                    found = true;
                    bestBrawler = c.IsBrawler;
                    bestDistance = c.Distance;
                    target = c.Player;
                }
            }

            return found;
        }
    }
}
