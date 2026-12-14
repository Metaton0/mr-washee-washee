using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrWashee.UI.Tests
{
    public sealed class SceneFlowTests
    {
        private const string ConfigPath = "Assets/_Project/Systems/UI/Data/SceneFlowConfig.asset";
        private const string BootPath = "Assets/_Project/Scenes/Boot.unity";
        private const string MainMenuPath = "Assets/_Project/Scenes/MainMenu.unity";

        [Test]
        public void SceneFor_MapsEachAction()
        {
            Assert.AreEqual("M", SceneFlow.SceneFor(MenuAction.BackToMainMenu, "M", "L", "V"));
            Assert.AreEqual("L", SceneFlow.SceneFor(MenuAction.OpenLobby, "M", "L", "V"));
            Assert.AreEqual("V", SceneFlow.SceneFor(MenuAction.ExploreVenue, "M", "L", "V"));
            Assert.AreEqual(string.Empty, SceneFlow.SceneFor(MenuAction.Quit, "M", "L", "V"));
        }

        [Test]
        public void Boot_IsFirstSceneInBuild()
        {
            var first = EditorBuildSettings.scenes.First(s => s.enabled);
            Assert.AreEqual(BootPath, first.path);
        }

        [Test]
        public void Config_ScenesAreInBuild()
        {
            var config = AssetDatabase.LoadAssetAtPath<SceneFlowConfig>(ConfigPath);
            Assert.IsNotNull(config, "SceneFlowConfig.asset bulunamadı");

            var inBuild = EditorBuildSettings.scenes
                .Where(s => s.enabled)
                .Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path))
                .ToList();

            CollectionAssert.Contains(inBuild, config.MainMenuScene);
            CollectionAssert.Contains(inBuild, config.LobbyScene);
            CollectionAssert.Contains(inBuild, config.VenuePreviewScene);
        }

        [Test]
        public void BootScene_HasBootLoaderWithConfig()
        {
            var scene = EditorSceneManager.OpenScene(BootPath, OpenSceneMode.Additive);
            try
            {
                var loader = FindInScene<BootLoader>(scene);
                Assert.IsNotNull(loader, "Boot sahnesinde BootLoader yok");
                Assert.IsNotNull(new SerializedObject(loader).FindProperty("_flow").objectReferenceValue);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [TestCase("Button_play", "OpenLobby")]
        [TestCase("Button_explore", "ExploreVenue")]
        [TestCase("Button_quit", "Quit")]
        public void MainMenu_ButtonCallsController(string buttonName, string method)
        {
            var scene = EditorSceneManager.OpenScene(MainMenuPath, OpenSceneMode.Additive);
            try
            {
                var controller = FindInScene<MainMenuController>(scene);
                Assert.IsNotNull(controller, "MainMenu sahnesinde MainMenuController yok");
                Assert.IsNotNull(new SerializedObject(controller).FindProperty("_flow").objectReferenceValue);

                var button = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<Button>(true))
                    .FirstOrDefault(b => b.name == buttonName);
                Assert.IsNotNull(button, buttonName + " yok");
                Assert.AreEqual(1, button.onClick.GetPersistentEventCount());
                Assert.AreSame(controller, button.onClick.GetPersistentTarget(0));
                Assert.AreEqual(method, button.onClick.GetPersistentMethodName(0));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [TestCase(BootPath)]
        [TestCase(MainMenuPath)]
        public void Scene_HasNoMissingScripts(string path)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                var missing = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                Assert.AreEqual(0, missing);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static T FindInScene<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects()
                .Select(r => r.GetComponentInChildren<T>(true))
                .FirstOrDefault(c => c != null);
    }
}
