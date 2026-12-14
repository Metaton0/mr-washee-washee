using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.UI
{
    /// <summary>
    /// Ana menü düğmelerini sahnelere bağlar. Düğmelerin OnClick'i bu sınıfın public metotlarını çağırır.
    /// </summary>
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private SceneFlowConfig _flow;

        private void Start()
        {
            // Mekân önizlemesinden dönünce fare kilitli kalmasın.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void OpenLobby() => Run(MenuAction.OpenLobby);

        public void ExploreVenue() => Run(MenuAction.ExploreVenue);

        public void Quit() => Run(MenuAction.Quit);

        private void Run(MenuAction action)
        {
            if (action == MenuAction.Quit)
            {
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                return;
            }

            SceneManager.LoadScene(_flow.SceneFor(action));
        }
    }
}
