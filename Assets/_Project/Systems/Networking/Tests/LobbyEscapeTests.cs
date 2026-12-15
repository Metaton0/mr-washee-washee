using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace MrWashee.Networking.Tests
{
    public sealed class LobbyEscapeTests
    {
        [Test]
        public void InLobby_LeavesLobby() =>
            Assert.AreEqual(LobbyEscapeAction.LeaveLobby, LobbyEscape.Resolve(true));

        [Test]
        public void OutsideLobby_GoesBackToMainMenu() =>
            Assert.AreEqual(LobbyEscapeAction.BackToMainMenu, LobbyEscape.Resolve(false));

        [Test]
        public void LobbyScene_MenuBackButtonIsWired()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Lobby.unity", OpenSceneMode.Additive);
            try
            {
                var view = scene.GetRootGameObjects()
                    .Select(r => r.GetComponentInChildren<LobbyView>(true))
                    .FirstOrDefault(v => v != null);
                Assert.IsNotNull(view, "Lobby sahnesinde LobbyView yok");
                Assert.IsNotNull(new SerializedObject(view).FindProperty("_menuBackButton").objectReferenceValue,
                    "Lobi menüsünde geri düğmesi bağlı değil");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
