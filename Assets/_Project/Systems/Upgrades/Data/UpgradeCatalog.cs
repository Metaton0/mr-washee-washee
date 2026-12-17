using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Upgrades
{
    /// <summary>Satıştaki geliştirmeler, ekranda gösterilme sırasıyla.</summary>
    [CreateAssetMenu(menuName = "MrWashee/Upgrades/Upgrade Catalog", fileName = "UpgradeCatalog")]
    public sealed class UpgradeCatalog : ScriptableObject
    {
        [SerializeField] private List<UpgradeDefinition> _upgrades = new List<UpgradeDefinition>();

        public IReadOnlyList<UpgradeDefinition> Upgrades => _upgrades;

        public List<UpgradeOffer> CreateOffers()
        {
            var result = new List<UpgradeOffer>();
            foreach (var definition in _upgrades)
            {
                if (definition != null)
                {
                    result.Add(definition.CreateOffer());
                }
            }

            return result;
        }
    }
}
