using System;
using System.Collections.Generic;

namespace MrWashee.Venue
{
    /// <summary>
    /// Eşya ve oda seviyelerinin görünüş tarafı (docs/26 §6, #156). Seviyeyi Upgrades (build modu) belirler ve buraya yazar;
    /// sahnedeki <see cref="TierOnly"/>'ler buradan okur. Oyun yokken (editör, önizleme) her şey en üst seviyede (Cozy) görünür.
    /// Düz C#.
    /// </summary>
    public static class VenueTierState
    {
        public const string Counter = "item.counter";

        /// <summary>Çamaşırhanedeki <paramref name="index"/>. makine yuvası (yıkama + üstündeki kurutucu), 1'den.</summary>
        public static string Machine(int index) => "item.machine_" + index;

        /// <summary><paramref name="index"/>. gazino masası (sandalyeleriyle), 1'den.</summary>
        public static string Table(int index) => "item.table_" + index;

        /// <summary>Odanın duvar ve zemini (lambri, süs, kir).</summary>
        public static string Surface(string room) => "room." + room + ".surface";

        /// <summary>Odanın ışığı (renk/pozlama hacmi ve aplikler).</summary>
        public static string Light(string room) => "room." + room + ".light";

        public const int MinTier = 1;
        public const int MaxTier = 3;

        private static readonly Dictionary<string, int> Tiers = new Dictionary<string, int>(StringComparer.Ordinal);
        private static int _default = MaxTier;

        /// <summary>Seviyeler değişti.</summary>
        public static event Action Changed;

        /// <summary>Yazılmamış id'lerin seviyesi.</summary>
        public static int DefaultTier => _default;

        public static int Get(string id) => id != null && Tiers.TryGetValue(id, out var tier) ? tier : _default;

        /// <summary>Tüm seviyeleri değiştirir (host'un ya da ağdan gelen anlık görüntü).</summary>
        public static void Set(IEnumerable<KeyValuePair<string, int>> tiers, int defaultTier)
        {
            Tiers.Clear();
            if (tiers != null)
            {
                foreach (var pair in tiers)
                {
                    if (!string.IsNullOrEmpty(pair.Key))
                    {
                        Tiers[pair.Key] = Clamp(pair.Value);
                    }
                }
            }

            _default = Clamp(defaultTier);
            Changed?.Invoke();
        }

        /// <summary>Oturum kapanınca: her şey yeniden en üst seviyede.</summary>
        public static void Reset() => Set(null, MaxTier);

        public static bool InRange(int tier, int min, int max) => tier >= min && tier <= max;

        private static int Clamp(int tier) => tier < MinTier ? MinTier : tier > MaxTier ? MaxTier : tier;
    }
}
