using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>Oyuncunun ayarındaki görüş açısını kendi kamerasına uygular (docs/21).</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class OwnerFieldOfView : MonoBehaviour
    {
        private Camera _camera;
        private float _original;

        private void Awake()
        {
            _camera = GetComponent<Camera>();
            _original = _camera.fieldOfView;
        }

        private void OnEnable()
        {
            GameSettings.Changed += Apply;
            Apply();
        }

        private void OnDisable() => GameSettings.Changed -= Apply;

        private void Apply() => _camera.fieldOfView = GameSettings.Current.FieldOfView > 0f ? GameSettings.Current.FieldOfView : _original;
    }
}
