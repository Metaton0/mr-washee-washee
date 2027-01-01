using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Combat
{
    /// <summary>
    /// Kavga sayıları (docs/13 "Başlangıç sayıları"). Hepsi öneri; son ayar oyun testinde. Kod sayı gömmez.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Combat/Combat Config", fileName = "CombatConfig")]
    public sealed class CombatConfig : ScriptableObject
    {
        [Header("Kavgacı (docs/13)")]
        [SerializeField, Min(1)] private int _brawlerPunchesToStun = 2;
        [SerializeField, Min(0.01f)] private float _brawlerChargeSeconds = 0.4f;
        [SerializeField, Min(0f)] private float _brawlerChargeLaunchMultiplier = 2f;
        [SerializeField, Min(0f)] private float _brawlerCooldownSeconds = 0.25f;

        [Header("Diğer roller")]
        [SerializeField, Min(1)] private int _otherPunchesToStun = 4;
        [SerializeField, Min(0.01f)] private float _otherChargeSeconds = 0.8f;
        [SerializeField, Min(0f)] private float _otherChargeLaunchMultiplier = 1f;
        [SerializeField, Min(0f)] private float _otherCooldownSeconds = 0.3f;

        [Header("Vuruş")]
        [Tooltip("Yumruk / itme menzili, gözden (m).")]
        [SerializeField, Min(0f)] private float _reach = 2f;
        [Tooltip("Yumruk ışınının kalınlığı (m): hafif ıska affedilir.")]
        [SerializeField, Min(0f)] private float _hitRadius = 0.25f;
        [Tooltip("Host'un menzil toleransı (m, gecikme için cömert).")]
        [SerializeField, Min(0f)] private float _hostReachTolerance = 0.8f;
        [Tooltip("Host'un bekleme süresi toleransı (oran).")]
        [SerializeField, Range(0f, 1f)] private float _hostCooldownTolerance = 0.12f;
        [SerializeField, Min(0f)] private float _punchShove = 0.6f;
        [SerializeField, Min(0.01f)] private float _staggerSeconds = 0.45f;
        [Tooltip("Yumruk sayısı dolunca savrulma hızı (m/sn).")]
        [SerializeField, Min(0f)] private float _knockdownLaunchSpeed = 4.5f;
        [Tooltip("Tam dolu güçlü yumrukla savrulma (m/sn, rol çarpanıyla). Video: tek yumrukta odanın öbür ucu.")]
        [SerializeField, Min(0f)] private float _chargedLaunchSpeed = 8f;
        [SerializeField, Min(0f)] private float _launchUpSpeed = 3.5f;
        [Tooltip("Yerde (sersem) kalma (sn). docs/13: 3.")]
        [SerializeField, Min(0f)] private float _downSeconds = 3f;
        [SerializeField, Min(0f)] private float _getUpSeconds = 0.8f;
        [SerializeField, Min(0.01f)] private float _stunResetSeconds = 4f;
        [Tooltip("İtmede NPC'nin savrulduğu mesafe (m).")]
        [SerializeField, Min(0f)] private float _pushShove = 1.2f;
        [Tooltip("İtmede / dost yumruğunda oyuncunun itilme hızı (m/sn). Dost teması yalnızca itme (karar).")]
        [SerializeField, Min(0f)] private float _pushPlayerSpeed = 7f;
        [SerializeField, Min(1f)] private float _itemStunMultiplier = 2f;
        [SerializeField, Min(1f)] private float _itemLaunchMultiplier = 1.5f;
        [Tooltip("Bu hızın altındaki savrulan gövde 'durdu' sayılır (m/sn).")]
        [SerializeField, Min(0f)] private float _restSpeed = 0.6f;
        [Tooltip("Kapı eşiğinden bu kadar dışarısı sokak sayılır (m).")]
        [SerializeField, Min(0f)] private float _thrownOutMargin = 0.4f;
        [Tooltip("Ödül ekranı (docs/27): NPC dışarı düştüğünde bu kadar saniye içinde onu vuran ya da tutan/fırlatan oyuncu 'attı' sayılır.")]
        [SerializeField, Min(0f)] private float _attributionWindowSeconds = 10f;

        [Header("Eşyaya vuruş")]
        [Tooltip("Yumruk eşyaya bu hızda (m/sn) çarpan bir cisim kadar sert vurur. Eşyanın kırılma eşiği Props tanımlarında.")]
        [SerializeField, Min(0f)] private float _propPunchSpeed = 4.5f;
        [Tooltip("Tam dolu güçlü yumruğun eşyaya vuruş hızı (m/sn).")]
        [SerializeField, Min(0f)] private float _propChargedSpeed = 8f;
        [Tooltip("Elde sopa / şişeyle eşyaya vuruş hızı (m/sn).")]
        [SerializeField, Min(0f)] private float _propItemSpeed = 6f;
        [Tooltip("Vurulan ve itilen serbest eşyanın savrulma hızı (m/sn); güçlü yumrukta ve sopada vuruş hızıyla orantılı artar.")]
        [SerializeField, Min(0f)] private float _propShoveSpeed = 2.5f;
        [Tooltip("Eşyanın bu kadar arkasındaki kişi (sandalyede oturan) eşyanın yerine vurulur (m).")]
        [SerializeField, Min(0f)] private float _personBehindProp = 0.6f;

        [Header("Dünyadan düşmeme (#177)")]
        [Tooltip("Ragdoll parçalarının en yüksek hızı (m/sn): savrulma ve fırlatma bunun altında kalır.")]
        [SerializeField, Min(1f)] private float _ragdollMaxSpeed = 18f;
        [Tooltip("İç içe geçen parçaların ayrılma hızı sınırı (m/sn).")]
        [SerializeField, Min(0.1f)] private float _ragdollMaxPushOut = 3f;
        [Tooltip("Gövde, düştüğü yerin bu kadar altına inerse dünyadan düşmüş sayılır ve geri getirilir (m).")]
        [SerializeField, Min(0.5f)] private float _lostDrop = 3f;

        [Header("Baş dönmesi (görsel)")]
        [Tooltip("Yere serilen NPC'nin başında dönen plastik ördekler ve silik sarı çizgi.")]
        [SerializeField] private DizzySettings _dizzy = new DizzySettings
        {
            Count = 3,
            DuckScale = 0.5f,
            Radius = 0.25f,
            Height = 0.3f,
            Speed = 200f,
            Bob = 0.02f,
            Tilt = 10f,
            LineArc = 95f,
            LineWidth = 0.02f,
            LineColor = new Color(1f, 0.82f, 0.2f, 0.45f),
            ShowSeconds = 0.25f,
            HideSeconds = 0.4f,
            CarriedScale = 0.6f
        };

        [Header("His (yalnızca yerel)")]
        [Tooltip("Vuruş anı donması (sn). docs/13: 50-70 ms.")]
        [SerializeField, Min(0f)] private float _hitStopSeconds = 0.06f;
        [Tooltip("Kamera sarsıntısı genliği (m). Küçük; tam ekran flaş yok.")]
        [SerializeField, Min(0f)] private float _shakeAmplitude = 0.04f;
        [SerializeField, Min(0f)] private float _shakeSeconds = 0.12f;
        [Tooltip("Güçlü yumrukta sarsıntı çarpanı.")]
        [SerializeField, Min(1f)] private float _chargedShakeMultiplier = 2f;
        [Tooltip("Yere serilince / kalkınca kameranın inme ve kalkma süresi (sn).")]
        [SerializeField, Min(0.01f)] private float _cameraFallSeconds = 0.25f;

        public float Reach => _reach;
        public float HitRadius => _hitRadius;
        public float HostReachTolerance => _hostReachTolerance;
        public float HostCooldownTolerance => _hostCooldownTolerance;
        public float PushPlayerSpeed => _pushPlayerSpeed;
        public float RestSpeed => _restSpeed;
        public float ThrownOutMargin => _thrownOutMargin;
        public float AttributionWindowSeconds => _attributionWindowSeconds;
        public float HitStopSeconds => _hitStopSeconds;
        public float ShakeAmplitude => _shakeAmplitude;
        public float ShakeSeconds => _shakeSeconds;
        public float ChargedShakeMultiplier => _chargedShakeMultiplier;
        public float CameraFallSeconds => _cameraFallSeconds;
        public float LaunchUpSpeed => _launchUpSpeed;
        public float RagdollMaxSpeed => _ragdollMaxSpeed;
        public float RagdollMaxPushOut => _ragdollMaxPushOut;
        public float LostDrop => _lostDrop;
        public DizzySettings Dizzy => _dizzy;
        public float PersonBehindProp => _personBehindProp;

        public PropHitSettings PropHits => new PropHitSettings(_propPunchSpeed, _propChargedSpeed, _propItemSpeed, _propShoveSpeed);

        public RoleCombatSettings For(RoleId role) => role == RoleId.Brawler
            ? new RoleCombatSettings(_brawlerPunchesToStun, _brawlerChargeSeconds, _brawlerChargeLaunchMultiplier, _brawlerCooldownSeconds)
            : new RoleCombatSettings(_otherPunchesToStun, _otherChargeSeconds, _otherChargeLaunchMultiplier, _otherCooldownSeconds);

        public CombatSettings Settings => new CombatSettings(
            _punchShove, _staggerSeconds, _knockdownLaunchSpeed, _chargedLaunchSpeed, _launchUpSpeed, _downSeconds,
            _getUpSeconds, _stunResetSeconds, _pushShove, _itemStunMultiplier, _itemLaunchMultiplier);
    }
}
