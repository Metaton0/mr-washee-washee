using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace MrWashee.Player
{
    /// <summary>
    /// Yerel oyuncunun girdisini <c>MrWasheeControls</c>'tan okur (docs/21). Yalnızca sahibin (owner)
    /// örneğinde açılır. Tek seferlik zıplama basışı bir sonraki ağ tick'i alana kadar biriktirilir.
    /// Fare kilitli değilken (menü, alt-tab) bakış ve hareket sıfır döner.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionAsset _controls;

        private InputActionMap _map;
        private InputAction _move;
        private InputAction _look;
        private InputAction _run;
        private InputAction _jump;
        private InputAction _crouch;
        private InputAction _interact;
        private InputAction _punch;
        private InputAction _push;
        private InputAction _pause;
        private InputAction _notebook;
        private InputAction _scroll;
        private readonly InputAction[] _slots = new InputAction[3];

        private bool _jumpQueued;

        public bool IsReading { get; private set; }

        /// <summary>Geçici olarak tüm oyun girdisini yok sayar (ör. oyuncu yere düştü, #16/#17). Bakış da durur.</summary>
        public bool Blocked { get; set; }

        /// <summary>Elinde defter var (Tab, docs/21): yürür ama vuramaz, itemez.</summary>
        public bool HandsBusy { get; set; }

        private bool Active => IsReading && !Blocked;

        /// <summary>Girdi oyunda mı? Fare kilitliyse evet.</summary>
        public static bool HasFocus => Cursor.lockState == CursorLockMode.Locked;

        public Vector2 Move => Active && HasFocus ? _move.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 LookDelta => Active && HasFocus ? _look.ReadValue<Vector2>() : Vector2.zero;
        public bool RunHeld => Active && HasFocus && _run.IsPressed();
        public bool CrouchHeld => Active && HasFocus && _crouch.IsPressed();
        public bool InteractPressedThisFrame => Active && HasFocus && _interact.WasPressedThisFrame();
        /// <summary>E basılı mı (kısa / uzun basış ayrımı).</summary>
        public bool InteractHeld => Active && HasFocus && _interact.IsPressed();

        /// <summary>Seçenek listesinin sayı tuşu (0'dan); yalnızca liste açıkken okunur. Yoksa null.</summary>
        public InputAction SlotAction(int index) => index >= 0 && index < _slots.Length ? _slots[index] : null;

        /// <summary>1, 2, 3 tuşları seçenek listesi için açılır / kapanır.</summary>
        public void EnableSlots(bool enabled)
        {
            foreach (var slot in _slots)
            {
                if (enabled)
                {
                    slot?.Enable();
                }
                else
                {
                    slot?.Disable();
                }
            }
        }

        /// <summary>Bu karede basılan sayı tuşu (0'dan); yoksa -1.</summary>
        public int SlotPressedThisFrame
        {
            get
            {
                for (var i = 0; Active && HasFocus && i < _slots.Length; i++)
                {
                    if (_slots[i] != null && _slots[i].enabled && _slots[i].WasPressedThisFrame())
                    {
                        return i;
                    }
                }

                return -1;
            }
        }

        /// <summary>Fare tekerleği: +1 yukarı, -1 aşağı, 0 dönmedi.</summary>
        public int ScrollStep
        {
            get
            {
                var turn = Active && HasFocus && _scroll != null ? _scroll.ReadValue<float>() : 0f;
                return turn > 0.01f ? 1 : turn < -0.01f ? -1 : 0;
            }
        }

        public bool PunchPressedThisFrame => Active && !HandsBusy && HasFocus && _punch.WasPressedThisFrame();
        public bool PunchReleasedThisFrame => Active && _punch.WasReleasedThisFrame();
        /// <summary>İtme (sağ tık, docs/13).</summary>
        public bool PushPressedThisFrame => Active && !HandsBusy && HasFocus && _push != null && _push.WasPressedThisFrame();

        /// <summary>Defter (Tab, docs/21).</summary>
        public bool NotebookPressedThisFrame => Active && HasFocus && _notebook != null && _notebook.WasPressedThisFrame();

        /// <summary>E tuşunun (Interact) bağlı olduğu kontrol; HUD ipucu tuş adını buradan yazar (docs/21).</summary>
        public InputAction InteractAction => _interact;

        /// <summary>Sol tıkın (Punch: vur / fırlat) bağlı olduğu kontrol.</summary>
        public InputAction PunchAction => _punch;

        /// <summary>Okumayı başlatır. Yalnızca yerel oyuncunun örneği çağırır.</summary>
        public void Begin()
        {
            if (IsReading || _controls == null)
            {
                if (_controls == null)
                {
                    Debug.LogError("PlayerInputReader: MrWasheeControls atanmamış.", this);
                }

                return;
            }

            _map = _controls.FindActionMap(PlayerActions.PlayerMap, throwIfNotFound: true);
            _move = _map.FindAction(PlayerActions.Move, throwIfNotFound: true);
            _look = _map.FindAction(PlayerActions.Look, throwIfNotFound: true);
            _run = _map.FindAction(PlayerActions.Run, throwIfNotFound: true);
            _jump = _map.FindAction(PlayerActions.Jump, throwIfNotFound: true);
            _crouch = _map.FindAction(PlayerActions.Crouch, throwIfNotFound: true);
            _interact = _map.FindAction(PlayerActions.Interact, throwIfNotFound: true);
            _punch = _map.FindAction(PlayerActions.Punch, throwIfNotFound: true);
            _push = _map.FindAction(PlayerActions.Push, throwIfNotFound: false);
            _notebook = _map.FindAction(PlayerActions.Notebook, throwIfNotFound: false);
            _pause = _map.FindAction(PlayerActions.Pause, throwIfNotFound: true);
            _scroll = _map.FindAction(PlayerActions.Scroll, throwIfNotFound: false);
            var device = _controls.FindActionMap(PlayerActions.DeviceMap, throwIfNotFound: false);
            _slots[0] = device?.FindAction(PlayerActions.DeviceSlot1, throwIfNotFound: false);
            _slots[1] = device?.FindAction(PlayerActions.DeviceSlot2, throwIfNotFound: false);
            _slots[2] = device?.FindAction(PlayerActions.DeviceSlot3, throwIfNotFound: false);
            _map.Enable();
            IsReading = true;
            SetCursorLocked(true);
        }

        public void End()
        {
            if (!IsReading)
            {
                return;
            }

            _map.Disable();
            EnableSlots(false);
            IsReading = false;
            _jumpQueued = false;
            SetCursorLocked(false);
        }

        /// <summary>Son tick'ten beri zıplamaya basıldı mı? Okununca sıfırlanır.</summary>
        public bool ConsumeJump()
        {
            var value = _jumpQueued && !Blocked;
            _jumpQueued = false;
            return value;
        }

        private void Update()
        {
            if (!IsReading)
            {
                return;
            }

            // Esc fareyi bırakır, tık geri kilitler; arayüzün üstüne tıklamak fareyi kilitlemez.
            if (_pause.WasPressedThisFrame())
            {
                SetCursorLocked(false);
            }
            else if (!HasFocus && _punch.WasPressedThisFrame() && !IsPointerOverUi)
            {
                SetCursorLocked(true);
                return;
            }

            if (!HasFocus)
            {
                return;
            }

            _jumpQueued |= _jump.WasPressedThisFrame();
        }

        private void OnDisable() => End();

        private static bool IsPointerOverUi => EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        private static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
