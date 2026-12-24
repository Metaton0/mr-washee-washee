using System;
using System.Collections.Generic;

namespace MrWashee.Upgrades
{
    /// <summary>Gün sonu ekranındaki bir satırın durumu.</summary>
    public enum BoardState
    {
        CanBuy = 0,
        TooExpensive = 1,

        /// <summary>Açılış günü bekleniyor.</summary>
        Locked = 2,

        /// <summary>Önce başka bir şey alınmalı.</summary>
        NeedsOther = 3
    }

    /// <summary>Gün sonu ekranında satışta olan bir şey: geliştirme, oda ya da yenileme.</summary>
    public readonly struct BoardItem
    {
        public BoardItem(string name, int price, BoardState state)
        {
            Name = name;
            Price = price;
            State = state;
        }

        public string Name { get; }

        public int Price { get; }

        public BoardState State { get; }
    }

    /// <summary>
    /// Gün sonu ekranının hesabı (#191, öneri): satırın durumu, sıradaki hedef ve mekanın ne kadarının yenilendiği. Düz C#.
    /// </summary>
    public static class UpgradeBoard
    {
        public static BoardState StateOf(bool unlocked, int price, int clean) =>
            !unlocked ? BoardState.Locked : clean >= price ? BoardState.CanBuy : BoardState.TooExpensive;

        /// <summary>Sıradaki hedef: parası yetmeyenlerin en ucuzu. Hepsi alınabiliyorsa <c>false</c>.</summary>
        public static bool TryNextGoal(IReadOnlyList<BoardItem> items, out BoardItem goal) => TryCheapest(items, BoardState.TooExpensive, out goal);

        private static bool TryCheapest(IReadOnlyList<BoardItem> items, BoardState state, out BoardItem cheapest)
        {
            cheapest = default;
            var found = false;
            foreach (var item in items)
            {
                if (item.State == state && (!found || item.Price < cheapest.Price))
                {
                    cheapest = item;
                    found = true;
                }
            }

            return found;
        }

        /// <summary>Paran hepsine yetiyorsa sırada bekleyen: günü gelmemişlerin en ucuzu.</summary>
        public static bool TryNextLocked(IReadOnlyList<BoardItem> items, out BoardItem next) => TryCheapest(items, BoardState.Locked, out next);

        /// <summary>Ekrandaki sıra: önce alınabilenler, sonra parası yetmeyenler, en altta kilitliler. Kendi içinde verildiği sıra.</summary>
        public static List<int> Order(IReadOnlyList<BoardItem> items)
        {
            var order = new List<int>();
            foreach (BoardState state in Enum.GetValues(typeof(BoardState)))
            {
                for (var i = 0; i < items.Count; i++)
                {
                    if (items[i].State == state)
                    {
                        order.Add(i);
                    }
                }
            }

            return order;
        }

        /// <summary>Hedefe ne kadar yaklaşıldı (0-1).</summary>
        public static float Progress(int clean, int price) =>
            price <= 0 ? 1f : Math.Max(0f, Math.Min(1f, clean / (float)price));

        /// <summary>Mekanın yenilenen payı (%): hepsi köhne 0, hepsi en iyi hâlinde 100.</summary>
        public static int RenewedPercent(IReadOnlyCollection<int> tiers)
        {
            var steps = 0;
            foreach (var tier in tiers)
            {
                steps += Math.Max(0, Math.Min(VenueTiers.MaxTier, tier) - VenueTiers.MinTier);
            }

            return tiers.Count == 0 ? 0 : steps * 100 / (tiers.Count * (VenueTiers.MaxTier - VenueTiers.MinTier));
        }
    }
}
