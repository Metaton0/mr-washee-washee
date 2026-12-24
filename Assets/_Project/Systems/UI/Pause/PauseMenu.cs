using MrWashee.Networking;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MrWashee.UI
{
    /// <summary>
    /// Duraklat menüsü (docs/21): Esc açar, tekrar Esc kapatır. Oyun durmaz (co-op). Açık bir pencerenin (kamera,
    /// sipariş ekranı) Esc'i önce o pencereyi kapatır.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private SettingsView _settings;
        [SerializeField] private Button _resume;
        [SerializeField] private Button _openSettings;
        [SerializeField] private Button _leave;

        [Tooltip("Sahnede EventSystem yoksa (lobisiz açılış) açılır; yoksa düğmeler tıklanamaz.")]
        [SerializeField] private GameObject _eventSystem;

        private bool _cursorWasLocked;

        public bool IsOpen => _root.activeSelf;

        private void Awake()
        {
            _root.SetActive(false);
            _resume.onClick.AddListener(Close);
            _openSettings.onClick.AddListener(_settings.Open);
            _leave.onClick.AddListener(Leave);
        }

        private void Start()
        {
            if (EventSystem.current == null)
            {
                _eventSystem.SetActive(true);
            }
        }

        private void OnEnable() => GameMenu.Present = true;

        private void OnDisable()
        {
            GameMenu.Present = false;
            if (IsOpen)
            {
                Close();
            }
        }

        private void LateUpdate()
        {
            // Oyuncunun girdisi Esc'te fareyi aynı karede bırakır; menüye bir önceki karenin durumu gerekir.
            var wasLocked = _cursorWasLocked;
            _cursorWasLocked = Cursor.lockState == CursorLockMode.Locked;
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                OnEscape(wasLocked, Time.frameCount);
            }

            if (IsOpen)
            {
                CursorHold.Free();
            }
        }

        /// <summary>Esc'in anlamı: tuş atamadan vazgeç, ayarları kapat, menüyü kapat, aç. Sırayla.</summary>
        public void OnEscape(bool cursorWasLocked, int frame)
        {
            if (_settings.UsedEscape(frame))
            {
                return;
            }

            if (_settings.IsOpen)
            {
                _settings.Close();
            }
            else if (IsOpen)
            {
                Close();
            }
            else if (!GameStartRules.IsEscapeClaimed(frame))
            {
                Open(cursorWasLocked);
            }
        }

        public void Open(bool cursorWasLocked)
        {
            if (IsOpen)
            {
                return;
            }

            _root.SetActive(true);
            CursorHold.Acquire(cursorWasLocked);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            _settings.Close();
            _root.SetActive(false);
            CursorHold.Release();
        }

        private void Leave()
        {
            Close();
            CursorHold.Free();
            GameMenu.RequestLeave();
        }
    }
}
