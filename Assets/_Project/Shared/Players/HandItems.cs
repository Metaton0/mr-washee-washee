using System;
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
        private static void Reset()
        {
            Items.Clear();
            PutDownAsked = null;
            Dropped = null;
            Giver = null;
        }

        /// <summary>Yerel oyuncu elindekini bırakmak istiyor. Eşyanın sahibi olan sistem dinler ve host'a sorar.</summary>
        public static event Action PutDownAsked;

        /// <summary>Oyuncu (numarası) elindekini yere bıraktı, her makinede: eldeki görüntü düşer.</summary>
        public static event Action<int> Dropped;

        /// <summary>Host: oyuncu (ilk sayı) elindekini müşteriye (ikinci sayı) uzattı; verildiyse true. Eşyanın sahibi olan sistem yazar.</summary>
        public static Func<int, int, bool> Giver { get; set; }

        /// <summary>Host: oyuncu elindekini müşteriye verir; elinde bir şey yoksa ya da verilemezse false.</summary>
        public static bool TryGive(int player, int customerId) => Of(player).Length > 0 && Giver != null && Giver(player, customerId);

        public static void AskPutDown() => PutDownAsked?.Invoke();

        public static void NotifyDropped(int player) => Dropped?.Invoke(player);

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
