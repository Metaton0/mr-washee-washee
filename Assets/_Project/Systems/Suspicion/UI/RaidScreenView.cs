using System.Globalization;
using FishNet;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

namespace MrWashee.Suspicion
{
    /// <summary>
    /// Baskın ekranı (greybox, ekran üstü). Oturum kurulunca <see cref="Bind"/> ile olay yoluna bağlanır;
    /// <see cref="VenueRaided"/> gelince açılır, fareyi bırakır. "Ana menü" bağlantıyı kapatıp ana menüyü yükler.
    /// Metinler <c>UI</c> tablosundan: <c>raid.screen.title</c>, <c>raid.screen.body</c> ({0} gün, {1} rüşvet),
    /// <c>raid.screen.menu</c>.
    /// </summary>
    public sealed class RaidScreenView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private TMP_Text _menuLabel;
        [SerializeField] private Button _menuButton;

        [Tooltip("Ana menü sahnesinin adı (build'de olmalı).")]
        [SerializeField] private string _mainMenuScene = "MainMenu";

        private RaidScreenFlow _flow;

        public RaidScreenFlow Flow => _flow;

        public string MainMenuScene => _mainMenuScene;

        private void Awake()
        {
            _root.SetActive(false);
            _menuButton.onClick.AddListener(BackToMainMenu);
        }

        private void OnEnable() => UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

        private void OnDisable() => UnityEngine.Localization.Settings.LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        private void OnDestroy()
        {
            Unbind();
            _menuButton.onClick.RemoveListener(BackToMainMenu);
        }

        /// <summary>Olay yoluna bağlar. Host'ta ve istemcide aynı (istemciye olay ağ katmanıyla gelir).</summary>
        public void Bind(EventBus bus)
        {
            Unbind();
            _flow = new RaidScreenFlow(bus);
            _flow.Shown += Show;
        }

        private void Unbind()
        {
            if (_flow == null)
            {
                return;
            }

            _flow.Shown -= Show;
            _flow.Dispose();
            _flow = null;
        }

        private void Show()
        {
            _root.SetActive(true);
            EnsureEventSystem();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Render();
        }

        private void LateUpdate()
        {
            // Oyuncunun girdisi tıklamada fareyi yeniden kilitler; baskın ekranı açıkken serbest kalsın.
            if (_flow != null && _flow.IsShown && Cursor.lockState != CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void OnLocaleChanged(UnityEngine.Localization.Locale _)
        {
            if (_flow != null && _flow.IsShown)
            {
                Render();
            }
        }

        private void Render()
        {
            _title.text = Loc.Get(LocTables.UI, "raid.screen.title");
            _body.text = string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, "raid.screen.body"),
                _flow.DayNumber, _flow.Bribe);
            _menuLabel.text = Loc.Get(LocTables.UI, "raid.screen.menu");
        }

        // Venue tek başına açılınca (editörde Play, "Mekanı gez") sahnede EventSystem olmayabilir; düğme için kurar.
        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            var go = new GameObject("EventSystem (Raid)");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        private void BackToMainMenu()
        {
            var manager = InstanceFinder.NetworkManager;
            if (manager != null)
            {
                if (manager.IsClientStarted)
                {
                    manager.ClientManager.StopConnection();
                }

                if (manager.IsServerStarted)
                {
                    manager.ServerManager.StopConnection(true);
                }
            }

            UnitySceneManager.LoadScene(_mainMenuScene);
        }
    }
}
