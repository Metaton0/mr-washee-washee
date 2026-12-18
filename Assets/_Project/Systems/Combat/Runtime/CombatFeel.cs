using MrWashee.Player;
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
            _amplitude = _config.ShakeAmplitude * (strong ? _config.ChargedShakeMultiplier : 1f);
        }

        private bool _downed;

        /// <summary>Yerel oyuncu yere düştü / kalktı: kamera yere iner ve yana yatar.</summary>
        public void SetDowned(bool downed)
        {
            _downed = downed;
            if (!downed && _camera != null)
            {
                _camera.localRotation = Quaternion.identity;
            }
        }

        private void LateUpdate()
        {
            if (_camera == null)
            {
                return;
            }

            if (_downed)
            {
                _camera.localPosition = _cameraRest + Vector3.down * 1.3f;
                _camera.localRotation = Quaternion.Euler(0f, 0f, 75f);
                return;
            }

            if (_shakeLeft <= 0f)
            {
                _camera.localPosition = _cameraRest;
                return;
            }

            _shakeLeft -= Time.deltaTime;
            var strength = _shakeDuration > 0f ? Mathf.Clamp01(_shakeLeft / _shakeDuration) : 0f;
            _camera.localPosition = _cameraRest + Random.insideUnitSphere * (_amplitude * strength);
        }
    }
}
