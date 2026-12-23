using System;

namespace MrWashee.Upgrades
{
    /// <summary>Geliştirmenin oyuna etkisi. Yeni etki eklenince <see cref="UpgradesController"/> uygular.</summary>
    public enum UpgradeEffect
    {
        /// <summary>Yalnızca alınmış olarak kaydedilir.</summary>
        None = 0,

        /// <summary>Gazinoya bir masa açar (<c>ICasinoTables.TryAddTable</c>).</summary>
        CasinoTable = 1,

        /// <summary>CCTV monitörünü çalıştırır (<c>Cctv</c> sistemi <c>IUpgradeState</c>'ten sorar).</summary>
        Cctv = 2,

        /// <summary>Çamaşırhaneye bir makine ekler (<c>IExpandableMachines.TryAddMachine</c>, docs/10).</summary>
        LaundryMachine = 3,

        /// <summary>
        /// Dekor parçası (docs/10): alınınca gazinoda yerleştirilmeyi bekler; hile tespitçisi yerleştirince yeni
        /// müşterilerin baz mutluluğu artar (<c>DecorPlacement</c>).
        /// </summary>
        Decor = 4,
    }

    /// <summary>Satıştaki bir geliştirme (düz C#). <c>UpgradeDefinition</c>'dan üretilir.</summary>
    public sealed class UpgradeOffer
    {
        /// <param name="id">Sabit metin id (kayıtta durur).</param>
        /// <param name="nameKey">Adının metin anahtarı (<c>UI</c> tablosu).</param>
        /// <param name="price">Temiz para fiyatı.</param>
        /// <param name="unlockAfterDay">Hangi günün sonunda satışa çıkar (docs/10 "Açılış").</param>
        /// <param name="requiresRoom">Bu oda (build modu) açılmadan satın alınamaz; boş ya da <c>null</c>: şart yok (#155).</param>
        public UpgradeOffer(string id, string nameKey, int price, int unlockAfterDay, UpgradeEffect effect, string requiresRoom = null)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                throw new ArgumentException("Geliştirme id'si boş olamaz.", nameof(id));
            }

            if (price < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(price), price, "Fiyat negatif olamaz.");
            }

            if (unlockAfterDay < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(unlockAfterDay), unlockAfterDay, "Açılış günü en az 1.");
            }

            Id = id;
            NameKey = nameKey ?? string.Empty;
            Price = price;
            UnlockAfterDay = unlockAfterDay;
            Effect = effect;
            RequiresRoom = requiresRoom ?? string.Empty;
        }

        public string Id { get; }

        public string NameKey { get; }

        public int Price { get; }

        public int UnlockAfterDay { get; }

        public UpgradeEffect Effect { get; }

        /// <summary>Satın almadan önce açık olması gereken oda id'si; boşsa şart yok.</summary>
        public string RequiresRoom { get; }
    }
}
