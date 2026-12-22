using System;
using System.Collections.Generic;
using MrWashee.Economy;

namespace MrWashee.Upgrades
{
    /// <summary>Yenilenebilir bir eşya ya da oda (docs/26 §6, #156): id, ad anahtarı ve seviye fiyatları.</summary>
    public sealed class TierSpec
    {
        public string Id { get; }

        /// <summary>Adının metin anahtarı (UI tablosu).</summary>
        public string NameKey { get; }

        /// <summary>1 → 2 fiyatı (temiz para).</summary>
        public int PriceTo2 { get; }

        /// <summary>2 → 3 fiyatı (temiz para).</summary>
        public int PriceTo3 { get; }

        /// <summary>Bu günün sonundan itibaren yenilenebilir.</summary>
        public int UnlockDay { get; }

        /// <summary>Önce alınmış olması gereken geliştirme (ör. üçüncü masa); boşsa koşul yok.</summary>
        public string RequiresUpgrade { get; }

        public TierSpec(string id, string nameKey, int priceTo2, int priceTo3, int unlockDay, string requiresUpgrade = null)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Seviye id'si boş olamaz.", nameof(id));
            }

            if (priceTo2 < 0 || priceTo3 < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(priceTo2), "Fiyat negatif olamaz.");
            }

            Id = id;
            NameKey = nameKey ?? string.Empty;
            PriceTo2 = priceTo2;
            PriceTo3 = priceTo3;
            UnlockDay = Math.Max(1, unlockDay);
            RequiresUpgrade = string.IsNullOrEmpty(requiresUpgrade) ? null : requiresUpgrade;
        }
    }

    public enum TierResult
    {
        Ok,
        Closed,
        Unknown,
        MaxTier,
        Locked,
        NotEnoughMoney,

        /// <summary>Eşya henüz alınmadı (ör. üçüncü masa).</summary>
        NotOwned
    }

    /// <summary>
    /// Eşya ve oda seviyeleri (docs/26 §6, #156): mekan köhne (1) başlar, gün sonu build modunda temiz parayla 2'ye ve 3'e
    /// (Cozy) yenilenir; seviye atlanmaz. Düz C#, yalnızca host. Kayıtta <c>state.venue.tiers</c> ve <c>tierDefault</c> durur;
    /// listede olmayan id <see cref="DefaultTier"/> sayılır (eski kayıt: 3, yeni oyun: 1).
    /// </summary>
    public sealed class VenueTiers
    {
        public const int MinTier = 1;
        public const int MaxTier = 3;

        private readonly List<TierSpec> _specs;
        private readonly Dictionary<string, int> _tiers = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly Func<int> _openDay;
        private readonly Treasury _treasury;
        private readonly Func<string, bool> _ownsUpgrade;

        /// <param name="openDay">Build modunun açık olduğu gün (kapalıyken 0).</param>
        /// <param name="ownsUpgrade">Geliştirme alındı mı? Verilmezse koşul aranmaz.</param>
        public VenueTiers(IEnumerable<TierSpec> specs, Func<int> openDay, Treasury treasury, int startTier = MinTier,
            Func<string, bool> ownsUpgrade = null)
        {
            _ownsUpgrade = ownsUpgrade;
            _specs = specs != null ? new List<TierSpec>(specs) : new List<TierSpec>();
            _openDay = openDay ?? throw new ArgumentNullException(nameof(openDay));
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            DefaultTier = Clamp(startTier);
        }

        /// <summary>Kayıtta seviyesi yazılmamış id'lerin seviyesi.</summary>
        public int DefaultTier { get; private set; }

        public IReadOnlyList<TierSpec> Specs => _specs;

        /// <summary>Kayıtta yazılı seviyeler (varsayılandan farklı olabilir ya da olmayabilir).</summary>
        public IReadOnlyDictionary<string, int> Tiers => _tiers;

        public event Action Changed;

        public int Get(string id) => id != null && _tiers.TryGetValue(id, out var tier) ? tier : DefaultTier;

        public bool TryGetSpec(string id, out TierSpec spec)
        {
            spec = _specs.Find(s => s.Id == id);
            return spec != null;
        }

        /// <summary>Bir sonraki seviyenin fiyatı; en üst seviyedeyse 0.</summary>
        public int NextPrice(string id)
        {
            if (!TryGetSpec(id, out var spec))
            {
                return 0;
            }

            var tier = Get(id);
            return tier == 1 ? spec.PriceTo2 : tier == 2 ? spec.PriceTo3 : 0;
        }

        public TierResult CanUpgrade(string id)
        {
            if (_openDay() <= 0)
            {
                return TierResult.Closed;
            }

            if (!TryGetSpec(id, out var spec))
            {
                return TierResult.Unknown;
            }

            if (Get(id) >= MaxTier)
            {
                return TierResult.MaxTier;
            }

            if (spec.RequiresUpgrade != null && _ownsUpgrade != null && !_ownsUpgrade(spec.RequiresUpgrade))
            {
                return TierResult.NotOwned;
            }

            if (_openDay() < spec.UnlockDay)
            {
                return TierResult.Locked;
            }

            return _treasury.CleanBalance >= NextPrice(id) ? TierResult.Ok : TierResult.NotEnoughMoney;
        }

        /// <summary>Bir seviye yükseltir: temiz para düşer (<see cref="VenueBuild.RenovationCategory"/>).</summary>
        public TierResult TryUpgrade(string id)
        {
            var result = CanUpgrade(id);
            if (result != TierResult.Ok)
            {
                return result;
            }

            var price = NextPrice(id);
            if (price > 0 && !_treasury.TrySpendClean(price, VenueBuild.RenovationCategory))
            {
                return TierResult.NotEnoughMoney;
            }

            _tiers[id] = Get(id) + 1;
            Changed?.Invoke();
            return TierResult.Ok;
        }

        /// <summary>Kayıttan geri yükler. Tanınmayan id'ler korunur (sonraki sürüm tanıyabilir).</summary>
        public void Restore(IEnumerable<KeyValuePair<string, int>> tiers, int defaultTier)
        {
            _tiers.Clear();
            DefaultTier = Clamp(defaultTier);
            if (tiers != null)
            {
                foreach (var pair in tiers)
                {
                    if (!string.IsNullOrEmpty(pair.Key))
                    {
                        _tiers[pair.Key] = Clamp(pair.Value);
                    }
                }
            }

            Changed?.Invoke();
        }

        private static int Clamp(int tier) => tier < MinTier ? MinTier : tier > MaxTier ? MaxTier : tier;
    }
}
