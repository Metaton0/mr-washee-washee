using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Oyuncu kontrolünün ayarları: hareket, bakış, etkileşim, ekrandaki yumruklar.
    /// Değerler başlangıç önerisidir; son ayar oyun testinde yapılır. Yumruğun gücü, bekleme süresi ve
    /// role göre farkları burada değil, <c>CombatConfig</c>'te (#16, docs/13).
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Player/Player Config", fileName = "PlayerConfig")]
    public sealed class PlayerConfig : ScriptableObject
    {
        [Header("Hareket (m/sn)")]
        [SerializeField, Min(0f)] private float _walkSpeed = 3.5f;
        [SerializeField, Min(0f)] private float _runSpeed = 6f;
        [SerializeField, Min(0f)] private float _crouchSpeed = 1.8f;
        [Tooltip("Zıplamanın ilk dikey hızı. Fizik komedisi için var, abartılı değil (docs/21).")]
        [SerializeField, Min(0f)] private float _jumpSpeed = 4.5f;
        [SerializeField] private float _gravity = -20f;
        [SerializeField, Min(0f)] private float _maxFallSpeed = 40f;

        [Header("Boy (m)")]
        [SerializeField, Min(0.5f)] private float _standingHeight = 1.8f;
        [SerializeField, Min(0.5f)] private float _crouchHeight = 1.1f;
        [Tooltip("Ayaktayken göz yüksekliği (ayaktan).")]
        [SerializeField, Min(0.1f)] private float _standingEyeHeight = 1.65f;
        [SerializeField, Min(0.1f)] private float _crouchEyeHeight = 0.95f;

        [Header("Bakış")]
        [Tooltip("Fare hareketinin piksel başına derece karşılığı. Ayarlardan değişecek (docs/21).")]
        [SerializeField, Min(0f)] private float _lookSensitivity = 0.12f;
        [SerializeField, Range(10f, 89f)] private float _pitchLimit = 85f;

        [Header("Etkileşim")]
        [Tooltip("Bakılan nesneye uzanma mesafesi (m).")]
        [SerializeField, Min(0.1f)] private float _interactRange = 2.2f;
        [Tooltip("Host doğrularken istemciye tanınan ek mesafe (m). Gecikmeyi affeder (docs/13).")]
        [SerializeField, Min(0f)] private float _hostReachTolerance = 0.75f;
        [Tooltip("Bakış ışınının çarptığı katmanlar.")]
        [SerializeField] private LayerMask _interactLayers = ~0;

        [Header("Ekrandaki yumruklar (görsel)")]
        [SerializeField, Min(0f)] private float _fistLungeDistance = 0.35f;
        [SerializeField, Min(0.01f)] private float _fistLungeDuration = 0.18f;
        [Tooltip("Görsel dolum süresi. docs/13 önerisi: diğer roller 0,8 sn, kavgacı 0,4 sn (CombatConfig gelince oradan okunur).")]
        [SerializeField, Min(0f)] private float _fistChargeDuration = 0.8f;
        [SerializeField, Min(0f)] private float _fistChargePullback = 0.15f;
        [SerializeField, Min(1f)] private float _fistChargedLungeMultiplier = 1.8f;

        public float StandingHeight => _standingHeight;
        public float CrouchHeight => _crouchHeight;
        public float StandingEyeHeight => _standingEyeHeight;
        public float CrouchEyeHeight => _crouchEyeHeight;
        public float LookSensitivity => _lookSensitivity;
        public float PitchLimit => _pitchLimit;
        public float InteractRange => _interactRange;
        public float HostReachTolerance => _hostReachTolerance;
        public LayerMask InteractLayers => _interactLayers;

        public MotorSettings Motor => new MotorSettings(_walkSpeed, _runSpeed, _crouchSpeed, _jumpSpeed, _gravity, _maxFallSpeed);

        public FistSettings Fists => new FistSettings(
            _fistLungeDistance, _fistLungeDuration, _fistChargeDuration, _fistChargePullback, _fistChargedLungeMultiplier);
    }
}
