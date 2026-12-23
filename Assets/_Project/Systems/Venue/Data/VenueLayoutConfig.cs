using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>
    /// Mekan ölçüleri ve gizli dolap ayarları (docs/26 §1-2, Öneri; sayılar docs/10 "Faz 2 öneri sayıları").
    /// Kurulum scripti (<c>Editor/VenueLayoutSetup</c>) duvarları bu değerlerle kurar. Kodda sayı yok.
    /// </summary>
    [CreateAssetMenu(fileName = "VenueLayoutConfig", menuName = "MrWashee/Venue/Venue Layout Config")]
    public sealed class VenueLayoutConfig : ScriptableObject
    {
        [Header("Ölçüler (m)")]
        [Tooltip("Binanın yarım iç genişliği: 6 = 12 m.")]
        [Min(1f)][SerializeField] private float _halfWidth = 6f;
        [Min(1f)][SerializeField] private float _laundromatDepth = 10f;
        [Min(1f)][SerializeField] private float _depotDepth = 4f;
        [Min(1f)][SerializeField] private float _casinoDepth = 11f;
        [Min(2f)][SerializeField] private float _ceilingHeight = 3.2f;
        [Min(0.05f)][SerializeField] private float _wallThickness = 0.2f;

        [Tooltip("Depo kapısının ve dolabın x'i (eski perdeyle aynı).")]
        [SerializeField] private float _passageX = 3f;
        [Min(0.8f)][SerializeField] private float _depotDoorWidth = 1.4f;
        [Min(0.8f)][SerializeField] private float _cabinetWidth = 1.6f;
        [Min(1.8f)][SerializeField] private float _doorHeight = 2.3f;

        [Header("Gazino genişletme (duvar yıkma, docs/26 §3, #143)")]
        [Tooltip("Yıkınca açılan odanın genişliği (x): 6 m.")]
        [Min(1f)][SerializeField] private float _extensionWidth = 6f;
        [Tooltip("Gazinonun sağ duvarında yıkılabilir parçanın gazino başından uzaklığı (m); öncesi yazar kasaya yaslı kalır.")]
        [Min(0f)][SerializeField] private float _breakableStart = 2f;
        [Tooltip("Yıkılabilir parçanın boyu (m); sonrası CCTV masasına yaslı kalır.")]
        [Min(1f)][SerializeField] private float _breakableLength = 5.2f;

        [Header("Küçük başlangıç: gazinonun kapalı arka bölümü (docs/26 §1, #155)")]
        [Tooltip("Ara duvarın gazino başından uzaklığı (m). Önü (masa 1 ve 2, yazar kasa) baştan açık.")]
        [Min(1f)][SerializeField] private float _casinoBackStart = 5.4f;
        [Tooltip("Bara giden sol koridorun genişliği (m); bar hep açık kalır.")]
        [Min(1f)][SerializeField] private float _casinoBackCorridor = 3.6f;

        [Header("Küçük başlangıç: çamaşırhanenin kapalı sol bölümü (docs/26 §1, #155)")]
        [Tooltip("Ara duvarın ön duvardan uzaklığı (m). Önü (tezgahın arkası) baştan açık; tezgahın arka ucundan geçilecek kadar uzak olmalı.")]
        [Min(1f)][SerializeField] private float _laundromatLeftStart = 4.85f;
        [Tooltip("Kapalı bölümün sol duvardan genişliği (m).")]
        [Min(1f)][SerializeField] private float _laundromatLeftWidth = 3.4f;

        [Header("Dolap (gizli geçit)")]
        [Tooltip("Açıkken dolabın dönme açısı (derece).")]
        [Range(10f, 180f)][SerializeField] private float _cabinetOpenAngle = 90f;
        [Tooltip("Dönme hızı (derece/sn).")]
        [Min(1f)][SerializeField] private float _cabinetTurnSpeed = 240f;
        [Tooltip("Müşteri (NavMeshAgent) bu kadar yakına gelince dolap kendiliğinden açılır (m).")]
        [Min(0f)][SerializeField] private float _npcOpenRadius = 1.8f;
        [Tooltip("Kendiliğinden açılan dolap, yakında müşteri kalmayınca bu kadar sonra kapanır (sn).")]
        [Min(0f)][SerializeField] private float _npcCloseDelay = 2.5f;

        [Header("Eski (demo) düzen: bir kerelik taşıma")]
        [SerializeField] private float _legacyHalfWidth = 5f;
        [SerializeField] private float _legacyLaundromatDepth = 8f;
        [SerializeField] private float _legacyBackRoomEndZ = 17.2f;
        [SerializeField] private float _legacySideBand = 1.5f;
        [SerializeField] private float _legacyBarMaxX = -1.9f;
        [SerializeField] private float _legacyBarMinZ = 14.4f;

        [Tooltip("Kurulum eski düzendeki nesneleri taşıdı mı. İşaretliyse tekrar taşımaz (kurulum tekrar çalıştırılabilir).")]
        [SerializeField] private bool _legacyMigrated;

        public float CeilingHeight => _ceilingHeight;
        public float ExtensionWidth => _extensionWidth;
        public float BreakableStart => _breakableStart;
        public float BreakableLength => _breakableLength;
        public float WallThickness => _wallThickness;
        public float DepotDoorWidth => _depotDoorWidth;
        public float CabinetWidth => _cabinetWidth;
        public float DoorHeight => _doorHeight;
        public float CabinetOpenAngle => _cabinetOpenAngle;
        public float CabinetTurnSpeed => _cabinetTurnSpeed;
        public float NpcOpenRadius => _npcOpenRadius;
        public float NpcCloseDelay => _npcCloseDelay;

        public bool LegacyMigrated
        {
            get => _legacyMigrated;
            set => _legacyMigrated = value;
        }

        /// <summary>Gazino zemini (x, z) metre cinsinden; <c>Rect.y</c> = z.</summary>
        public Rect CasinoArea()
        {
            var l = CreateLayout();
            return Rect.MinMaxRect(-l.HalfWidth, l.CasinoStartZ, l.HalfWidth, l.CasinoEndZ);
        }

        /// <summary>Gazino genişletme odasının zemini (sağ duvarın arkası, duvar kalınlığı hariç); <c>Rect.y</c> = z.</summary>
        public Rect ExtensionArea()
        {
            var l = CreateLayout();
            var x0 = l.HalfWidth + _wallThickness;
            return Rect.MinMaxRect(x0, l.CasinoStartZ, x0 + _extensionWidth, l.CasinoEndZ);
        }

        /// <summary>Kapalı başlayan arka bölüm (L duvarın içi, duvar kalınlığı hariç); <c>Rect.y</c> = z.</summary>
        public Rect CasinoBackArea()
        {
            var l = CreateLayout();
            var z0 = CasinoBackWallZ() + _wallThickness / 2f;
            var x0 = CasinoBackWallX() + _wallThickness / 2f;
            return Rect.MinMaxRect(x0, z0, l.HalfWidth, l.CasinoEndZ);
        }

        /// <summary>Arka bölüm kapalıyken gazinonun açık kısmı: ön bölüm ve bara giden sol koridor (duvar payı hariç).</summary>
        public Rect[] CasinoOpenAreas()
        {
            var l = CreateLayout();
            var front = Rect.MinMaxRect(-l.HalfWidth, l.CasinoStartZ, l.HalfWidth, CasinoBackWallZ() - _wallThickness / 2f);
            var corridor = Rect.MinMaxRect(-l.HalfWidth, front.yMax, CasinoBackWallX() - _wallThickness / 2f, l.CasinoEndZ);
            return new[] { front, corridor };
        }

        /// <summary>Ara duvarın enine parçasının z'si (orta çizgi).</summary>
        public float CasinoBackWallZ()
        {
            var l = CreateLayout();
            return Mathf.Clamp(l.CasinoStartZ + _casinoBackStart, l.CasinoStartZ + 1f, l.CasinoEndZ - 1f);
        }

        /// <summary>Ara duvarın boyuna parçasının x'i (orta çizgi): sol duvardan koridor kadar içeride.</summary>
        public float CasinoBackWallX()
        {
            var l = CreateLayout();
            return Mathf.Clamp(-l.HalfWidth + _casinoBackCorridor, -l.HalfWidth + 1f, l.HalfWidth - 1f);
        }

        /// <summary>Çamaşırhanenin kapalı başlayan sol bölümü (L duvarın içi, duvar kalınlığı hariç); <c>Rect.y</c> = z.</summary>
        public Rect LaundromatLeftArea()
        {
            var l = CreateLayout();
            return Rect.MinMaxRect(-l.HalfWidth, LaundromatLeftWallZ() + _wallThickness / 2f,
                LaundromatLeftWallX() - _wallThickness / 2f, l.LaundromatDepth);
        }

        /// <summary>Çamaşırhanedeki ara duvarın enine parçasının z'si (orta çizgi).</summary>
        public float LaundromatLeftWallZ() => Mathf.Clamp(_laundromatLeftStart, 1f, CreateLayout().LaundromatDepth - 1f);

        /// <summary>Çamaşırhanedeki ara duvarın boyuna parçasının x'i (orta çizgi).</summary>
        public float LaundromatLeftWallX()
        {
            var l = CreateLayout();
            return Mathf.Clamp(-l.HalfWidth + _laundromatLeftWidth, -l.HalfWidth + 1f, l.HalfWidth - 1f);
        }

        /// <summary>Gazinonun sağ duvarındaki yıkılabilir parçanın z aralığı.</summary>
        public void BreakableRange(out float startZ, out float endZ)
        {
            var l = CreateLayout();
            startZ = Mathf.Clamp(l.CasinoStartZ + _breakableStart, l.CasinoStartZ, l.CasinoEndZ);
            endZ = Mathf.Clamp(startZ + _breakableLength, startZ, l.CasinoEndZ);
        }

        public VenueLayout CreateLayout() => new VenueLayout(_halfWidth, _laundromatDepth, _depotDepth, _casinoDepth, _passageX,
            new LegacyLayout(_legacyHalfWidth, _legacyLaundromatDepth, _legacyBackRoomEndZ, _legacySideBand, _legacyBarMaxX, _legacyBarMinZ));
    }
}
