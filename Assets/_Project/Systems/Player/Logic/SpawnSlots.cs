using System.Collections.Generic;

namespace MrWashee.Player
{
    /// <summary>
    /// Oyuncunun hangi doğma noktasına (<c>PlayerSpawn_1..5</c>) konacağı. Düz C#.
    /// Oyuncu sırası (<c>PlayerId</c>) kendi noktasını alır; doluysa ilk boş nokta; hepsi doluysa yine kendi noktası.
    /// </summary>
    public static class SpawnSlots
    {
        /// <returns>0'dan başlayan nokta sırası; nokta yoksa -1.</returns>
        public static int Pick(int playerOrder, ICollection<int> occupied, int slotCount)
        {
            if (slotCount <= 0)
            {
                return -1;
            }

            var preferred = ((playerOrder % slotCount) + slotCount) % slotCount;
            if (occupied == null || !occupied.Contains(preferred))
            {
                return preferred;
            }

            for (var i = 0; i < slotCount; i++)
            {
                if (!occupied.Contains(i))
                {
                    return i;
                }
            }

            return preferred;
        }
    }
}
