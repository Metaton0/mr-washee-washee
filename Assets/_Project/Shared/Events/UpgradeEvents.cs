namespace MrWashee.Shared
{
    /// <summary>
    /// Geliştirme ekranı açıldı (host gün sonu hesabını onayladıktan sonra, docs/21) ya da kapandı (yeni gün).
    /// Yayıncı: <c>Upgrades</c>.
    /// </summary>
    public readonly struct UpgradeShopChanged : IGameEvent
    {
        /// <summary>Ekranın açıldığı (biten) gün; kapandıysa 0.</summary>
        public int DayNumber { get; }

        public bool IsOpen => DayNumber > 0;

        public UpgradeShopChanged(int dayNumber)
        {
            DayNumber = dayNumber < 0 ? 0 : dayNumber;
        }
    }

    /// <summary>
    /// Geliştirme alındı (temiz parayla, docs/10). Yayıncı: <c>Upgrades</c> (host). Etkisi (ör. masa açılması)
    /// <c>Upgrades</c> tarafından uygulanır; bu olay bilgi içindir.
    /// </summary>
    public readonly struct UpgradePurchased : IGameEvent
    {
        /// <summary>Sabit metin id (<see cref="UpgradeIds"/>).</summary>
        public string UpgradeId { get; }

        public int Price { get; }

        public UpgradePurchased(string upgradeId, int price)
        {
            UpgradeId = upgradeId ?? string.Empty;
            Price = price < 0 ? 0 : price;
        }
    }
}
