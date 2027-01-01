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
        [Tooltip("Nişangâh hedefi bu kadar (m) kaçırsa da tutar.")]
        [SerializeField, Range(0f, 0.3f)] private float _interactAimRadius = 0.12f;
        [Tooltip("Hedefe bakmadan hemen önce basılan E bu kadar süre (sn) hatırlanır.")]
        [SerializeField, Range(0f, 0.5f)] private float _interactBufferSeconds = 0.2f;
        [Tooltip("Hem kullanılan hem taşınan eşyada (paket) E bu kadar basılı tutulursa ele alınır (sn).")]
        [SerializeField, Range(0.1f, 1f)] private float _holdToCarrySeconds = 0.3f;
        [Tooltip("Seçenek listesi açıldıktan sonra ikinci E bu kadar süre seçim sayılmaz (sn).")]
        [SerializeField, Range(0f, 1f)] private float _choiceGuardSeconds = 0.25f;
        [Tooltip("Bakış kayınca seçenek listesi bu kadar bekler, sonra kapanır (sn).")]
        [SerializeField, Range(0f, 2f)] private float _choiceKeepSeconds = 0.6f;
        [Tooltip("Bakış ışınının çarptığı katmanlar.")]
        [SerializeField] private LayerMask _interactLayers = ~0;

        [Header("Ekrandaki yumruklar (görsel)")]
        [SerializeField, Min(0f)] private float _fistLungeDistance = 0.35f;
        [SerializeField, Min(0.01f)] private float _fistLungeDuration = 0.18f;
        [Tooltip("Görsel dolum süresi. docs/13 önerisi: diğer roller 0,8 sn, kavgacı 0,4 sn (CombatConfig gelince oradan okunur).")]
        [SerializeField, Min(0f)] private float _fistChargeDuration = 0.8f;
        [SerializeField, Min(0f)] private float _fistChargePullback = 0.15f;
        [SerializeField, Min(1f)] private float _fistChargedLungeMultiplier = 1.8f;
        [Tooltip("Yürürken ellerin sallanması (m) ve adım hızı (1/m).")]
        [SerializeField, Min(0f)] private float _handSway = 0.018f;
        [SerializeField, Min(0f)] private float _handSwayPerMeter = 3.2f;
        [Tooltip("Dururken nefesle kıpırdanma (m).")]
        [SerializeField, Min(0f)] private float _handBreath = 0.004f;
        [Tooltip("Vururken yumruğun içe dönmesi (derece).")]
        [SerializeField] private float _punchRoll = 35f;

        [Tooltip("Boşta ellerin garddan ekranın altına inmesi (m) ve öne düşmesi (derece). En geniş görüş açısında bile ekranın dışında kalmalı.")]
        [SerializeField] private Vector3 _handLowOffset = new Vector3(0.02f, -0.34f, -0.18f);
        [SerializeField] private float _handLowTilt = 35f;
        [Tooltip("Vurduktan sonra gardda kalma, garda çıkma ve inme süreleri (sn).")]
        [SerializeField, Min(0f)] private float _guardSeconds = 2.5f;
        [SerializeField, Min(0f)] private float _guardRaiseSeconds = 0.1f;
        [SerializeField, Min(0f)] private float _guardLowerSeconds = 0.45f;
        [Tooltip("Yumruğun ekranın ortasına kıvrılması (yana açıklığın oranı) ve yükselmesi (m).")]
        [SerializeField, Range(0f, 1f)] private float _punchInward = 0.65f;
        [SerializeField] private float _punchRise = 0.1f;
        [Tooltip("Vururken kolun uzaması (oran): kolun arkası ekranda görünmesin, vuruş çizgi film gibi esnesin.")]
        [SerializeField, Range(0f, 1.5f)] private float _punchStretch = 0.7f;
        [Tooltip("Güçlü yumruk dolarken elin titremesi (m).")]
        [SerializeField, Min(0f)] private float _chargeShake = 0.006f;
        [Tooltip("E'ye basınca önünde bir şey yoksa sağ elin uzanması (m) ve uzanma süresi (sn).")]
        [SerializeField] private Vector3 _reachOffset = new Vector3(-0.12f, 0.1f, 0.24f);
        [SerializeField, Min(0.05f)] private float _reachSeconds = 0.4f;

        [Header("Ellerin ölçüsü ve erişimi (görsel)")]
        [Tooltip("Sağ omzun göze göre yeri: kol oradan gelir (m).")]
        [SerializeField] private Vector3 _shoulder = new Vector3(0.35f, -0.42f, 0f);
        [Tooltip("Sağ elin bileğe göre avucu, parmak ucu ve yumruk ucu (m).")]
        [SerializeField] private Vector3 _palm = new Vector3(0f, -0.07f, 0.2f);
        [SerializeField] private Vector3 _fingertips = new Vector3(0f, -0.04f, 0.33f);
        [SerializeField] private Vector3 _knuckles = new Vector3(0f, 0f, 0.24f);
        [Tooltip("Kolun boyu (m): el omuzdan daha uzağa giderse kol esner.")]
        [SerializeField, Min(0.1f)] private float _armLength = 0.62f;
        [Tooltip("Elin gözden en çok ne kadar öteye uzanacağı (m): vuruşun (CombatConfig: 2 + 0,25) ve E'nin (2,2) tuttuğu her hedefe yeter.")]
        [SerializeField, Min(0.3f)] private float _handReach = 2.3f;
        [Tooltip("İtme (sağ tık): iki elin öne gitmesi (m), süresi (sn) ve ellerin arası (m).")]
        [SerializeField, Min(0f)] private float _shoveDistance = 0.3f;
        [SerializeField, Min(0.05f)] private float _shoveSeconds = 0.28f;
        [SerializeField, Min(0f)] private float _shoveSpread = 0.26f;

        [Header("Tutulan eşyanın elde duruşu (öneri, oyun testinde ayarlanır)")]
        [SerializeField] private HoldSettings _hold = new HoldSettings
        {
            Near = 0.38f,
            TopBelowEye = 0.2f,
            GripBelowTop = 0.09f,
            GripInset = 0.09f,
            OneHandSize = 0.2f,
            OneHandPoint = new Vector3(0.24f, -0.27f, 0.5f),
            OneHandTilt = new Vector3(28f, 0f, 12f),
            CollarPoint = new Vector3(0f, -0.42f, 0.62f),
            CollarSpread = 0.2f,
            PitchLimit = new Vector2(25f, 15f),
            OneHandPitchLimit = new Vector2(25f, 45f),
            PullSeconds = 0.18f
        };
        [Tooltip("Elde sopa / şişe sallama.")]
        [SerializeField] private SwingSettings _swing = new SwingSettings
        {
            WindupSeconds = 0.05f,
            StrikeSeconds = 0.09f,
            RecoverSeconds = 0.24f,
            WindupMove = new Vector3(0.05f, 0.08f, -0.08f),
            WindupTurn = new Vector3(-35f, 0f, -20f),
            StrikeMove = new Vector3(-0.2f, 0.02f, 0.22f),
            StrikeTurn = new Vector3(70f, 0f, 30f)
        };

        [Tooltip("Makine tamirinde eldeki İngiliz anahtarı (yalnızca görünüş).")]
        [SerializeField] private ToolSettings _tool = new ToolSettings
        {
            Grip = 0.23f,
            StrokeSeconds = 0.9f,
            PullShare = 0.62f,
            Angles = new Vector2(60f, 140f),
            Lift = 0.025f,
            ShowSeconds = 0.15f,
            MaxDistance = 2.2f,
            MaxTurn = 75f,
            OwnDistance = 0.6f,
            OwnAngle = 16f,
            OwnFacing = 0.55f,
            OwnScale = 1.25f,
            ArmDistance = 0.8f,
            Squat = 0.25f,
            Lean = 14f
        };

        [Header("Tut / fırlat (öneri, oyun testinde ayarlanır)")]
        [Tooltip("Eşyayı tutmak için gözden en fazla uzaklık (m).")]
        [SerializeField, Min(0.1f)] private float _grabRange = 2.2f;
        [Tooltip("Eşya elde duracağı yerden bu kadar uzaklaşırsa (takıldı) elden düşer (m).")]
        [SerializeField, Min(0.1f)] private float _holdBreakDistance = 1.5f;
        [Tooltip("Tutulabilecek en ağır eşya (kg).")]
        [SerializeField, Min(0.1f)] private float _maxGrabMass = 40f;
        [Tooltip("Hafif eşyanın fırlatma hızı (m/sn).")]
        [SerializeField, Min(0f)] private float _throwSpeed = 17f;
        [Tooltip("Bu kütleye kadar tam hız; daha ağırı orantılı yavaş (kg).")]
        [SerializeField, Min(0.1f)] private float _throwReferenceMass = 8f;
        [Tooltip("En ağır eşyanın bile alacağı en düşük hız oranı.")]
        [SerializeField, Range(0f, 1f)] private float _throwMinSpeedFraction = 0.55f;
        [Tooltip("Fırlatılan eşya elden çıkar ve bakılan çizgiyle bu uzaklıkta buluşur (m).")]
        [SerializeField, Min(1f)] private float _throwFocus = 6f;
        [Tooltip("Yere serilen oyuncunun elindekinin öne savrulma hızı (m/sn).")]
        [SerializeField, Min(0f)] private float _knockedDropSpeed = 2.5f;
        [Tooltip("Host'un affettiği fazla fırlatma hızı (oran).")]
        [SerializeField, Min(0f)] private float _hostThrowTolerance = 0.25f;
        [Tooltip("Bırakılan eşyanın sahipliği en erken bu süre sonra host'a döner (sn).")]
        [SerializeField, Min(0f)] private float _ownershipMinTime = 0.5f;
        [Tooltip("Eşya durmasa da sahiplik bu süre sonunda host'a döner (sn).")]
        [SerializeField, Min(0f)] private float _ownershipReturnTime = 4f;
        [Tooltip("Bu hızın altındaki eşya durmuş sayılır (m/sn).")]
        [SerializeField, Min(0f)] private float _restSpeed = 0.2f;
        [Tooltip("Bırakılan eşya tutan oyuncudan bu kadar açılınca aralarındaki çarpışma geri açılır (m).")]
        [SerializeField, Min(0f)] private float _holderCollisionClearance = 0.15f;
        [Tooltip("Açılmasa da çarpışma bu süre sonunda geri açılır (sn).")]
        [SerializeField, Min(0f)] private float _holderCollisionRestoreTime = 1.5f;

        public float StandingHeight => _standingHeight;
        public float CrouchHeight => _crouchHeight;
        public float StandingEyeHeight => _standingEyeHeight;
        public float CrouchEyeHeight => _crouchEyeHeight;
        public float LookSensitivity => _lookSensitivity;
        public float PitchLimit => _pitchLimit;
        public float InteractRange => _interactRange;
        public float HostReachTolerance => _hostReachTolerance;
        public float InteractAimRadius => _interactAimRadius;
        public float InteractBufferSeconds => _interactBufferSeconds;
        public float HoldToCarrySeconds => _holdToCarrySeconds;
        public float ChoiceGuardSeconds => _choiceGuardSeconds;
        public float ChoiceKeepSeconds => _choiceKeepSeconds;
        public LayerMask InteractLayers => _interactLayers;
        public float HolderCollisionClearance => _holderCollisionClearance;
        public float HolderCollisionRestoreTime => _holderCollisionRestoreTime;

        public MotorSettings Motor => new MotorSettings(_walkSpeed, _runSpeed, _crouchSpeed, _jumpSpeed, _gravity, _maxFallSpeed);

        public float HandSway => _handSway;

        public float HandSwayPerMeter => _handSwayPerMeter;

        public float HandBreath => _handBreath;

        public float PunchRoll => _punchRoll;

        public Vector3 HandLowOffset => _handLowOffset;

        public float HandLowTilt => _handLowTilt;

        public float GuardSeconds => _guardSeconds;

        public float GuardRaiseSeconds => _guardRaiseSeconds;

        public float GuardLowerSeconds => _guardLowerSeconds;

        public float PunchInward => _punchInward;

        public float PunchRise => _punchRise;

        public float PunchStretch => _punchStretch;

        public float ChargeShake => _chargeShake;

        public Vector3 ReachOffset => _reachOffset;

        public float ReachSeconds => _reachSeconds;

        public Vector3 Shoulder => _shoulder;

        public Vector3 Palm => _palm;

        public Vector3 Fingertips => _fingertips;

        public Vector3 Knuckles => _knuckles;

        public float ArmLength => _armLength;

        public float HandReach => _handReach;

        public float ShoveDistance => _shoveDistance;

        public float ShoveSpread => _shoveSpread;

        public float ThrowFocus => _throwFocus;

        public float KnockedDropSpeed => _knockedDropSpeed;

        /// <summary>Tutulan eşya elde nasıl durur.</summary>
        public HoldSettings Hold => _hold;

        /// <summary>Makine tamirinde eldeki alet.</summary>
        public ToolSettings Tool => _tool;

        /// <summary>Elde sopa / şişe nasıl sallanır.</summary>
        public SwingSettings Swing => _swing;

        public FistSettings Fists => new FistSettings(
            _fistLungeDistance, _fistLungeDuration, _fistChargeDuration, _fistChargePullback, _fistChargedLungeMultiplier, _shoveSeconds);

        public GrabSettings Grab => new GrabSettings(
            _grabRange, _holdBreakDistance, _maxGrabMass, _throwSpeed, _throwReferenceMass,
            _throwMinSpeedFraction, _hostThrowTolerance, _ownershipMinTime, _ownershipReturnTime, _restSpeed);
    }
}
