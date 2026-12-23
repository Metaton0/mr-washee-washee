using System.Collections.Generic;
using System.Globalization;
using FishNet;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

namespace MrWashee.Economy
{
    /// <summary>
    /// Mafya bildirimi (greybox, #144): haber (demo 5. gün sonu), ödeme, eksik ödeme, yaptırım ve oyun sonu. Bildirimler sırayla
    /// gösterilir; "Tamam" sıradakini açar. Oyun sonu kapanmaz, "Ana menü" bağlantıyı kesip menüye döner (baskın ekranı gibi).
    /// </summary>
    public sealed class MafiaNoticeView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _body;
        [SerializeField] private Button _button;
        [SerializeField] private TextMeshProUGUI _buttonLabel;
        [SerializeField] private string _mainMenuScene = "MainMenu";

        private readonly Queue<(MafiaNotice kind, int a, int b, int c)> _queue = new Queue<(MafiaNotice, int, int, int)>();
        private bool _gameOver;

        public bool IsShown => _root != null && _root.activeSelf;

        public string MainMenuScene => _mainMenuScene;

        public void Bind(DebtController controller)
        {
            _queue.Clear();
            _gameOver = false;
            if (_button != null)
            {
                _button.onClick.RemoveAllListeners();
                _button.onClick.AddListener(OnButton);
            }

            if (_root != null)
            {
                _root.SetActive(false);
            }
        }

        public void Show(MafiaNotice kind, int a, int b, int c)
        {
            if (_gameOver)
            {
                return;
            }

            if (kind == MafiaNotice.TookOver)
            {
                // Oyun sonu bekleyen her şeyin önüne geçer.
                _queue.Clear();
                _gameOver = true;
                Render(kind, a, b, c);
                return;
            }

            _queue.Enqueue((kind, a, b, c));
            if (!IsShown)
            {
                Next();
            }
        }

        private void LateUpdate()
        {
            // Oyuncunun girdisi tıklamada fareyi yeniden kilitler; bildirim açıkken serbest kalsın.
            if (IsShown && Cursor.lockState != CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void OnButton()
        {
            if (_gameOver)
            {
                BackToMainMenu();
                return;
            }

            Next();
        }

        private void Next()
        {
            if (_queue.Count == 0)
            {
                if (_root != null)
                {
                    _root.SetActive(false);
                }

                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                return;
            }

            var (kind, a, b, c) = _queue.Dequeue();
            Render(kind, a, b, c);
        }

        private void Render(MafiaNotice kind, int a, int b, int c)
        {
            if (_root == null)
            {
                return;
            }

            EnsureEventSystem();
            _root.SetActive(true);
            switch (kind)
            {
                case MafiaNotice.Announced:
                    Set("mafia.notice.title.announced", Format("mafia.notice.announced", a, b));
                    break;
                case MafiaNotice.Paid:
                    Set("mafia.notice.title.paid", Format("mafia.notice.paid", a, b, c));
                    break;
                case MafiaNotice.Partial:
                    Set("mafia.notice.title.partial", Format("mafia.notice.partial", a, b, c));
                    break;
                case MafiaNotice.RoomLocked:
                    Set("mafia.notice.title.penalty", Format("mafia.notice.room_locked", a));
                    break;
                case MafiaNotice.MachineSeized:
                    Set("mafia.notice.title.penalty", Format("mafia.notice.machine_seized", a));
                    break;
                case MafiaNotice.TookOver:
                    Set("mafia.notice.title.lost", Loc.Get(LocTables.UI, "mafia.notice.lost"));
                    break;
            }

            if (_buttonLabel != null)
            {
                _buttonLabel.text = Loc.Get(LocTables.UI, _gameOver ? "mafia.notice.menu" : "mafia.notice.ok");
            }
        }

        private void Set(string titleKey, string body)
        {
            if (_title != null)
            {
                _title.text = Loc.Get(LocTables.UI, titleKey);
            }

            if (_body != null)
            {
                _body.text = body;
            }
        }

        private static string Format(string key, params object[] args)
        {
            var pattern = Loc.Get(LocTables.UI, key);
            try
            {
                return string.Format(CultureInfo.InvariantCulture, pattern, args);
            }
            catch (System.FormatException)
            {
                return pattern;
            }
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            var go = new GameObject("EventSystem (Mafia)");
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
