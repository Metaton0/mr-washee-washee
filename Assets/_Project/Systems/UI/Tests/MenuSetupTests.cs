using System.Linq;
using MrWashee.Networking;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MrWashee.UI.Tests
{
    /// <summary>Ayar, duraklat ve defter prefab'ları eksiksiz bağlı mı; tuş satırları gerçek action'ları gösteriyor mu?</summary>
    public sealed class MenuSetupTests
    {
        private const string Folder = "Assets/_Project/Systems/UI/Prefabs/";
        private const string Controls = "Assets/_Project/Systems/Player/Input/MrWasheeControls.inputactions";

        [TestCase("SettingsPanel", typeof(SettingsView))]
        [TestCase("SettingsPanel", typeof(SettingsApplier))]
        [TestCase("PauseMenu", typeof(PauseMenu))]
        [TestCase("Notebook", typeof(NotebookController))]
        public void Prefab_HasNoEmptyReference(string name, System.Type type)
        {
            var component = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + ".prefab").GetComponentInChildren(type, true);
            Assert.IsNotNull(component);
            var property = new SerializedObject(component).GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType == SerializedPropertyType.ObjectReference)
                {
                    Assert.IsNotNull(property.objectReferenceValue, name + "." + property.propertyPath);
                }
            }
        }

        [Test]
        public void EveryKeyRow_PointsToAnExistingBinding()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Controls);
            var rows = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "SettingsPanel.prefab").GetComponentsInChildren<KeyBindingRow>(true);
            Assert.AreEqual(10, rows.Length);
            foreach (var so in rows.Select(r => new SerializedObject(r)))
            {
                var name = so.FindProperty("_action").stringValue;
                var part = so.FindProperty("_part").stringValue;
                var action = asset.FindAction("Player/" + name);
                Assert.IsNotNull(action, name);
                Assert.IsTrue(part == string.Empty || action.bindings.Any(b => b.isPartOfComposite && b.name == part), name + "/" + part);
            }
        }

        [Test]
        public void HoverHints_AndMenuTexts_ExistInEveryLanguage()
        {
            var tables = LocalizationEditorSettings.GetStringTableCollection("UI").StringTables;
            var hints = new[] { "SettingsPanel", "PauseMenu" }
                .SelectMany(p => AssetDatabase.LoadAssetAtPath<GameObject>(Folder + p + ".prefab").GetComponentsInChildren<HoverHint>(true))
                .Select(h => new SerializedObject(h).FindProperty("_key").stringValue)
                .Concat(new[] { "notebook.title.today", "notebook.title.notes", "notebook.title.yesterday", "notebook.role.none" });
            foreach (var key in hints.Distinct())
            {
                foreach (var table in tables)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(table.GetEntry(key)?.Value), table.LocaleIdentifier.Code + ": " + key);
                }
            }
        }

        [TestCase("DayReportBook")]
        [TestCase("DayAwardsPaper")]
        public void DayEndScreens_FreeTheMouse(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + ".prefab");
            Assert.IsNotNull(prefab.GetComponentInChildren<FreeCursorWhileShown>(true), "Fare kilitliyken düğmelere basılamaz.");
        }

        [Test]
        public void EscapeUsedByAWindow_IsNotFree()
        {
            GameStartRules.ClaimEscape(41);
            Assert.IsTrue(GameStartRules.IsEscapeClaimed(41));
            Assert.IsFalse(GameStartRules.IsEscapeClaimed(42));
        }
    }
}
