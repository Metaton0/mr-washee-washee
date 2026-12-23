using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Upgrades
{
    /// <summary>
    /// Eşya ve oda seviyeleri (docs/26 §6, Öneri; sayılar docs/10 "Eşya seviyeleri"). Id'ler Venue'deki seviye görünüşlerinin
    /// (<c>TierOnly</c>) grup id'siyle aynıdır. Kodda sayı yok.
    /// </summary>
    [CreateAssetMenu(fileName = "ItemTierConfig", menuName = "MrWashee/Upgrades/Item Tier Config")]
    public sealed class ItemTierConfig : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            [Tooltip("Sabit metin id (kayıtta durur), ör. item.machine_1, room.laundromat.surface.")]
            public string id = "item.machine_1";

            [Tooltip("Adının metin anahtarı (UI tablosu).")]
            public string nameKey = "tier.item.machine";

            [Min(0)] public int priceTo2 = 250;
            [Min(0)] public int priceTo3 = 600;

            [Tooltip("Bu günün sonundan itibaren yenilenebilir.")]
            [Min(1)] public int unlockDay = 1;

            [Tooltip("Önce alınmış olması gereken geliştirmenin id'si (ör. table_3). Boş: koşul yok.")]
            public string requiresUpgrade = "";
        }

        [Tooltip("Yeni oyunda her şeyin seviyesi (1 = köhne).")]
        [Range(1, 3)][SerializeField] private int _startTier = 1;

        [SerializeField] private List<Entry> _entries = new List<Entry>();

        public int StartTier => _startTier;
        public IReadOnlyList<Entry> Entries => _entries;

        public List<TierSpec> CreateSpecs()
        {
            var list = new List<TierSpec>();
            foreach (var e in _entries)
            {
                if (e != null && !string.IsNullOrEmpty(e.id))
                {
                    list.Add(new TierSpec(e.id, e.nameKey, e.priceTo2, e.priceTo3, e.unlockDay, e.requiresUpgrade));
                }
            }

            return list;
        }
    }
}
