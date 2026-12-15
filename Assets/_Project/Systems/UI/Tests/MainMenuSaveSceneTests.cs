using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrWashee.UI.Tests
{
    /// <summary>Ana menünün kayıt bağlantıları (#25): "Devam et" düğmesi, liste kalıbı ve kayıt ayarı.</summary>
    public sealed class MainMenuSaveSceneTests
    {
        private const string BootPath = "Assets/_Project/Scenes/Boot.unity";
        private const string MainMenuPath = "Assets/_Project/Scenes/MainMenu.unity";

        private static T Find<T>(Scene scene, string name = null) where T : Component =>
            scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<T>(true))
                .FirstOrDefault(c => name == null || c.name == name);

        private static void InScene(string path, System.Action<Scene> body)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                body(scene);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void BootLoader_HasSaveConfig()
        {
            InScene(BootPath, scene =>
            {
                var loader = Find<BootLoader>(scene);
                Assert.IsNotNull(new SerializedObject(loader).FindProperty("_saveConfig").objectReferenceValue);
            });
        }

        [TestCase("_flow")]
        [TestCase("_config")]
        [TestCase("_saveConfig")]
        [TestCase("_primaryLabel")]
        [TestCase("_continueButton")]
        [TestCase("_continuePanel")]
        [TestCase("_continueListRoot")]
        [TestCase("_continueEntryTemplate")]
        public void MainMenuController_FieldIsAssigned(string field)
        {
            InScene(MainMenuPath, scene =>
            {
                var controller = Find<MainMenuController>(scene);
                Assert.IsNotNull(new SerializedObject(controller).FindProperty(field).objectReferenceValue, field);
            });
        }

        [Test]
        public void ContinueButton_TogglesListAndUsesContinueText()
        {
            InScene(MainMenuPath, scene =>
            {
                var controller = Find<MainMenuController>(scene);
                var button = Find<Button>(scene, "Button_continue");
                Assert.IsNotNull(button);
                Assert.AreEqual(1, button.onClick.GetPersistentEventCount());
                Assert.AreSame(controller, button.onClick.GetPersistentTarget(0));
                Assert.AreEqual(nameof(MainMenuController.ToggleContinueList), button.onClick.GetPersistentMethodName(0));

                var label = button.GetComponentInChildren<LocalizeStringEvent>(true);
                Assert.AreEqual("menu.main.continue", label.StringReference.TableEntryReference.Key);
            });
        }

        [Test]
        public void PrimaryLabel_IsThePlayButtonText()
        {
            InScene(MainMenuPath, scene =>
            {
                var controller = Find<MainMenuController>(scene);
                var label = (LocalizeStringEvent)new SerializedObject(controller).FindProperty("_primaryLabel")
                    .objectReferenceValue;
                Assert.AreEqual("Button_play", label.transform.parent.name);
                Assert.AreEqual(MainMenuModel.PlayKey, label.StringReference.TableEntryReference.Key);
            });
        }

        [Test]
        public void EntryTemplate_IsInactiveAndTextComesFromCode()
        {
            InScene(MainMenuPath, scene =>
            {
                var template = Find<Button>(scene, "ContinueEntryTemplate");
                Assert.IsNotNull(template);
                Assert.IsFalse(template.gameObject.activeSelf);
                Assert.AreEqual(0, template.onClick.GetPersistentEventCount());
                Assert.IsNull(template.GetComponentInChildren<LocalizeStringEvent>(true),
                    "Satır metnini kod yazar (gün ve tarih); sabit anahtar olmamalı.");
                Assert.IsNotNull(template.GetComponentInChildren<TMPro.TMP_Text>(true));
            });
        }
    }
}
