using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine.Localization.Tables;

namespace MrWashee.Roles.Tests
{
    /// <summary>Rol asset'leri ve metinleri: 5 rol tanımı var, her rol bir kez, metinleri UI tablosunda TR ve EN dolu.</summary>
    public sealed class RoleAssetsTests
    {
        private const string RolesFolder = "Assets/_Project/Systems/Roles/Data/Roles";
        private const string ScalingConfigPath = "Assets/_Project/Systems/Roles/Data/PlayerScalingConfig.asset";

        private static List<RoleDefinition> LoadDefinitions()
        {
            return AssetDatabase.FindAssets("t:" + nameof(RoleDefinition), new[] { RolesFolder })
                .Select(guid => AssetDatabase.LoadAssetAtPath<RoleDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(definition => definition != null)
                .ToList();
        }

        [Test]
        public void EveryRoleHasExactlyOneDefinition()
        {
            var definitions = LoadDefinitions();

            Assert.AreEqual(RoleIds.All.Length, definitions.Count);
            foreach (var role in RoleIds.All)
            {
                Assert.AreEqual(1, definitions.Count(d => d.Role == role), role.ToString());
            }
        }

        [Test]
        public void DefinitionsUseDefaultKeys()
        {
            foreach (var definition in LoadDefinitions())
            {
                Assert.AreEqual(RoleDefinition.DefaultNameKey(definition.Role), definition.NameKey, definition.name);
                Assert.AreEqual(RoleDefinition.DefaultDescriptionKey(definition.Role), definition.DescriptionKey, definition.name);
                Assert.IsTrue(TextKey.IsValid(definition.NameKey), definition.NameKey);
                Assert.IsTrue(TextKey.IsValid(definition.DescriptionKey), definition.DescriptionKey);
            }
        }

        [TestCase(LanguageCodes.Turkish)]
        [TestCase(LanguageCodes.English)]
        public void RoleTextsAreFilledInUiTable(string locale)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(LocTables.UI);
            Assert.IsNotNull(collection, "UI tablosu yok");
            var table = collection.GetTable(locale) as StringTable;
            Assert.IsNotNull(table, locale);

            foreach (var definition in LoadDefinitions())
            {
                foreach (var key in new[] { definition.NameKey, definition.DescriptionKey })
                {
                    var entry = table.GetEntry(key);
                    Assert.IsNotNull(entry, locale + ": " + key);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(entry.Value), locale + ": " + key);
                    Assert.IsFalse(entry.Value.StartsWith("[TODO]"), locale + ": " + key);
                }
            }
        }

        [Test]
        public void ScalingConfigAssetExists()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<PlayerScalingConfig>(ScalingConfigPath));
        }
    }
}
