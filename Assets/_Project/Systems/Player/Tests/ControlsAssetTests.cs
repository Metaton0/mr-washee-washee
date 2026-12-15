using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

namespace MrWashee.Player.Tests
{
    /// <summary>Koddaki action adları <c>MrWasheeControls.inputactions</c> ile uyuşuyor mu (docs/21).</summary>
    public sealed class ControlsAssetTests
    {
        private InputActionAsset _asset;

        [SetUp]
        public void SetUp() => _asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(PlayerActions.AssetPath);

        [Test]
        public void Asset_Exists()
        {
            Assert.IsNotNull(_asset, PlayerActions.AssetPath);
        }

        [TestCase(PlayerActions.PlayerMap)]
        [TestCase(PlayerActions.DeviceMap)]
        [TestCase(PlayerActions.MenuMap)]
        public void ActionMap_Exists(string map)
        {
            Assert.IsNotNull(_asset.FindActionMap(map), map);
        }

        [Test]
        public void PlayerMap_HasEveryActionWithABinding()
        {
            AssertMap(PlayerActions.PlayerMap, PlayerActions.PlayerMapActions);
        }

        [Test]
        public void DeviceMap_HasEveryActionWithABinding()
        {
            AssertMap(PlayerActions.DeviceMap, PlayerActions.DeviceMapActions);
        }

        [Test]
        public void MenuMap_HasEveryActionWithABinding()
        {
            AssertMap(PlayerActions.MenuMap, PlayerActions.MenuMapActions);
        }

        [TestCase(PlayerActions.Interact, "<Keyboard>/e")]
        [TestCase(PlayerActions.Punch, "<Mouse>/leftButton")]
        [TestCase(PlayerActions.Push, "<Mouse>/rightButton")]
        [TestCase(PlayerActions.Run, "<Keyboard>/leftShift")]
        [TestCase(PlayerActions.Crouch, "<Keyboard>/leftCtrl")]
        [TestCase(PlayerActions.Notebook, "<Keyboard>/tab")]
        public void PlayerMap_DefaultKeysMatchDocs21(string action, string path)
        {
            var found = false;
            foreach (var binding in _asset.FindActionMap(PlayerActions.PlayerMap).FindAction(action).bindings)
            {
                found |= binding.path == path;
            }

            Assert.IsTrue(found, $"{action} -> {path}");
        }

        private void AssertMap(string mapName, string[] actions)
        {
            var map = _asset.FindActionMap(mapName);
            foreach (var name in actions)
            {
                var action = map.FindAction(name);
                Assert.IsNotNull(action, $"{mapName}/{name}");
                Assert.Greater(action.bindings.Count, 0, $"{mapName}/{name} tuşsuz");
            }
        }
    }
}
