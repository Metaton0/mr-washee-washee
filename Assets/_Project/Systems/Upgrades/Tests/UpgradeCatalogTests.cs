using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace MrWashee.Upgrades.Tests
{
    /// <summary>Katalog asset'i docs/10 "Geliştirmeler" tablosuyla uyumlu mu.</summary>
    public class UpgradeCatalogTests
    {
        private const string CatalogPath = "Assets/_Project/Systems/Upgrades/Data/UpgradeCatalog.asset";

        [Test]
        public void Catalog_HasDemoUpgrades_WithDocPrices()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CatalogPath);
            Assert.IsNotNull(catalog, CatalogPath);
            var offers = catalog.CreateOffers().ToDictionary(o => o.Id);

            Assert.AreEqual(400, offers["table_3"].Price);
            Assert.AreEqual(1, offers["table_3"].UnlockAfterDay);
            Assert.AreEqual(UpgradeEffect.CasinoTable, offers["table_3"].Effect);

            Assert.AreEqual(350, offers["laundry_machine"].Price);
            Assert.AreEqual(2, offers["laundry_machine"].UnlockAfterDay);
            Assert.AreEqual(UpgradeEffect.LaundryMachine, offers["laundry_machine"].Effect);

            Assert.AreEqual(900, offers["cctv"].Price);
            Assert.AreEqual(4, offers["cctv"].UnlockAfterDay);
            Assert.AreEqual(UpgradeEffect.Cctv, offers["cctv"].Effect);

            // docs/10: dekor parçası 50-150 ₺, 1. gün sonu.
            foreach (var (id, price) in new[] { ("decor_lamp", 50), ("decor_rug", 100), ("decor_painting", 150) })
            {
                Assert.AreEqual(price, offers[id].Price, id);
                Assert.AreEqual(1, offers[id].UnlockAfterDay, id);
                Assert.AreEqual(UpgradeEffect.Decor, offers[id].Effect, id);
            }
        }

        [Test]
        public void Catalog_IdsAreUnique_AndHaveNameKeys()
        {
            var catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CatalogPath);
            var ids = new HashSet<string>();
            foreach (var definition in catalog.Upgrades)
            {
                Assert.IsNotNull(definition);
                Assert.IsTrue(ids.Add(definition.Id), definition.Id);
                Assert.IsNotEmpty(definition.NameKey, definition.Id);
            }
        }
    }
}
