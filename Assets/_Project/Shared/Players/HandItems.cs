using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Shared
{
    /// <summary>
    /// Oyuncuların elinde görünen küçük eşyalar (ör. barmenin bardağı), bu makinede. Yalnızca görünüş: kimin ne taşıdığını
    /// ilgili sistem ağdan bilir ve buraya yazar, oyuncunun eli buradan okur.
    /// </summary>
    public static class HandItems
    {
        /// <summary>Barmenin taşıdığı içki.</summary>
        public const string Drink = "drink";

        private static readonly Dictionary<int, string> Items = new Dictionary<int, string>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Items.Clear();

        /// <summary>Oyuncunun elindekini yazar; boş id elini boşaltır.</summary>
        public static void Set(int player, string item)
        {
            if (string.IsNullOrEmpty(item))
            {
                Items.Remove(player);
            }
            else
            {
                Items[player] = item;
            }
        }

        /// <summary>Oyuncunun elindeki; yoksa boş metin.</summary>
        public static string Of(int player) => Items.TryGetValue(player, out var item) ? item : string.Empty;
    }
}
