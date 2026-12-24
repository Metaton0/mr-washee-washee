using MrWashee.Player;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Combat
{
    /// <summary>
    /// Vuruş hissi, yalnızca yerel oyuncuda (docs/13 "His ayarları"): kısa vuruş donması (yumruklar 50-70 ms durur)
    /// ve küçük kamera sarsıntısı. Tam ekran flaş yok.
    /// </summary>
    public sealed class CombatFeel : MonoBehaviour
    {
        [SerializeField] private CombatConfig _config;
        [SerializeField] private FistsView _fists;
        [Tooltip("Sarsılacak kamera (oyuncunun kendi kamerası).")]
        [SerializeField] private Transform _camera;

        private Vector3 _cameraRest;
        private float _shakeLeft;
        private float _shakeDuration;
        private float _amplitude;

        private void Awake()
        {
            if (_camera != null)
            {
                _cameraRest = _camera.localPosition;
            }
        }

        /// <summary>Yerel oyuncunun vuruşu bir şeye değdi.</summary>
        public void Hit(bool strong)
        {
            if (_config == null)
            {
                return;
            }

            if (_fists != null)
            {
                _fists.Freeze(_config.HitStopSeconds);
            }

            _shakeDuration = _config.ShakeSeconds;
            _shakeLeft = _shakeDuration;
            _amplitude = _config.ShakeAmplitude * GameSettings.Current.ShakeScale * (strong ? _config.ChargedShakeMultiplier : 1f);
        }

        private bool _downed;
        private float _fall;

        /// <summary>Yerel oyuncu yere düştü / kalktı: kamera yere iner ve yana yatar.</summary>
        public void SetDowned(bool downed) => _downed = downed;

        private void LateUpdate()
        {
            if (_camera == null)
            {
                return;
            }

            var step = _config != null ? Time.deltaTime / _config.CameraFallSeconds : 1f;
            _fall = Mathf.MoveTowards(_fall, _downed ? 1f : 0f, step);
            var fall = Mathf.SmoothStep(0f, 1f, _fall);
            var rest = _cameraRest + Vector3.down * (1.3f * fall);
            _camera.localRotation = Quaternion.Euler(0f, 0f, 75f * fall);
            if (_shakeLeft <= 0f)
            {
                _camera.localPosition = rest;
                return;
            }

            _shakeLeft -= Time.deltaTime;
            var strength = _shakeDuration > 0f ? Mathf.Clamp01(_shakeLeft / _shakeDuration) : 0f;
            _camera.localPosition = rest + Random.insideUnitSphere * (_amplitude * strength);
        }
    }
}
