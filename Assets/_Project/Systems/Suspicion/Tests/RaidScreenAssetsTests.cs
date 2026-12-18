using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace MrWashee.Suspicion.Tests
{
    public class RaidScreenAssetsTests
    {
        private const string PrefabPath = "Assets/_Project/Systems/Suspicion/Prefabs/RaidScreen.prefab";
        private const string ConfigPath = "Assets/_Project/Systems/Suspicion/Data/SuspicionConfig.asset";

        [Test]
        public void Prefab_IsWired_AndHiddenAtStart()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath);
            var view = prefab.GetComponent<RaidScreenView>();
            Assert.IsNotNull(view);

            var so = new SerializedObject(view);
            foreach (var field in new[] { "_root", "_title", "_body", "_menuLabel", "_menuButton" })
            {
                Assert.IsNotNull(so.FindProperty(field).objectReferenceValue, field);
            }

            Assert.IsFalse(((GameObject)so.FindProperty("_root").objectReferenceValue).activeSelf, "Baskın olmadan görünmez.");
            Assert.IsNotNull(prefab.GetComponent<Canvas>());
        }

        [Test]
        public void MainMenuScene_IsInBuild()
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<RaidScreenView>();
            var found = false;
            foreach (var scene in EditorBuildSettings.scenes)
            {
                found |= scene.enabled && System.IO.Path.GetFileNameWithoutExtension(scene.path) == view.MainMenuScene;
            }

            Assert.IsTrue(found, view.MainMenuScene + " build'de olmalı.");
        }

        [Test]
        public void Texts_ExistInBothLanguages()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(LocTables.UI);
            Assert.IsNotNull(collection);
            foreach (var key in new[] { "raid.screen.title", "raid.screen.body", "raid.screen.menu" })
            {
                foreach (var table in collection.StringTables)
                {
                    var entry = table.GetEntry(key);
                    Assert.IsNotNull(entry, table.LocaleIdentifier.Code + " " + key);
                    Assert.IsFalse(string.IsNullOrEmpty(entry.Value), table.LocaleIdentifier.Code + " " + key);
                }
            }
        }

        [Test]
        public void ConfigAsset_BribeMatchesDocs()
        {
            var config = AssetDatabase.LoadAssetAtPath<SuspicionConfig>(ConfigPath);
            Assert.IsNotNull(config);
            Assert.AreEqual(250, config.BribeBase);
            Assert.AreEqual(5, config.BribePerExcess);
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 3 }, config.CreateCopRules().CopsPerLevel);
        }
    }
}
