using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace MrWashee.UI.Tests
{
    /// <summary>Gün sonu gazetesinin (docs/27, #140) prefab'ı, metinleri ve ayar bağı.</summary>
    public sealed class DayAwardsPrefabTests
    {
        private const string PrefabPath = "Assets/_Project/Systems/UI/Prefabs/DayAwardsPaper.prefab";
        private const string SessionConfigPath = "Assets/_Project/Systems/Session/Data/SessionConfig.asset";

        private static GameObject Prefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath + " yok");
            return prefab;
        }

        [TestCase("_root")]
        [TestCase("_paper")]
        [TestCase("_title")]
        [TestCase("_headline")]
        [TestCase("_rows")]
        [TestCase("_rowTemplate")]
        [TestCase("_empty")]
        [TestCase("_skipButton")]
        [TestCase("_skipLabel")]
        [TestCase("_photoButton")]
        [TestCase("_photoLabel")]
        public void View_FieldIsAssigned(string field)
        {
            var view = Prefab().GetComponent<DayAwardsView>();
            Assert.IsNotNull(new SerializedObject(view).FindProperty(field).objectReferenceValue, field);
        }

        [TestCase("_config")]
        [TestCase("_view")]
        public void Controller_FieldIsAssigned(string field)
        {
            var controller = Prefab().GetComponent<DayAwardsController>();
            Assert.IsNotNull(new SerializedObject(controller).FindProperty(field).objectReferenceValue, field);
        }

        [Test]
        public void Prefab_TemplateAndRoot_StartInactive()
        {
            var so = new SerializedObject(Prefab().GetComponent<DayAwardsView>());

            Assert.IsFalse(((Component)so.FindProperty("_rowTemplate").objectReferenceValue).gameObject.activeSelf);
            Assert.IsFalse(((GameObject)so.FindProperty("_root").objectReferenceValue).activeSelf);
        }

        [Test]
        public void Prefab_Canvas_SortsAboveDayReport()
        {
            var canvas = Prefab().GetComponent<Canvas>();

            Assert.IsNotNull(canvas);
            Assert.Greater(canvas.sortingOrder, 10, "Defterin (10) üstünde olmalı.");
        }

        [Test]
        public void SessionConfig_AwardsConfig_IsAssigned()
        {
            var session = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SessionConfigPath);
            Assert.IsNotNull(session);

            Assert.IsNotNull(new SerializedObject(session).FindProperty("_awards").objectReferenceValue);
        }

        [TestCase("UI", "awards.screen.title")]
        [TestCase("UI", "awards.screen.skip")]
        [TestCase("UI", "awards.screen.photo")]
        [TestCase("UI", "awards.screen.player")]
        [TestCase("UI", "awards.screen.empty")]
        [TestCase("UI", "awards.screen.row")]
        [TestCase("Ledger", "ledger.headline.raided")]
        [TestCase("Ledger", "ledger.headline.gang_won")]
        [TestCase("Ledger", "ledger.headline.gang_lost")]
        [TestCase("Ledger", "ledger.headline.gang_paid")]
        [TestCase("Ledger", "ledger.headline.props_smashed")]
        [TestCase("Ledger", "ledger.headline.cheaters_caught")]
        [TestCase("Ledger", "ledger.headline.brawls")]
        [TestCase("Ledger", "ledger.headline.quiet")]
        [TestCase("Ledger", "award.mvp.name")]
        [TestCase("Ledger", "award.mvp.stamp")]
        [TestCase("Ledger", "award.breaker.name")]
        [TestCase("Ledger", "award.breaker.stamp")]
        [TestCase("Ledger", "award.brawler.name")]
        [TestCase("Ledger", "award.brawler.stamp")]
        [TestCase("Ledger", "award.cheat_hunter.name")]
        [TestCase("Ledger", "award.cheat_hunter.stamp")]
        [TestCase("Ledger", "award.bouncer.name")]
        [TestCase("Ledger", "award.bouncer.stamp")]
        [TestCase("Ledger", "award.big_loser.name")]
        [TestCase("Ledger", "award.big_loser.stamp")]
        [TestCase("Ledger", "award.fixer.name")]
        [TestCase("Ledger", "award.fixer.stamp")]
        [TestCase("Ledger", "award.zen.name")]
        [TestCase("Ledger", "award.zen.stamp")]
        public void Text_ExistsInBothLanguages(string tableName, string key)
        {
            Assert.IsTrue(TextKey.IsValid(key), key);
            var collection = LocalizationEditorSettings.GetStringTableCollection(tableName);
            Assert.IsNotNull(collection, tableName);

            foreach (var table in collection.StringTables)
            {
                var entry = table.GetEntry(key);
                Assert.IsNotNull(entry, table.LocaleIdentifier.Code + " " + key);
                Assert.IsFalse(string.IsNullOrEmpty(entry.Value), table.LocaleIdentifier.Code + " " + key);
            }
        }
    }
}
