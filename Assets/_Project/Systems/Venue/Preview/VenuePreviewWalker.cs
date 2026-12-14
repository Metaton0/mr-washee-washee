using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue
{
    /// <summary>
    /// GEÇİCİ: greybox mekanı tek kişilik gezmek için basit birinci şahıs yürüyücü (WASD, fare, Shift koş, ESC menü).
    /// Ağ yok, etkileşim yok. Gerçek oyuncu kontrolü Player sistemindedir (#6); o gelince bu prefab kalkar.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class VenuePreviewWalker : MonoBehaviour
    {
        [SerializeField] private VenueConfig _config;
        [SerializeField] private Transform _cameraPivot;

        private CharacterController _controller;
        private float _yaw;
        private float _pitch;
        private float _verticalSpeed;
        private bool _hasGround;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _yaw = transform.eulerAngles.y;
        }

        private void OnEnable() => LockCursor(true);

        private void OnDisable() => LockCursor(false);

        private void Update()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard == null || mouse == null)
            {
                return;
            }

            if (keyboard.escapeKey.wasPressedThisFrame)
            {
                SceneManager.LoadScene(_config.ExitScene);
                return;
            }

            if (mouse.leftButton.wasPressedThisFrame)
            {
                LockCursor(true);
            }

            Look(mouse.delta.ReadValue());

            // Alt sahneler yüklenip zemin gelene kadar düşme.
            if (!_hasGround)
            {
                _hasGround = Physics.Raycast(transform.position + Vector3.up, Vector3.down, 3f);
                if (!_hasGround)
                {
                    return;
                }
            }

            Move(keyboard);
        }

        private void Look(Vector2 delta)
        {
            if (Cursor.lockState != CursorLockMode.Locked)
            {
                return;
            }

            _yaw += delta.x * _config.LookSensitivity;
            _pitch = PreviewWalkerMath.ClampPitch(_pitch - delta.y * _config.LookSensitivity, _config.PitchLimit);
            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private void Move(Keyboard keyboard)
        {
            var input = new Vector2(
                (keyboard.dKey.isPressed ? 1f : 0f) - (keyboard.aKey.isPressed ? 1f : 0f),
                (keyboard.wKey.isPressed ? 1f : 0f) - (keyboard.sKey.isPressed ? 1f : 0f));
            var speed = keyboard.leftShiftKey.isPressed ? _config.RunSpeed : _config.WalkSpeed;
            var velocity = PreviewWalkerMath.HorizontalVelocity(input, _yaw, speed);

            _verticalSpeed = _controller.isGrounded ? -1f : _verticalSpeed + _config.Gravity * Time.deltaTime;
            velocity.y = _verticalSpeed;
            _controller.Move(velocity * Time.deltaTime);
        }

        private static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
