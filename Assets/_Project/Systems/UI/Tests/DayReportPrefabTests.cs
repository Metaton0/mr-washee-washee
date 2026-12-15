using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace MrWashee.UI.Tests
{
    /// <summary>Gün sonu defteri prefab'ının bağlantıları (#10).</summary>
    public sealed class DayReportPrefabTests
    {
        private const string PrefabPath = "Assets/_Project/Systems/UI/Prefabs/DayReportBook.prefab";

        private static GameObject Prefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assert.IsNotNull(prefab, PrefabPath + " yok");
            return prefab;
        }

        [TestCase("_root")]
        [TestCase("_title")]
        [TestCase("_content")]
        [TestCase("_sectionTemplate")]
        [TestCase("_rowTemplate")]
        [TestCase("_cleanBalance")]
        [TestCase("_dirtyBalance")]
        [TestCase("_continueButton")]
        [TestCase("_waitingForHost")]
        public void View_FieldIsAssigned(string field)
        {
            var view = Prefab().GetComponent<DayReportView>();
            Assert.IsNotNull(new SerializedObject(view).FindProperty(field).objectReferenceValue, field);
        }

        [TestCase("_config")]
        [TestCase("_view")]
        public void Controller_FieldIsAssigned(string field)
        {
            var controller = Prefab().GetComponent<DayReportController>();
            Assert.IsNotNull(new SerializedObject(controller).FindProperty(field).objectReferenceValue, field);
        }

        [Test]
        public void Templates_AreInactive_AndBookStartsHidden()
        {
            var so = new SerializedObject(Prefab().GetComponent<DayReportView>());

            Assert.IsFalse(((Component)so.FindProperty("_sectionTemplate").objectReferenceValue).gameObject.activeSelf);
            Assert.IsFalse(((Component)so.FindProperty("_rowTemplate").objectReferenceValue).gameObject.activeSelf);
            Assert.IsFalse(((GameObject)so.FindProperty("_root").objectReferenceValue).activeSelf);
        }

        [Test]
        public void ContinueButton_HasNoPersistentCall_AndUsesContinueText()
        {
            // "Devam"ı denetleyici bağlar (yalnızca host'ta onay); prefab'ta sabit çağrı olmamalı.
            var so = new SerializedObject(Prefab().GetComponent<DayReportView>());
            var button = (Button)so.FindProperty("_continueButton").objectReferenceValue;

            Assert.AreEqual(0, button.onClick.GetPersistentEventCount());
            Assert.AreEqual("report.continue",
                button.GetComponentInChildren<LocalizeStringEvent>(true).StringReference.TableEntryReference.Key);
        }

        [Test]
        public void Prefab_HasNoMissingScripts()
        {
            var missing = 0;
            foreach (var t in Prefab().GetComponentsInChildren<Transform>(true))
            {
                missing += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject);
            }

            Assert.AreEqual(0, missing);
        }
    }
}
