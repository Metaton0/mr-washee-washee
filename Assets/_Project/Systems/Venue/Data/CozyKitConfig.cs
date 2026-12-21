using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>Cozy eşyalarının konacağı oda prefab'ı.</summary>
    public enum KitRoom
    {
        Laundromat,
        BackRoom,
        Bar
    }

    /// <summary>Kodla üretilen döşenebilir doku deseni (Editor/CozyTextures).</summary>
    public enum KitPattern
    {
        Flat,
        Checker,
        Plaster,
        Tiles,
        Wood,
        Fabric,
        Stripes,
        Noise,
        Carpet,
        Wallpaper
    }

    /// <summary>
    /// Cozy dekor (#145, öneri): onaylanan stil denemesindeki eşyaların gerçek mekandaki yerleri, gizlenen greybox parçalar,
    /// yüzey dokuları ve lambri. Modeller Blender'da üretilir (<c>Art/Kit/~Source/kit_build.py</c>), kurulum
    /// <c>Editor/CozyKitSetup</c>. Eşya konumları odasının başlangıcına göredir (<see cref="RoomAnchor"/>): oda taşınır ya da
    /// mekan büyürken yeni oda eklenirse (docs/26) dekor odayla gider; yeni oda için yalnızca çapa satırı eklenir.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Venue/Cozy Kit Config", fileName = "CozyKitConfig")]
    public sealed class CozyKitConfig : ScriptableObject
    {
        [Header("Odalar")]
        [Tooltip("Dekorun bağlandığı odalar: eşyalar <Parent>/CozyKit_<Id> altına, Origin'e göre konur.")]
        [SerializeField]
        private RoomAnchor[] _rooms =
        {
            new("laundromat", KitRoom.Laundromat, "Shell", Vector3.zero),
            new("depot", KitRoom.Laundromat, "Depot", new Vector3(0f, 0f, 10f)),
            new("casino", KitRoom.BackRoom, "Shell", new Vector3(0f, 0f, 14f))
        };

        [Header("Eşyalar")]
        [Tooltip("Konum odanın başlangıcına göre (x sağ-sol, z ön kapıdan içeri, y zemin).")]
        [SerializeField]
        private KitPlacement[] _placements =
        {
            // Makineler: alt çamaşır, üst kurutma; greybox makine küpünün yerinde (ön yüz odaya, -X).
            new("Washer_Mint", "laundromat", new Vector3(5.6f, 0f, 1.5f), -90f, false),
            new("Dryer_Butter", "laundromat", new Vector3(5.6f, 0.92f, 1.5f), -90f, false),
            new("Washer_Sky", "laundromat", new Vector3(5.6f, 0f, 2.5f), -90f, false),
            new("Dryer_Pink", "laundromat", new Vector3(5.6f, 0.92f, 2.5f), -90f, false),
            new("Washer_Butter", "laundromat", new Vector3(5.6f, 0f, 3.5f), -90f, false),
            new("Dryer_Mint", "laundromat", new Vector3(5.6f, 0.92f, 3.5f), -90f, false),
            new("Washer_Pink", "laundromat", new Vector3(5.6f, 0f, 4.5f), -90f, false),
            new("Dryer_Sky", "laundromat", new Vector3(5.6f, 0.92f, 4.5f), -90f, false),
            new("Washer_Mint", "laundromat", new Vector3(5.6f, 0f, 5.5f), -90f, false),
            new("Dryer_Butter", "laundromat", new Vector3(5.6f, 0.92f, 5.5f), -90f, false),
            new("Washer_Sky", "laundromat", new Vector3(5.6f, 0f, 6.5f), -90f, false),
            new("Dryer_Pink", "laundromat", new Vector3(5.6f, 0.92f, 6.5f), -90f, false),
            new("Counter", "laundromat", new Vector3(-2.5f, 0f, 2.5f), 90f, false),
            new("WaitingChairs", "laundromat", new Vector3(-5.6f, 0f, 6f), 90f, false),
            new("LaundrySacks", "depot", new Vector3(5.4f, 0f, 0.8f), 0f, false),

            // Çamaşırhane duvarları
            new("CurtainDoor", "laundromat", new Vector3(3f, 0f, 10f), 180f, false),
            new("ShelfBottles", "laundromat", new Vector3(-6f, 1.7f, 6f), 90f, false),
            new("WallClock", "laundromat", new Vector3(-6f, 2.3f, 4f), 90f, false),
            new("PosterSun", "laundromat", new Vector3(-6f, 1.7f, 8.8f), 90f, false),
            new("HookRail", "laundromat", new Vector3(-6f, 1.75f, 1f), 90f, false),
            new("Corkboard", "laundromat", new Vector3(-1.5f, 1.7f, 10f), 180f, false),
            new("PriceBoard", "laundromat", new Vector3(-3.5f, 1.9f, 10f), 180f, false),
            new("SoapDispenser", "laundromat", new Vector3(0.4f, 1.45f, 10f), 180f, false),
            new("Bunting", "laundromat", new Vector3(-2f, 2.85f, 9.95f), 180f, false),
            new("RetroTV", "laundromat", new Vector3(5f, 2.2f, 10f), 180f, false),
            new("Clothesline", "laundromat", new Vector3(5f, 2.6f, 4f), 90f, false),
            new("OpenSign", "laundromat", new Vector3(3.35f, 1.5f, 0.15f), 0f, false),

            // Çamaşırhane zemini (müşteri yolu kapıdan depo kapısına ve makinelere açık kalır)
            new("Doormat", "laundromat", new Vector3(0f, 0f, 0.6f), 0f, false),
            new("FoldingTable", "laundromat", new Vector3(-1.5f, 0f, 8.3f), 0f, true),
            new("WireCart", "laundromat", new Vector3(4.6f, 0f, 8f), -30f, true),
            new("LaundryBasket_Butter", "laundromat", new Vector3(4.7f, 0f, 7.4f), 15f, true),
            new("LaundryBasket_Mint", "laundromat", new Vector3(4.75f, 0f, 0.7f), -10f, true),
            new("PottedPlant", "laundromat", new Vector3(5.5f, 0f, 0.5f), 0f, true),
            new("PottedPlant", "laundromat", new Vector3(-5.5f, 0f, 9.5f), 40f, true),
            new("WaterCooler", "laundromat", new Vector3(-5.65f, 0f, 8.4f), 90f, true),
            new("TrashBin", "laundromat", new Vector3(-1.9f, 0f, 0.5f), 0f, true),
            new("LostBox", "laundromat", new Vector3(-1.9f, 0f, 4.2f), 15f, true),
            new("ClothBundle", "laundromat", new Vector3(2f, 0f, 9.4f), 0f, true),
            new("WetFloorSign", "laundromat", new Vector3(1.2f, 0f, 1.6f), 30f, true),

            // Tavan
            new("HangingPlant", "laundromat", new Vector3(4f, 3.2f, 0.6f), 0f, false),
            new("CeilingFan", "laundromat", new Vector3(0f, 3.2f, 4.5f), 0f, false),
            new("FluorescentLight", "laundromat", new Vector3(0f, 3.2f, 2.2f), 0f, false),
            new("FluorescentLight", "laundromat", new Vector3(0f, 3.2f, 6f), 0f, false),
            new("FluorescentLight", "depot", new Vector3(0f, 3.2f, 2f), 0f, false),
            new("PendantLamp", "laundromat", new Vector3(-2.5f, 3.2f, 2.5f), 0f, false),

            // Depo
            new("BoxStack", "depot", new Vector3(-4f, 0f, 3.4f), 10f, true),
            new("WireCart", "depot", new Vector3(5.1f, 0f, 2.5f), 90f, true),
            new("LaundryBasket_Mint", "depot", new Vector3(5.3f, 0f, 3.5f), 20f, true),
            new("ClothBundle", "depot", new Vector3(4.6f, 0f, 3.6f), 0f, true),
            new("PosterSun", "depot", new Vector3(-1f, 1.6f, 4f), 180f, false),

            // Gazino
            new("CasinoLamp", "casino", new Vector3(-1.8f, 3.2f, 3f), 0f, false),
            new("CasinoLamp", "casino", new Vector3(2f, 3.2f, 3.5f), 0f, false),
            new("CasinoLamp", "casino", new Vector3(0.6f, 3.2f, 6.3f), 0f, false),
            new("WallSconce", "casino", new Vector3(-6f, 1.9f, 2f), 90f, false),
            new("WallSconce", "casino", new Vector3(-6f, 1.9f, 5f), 90f, false),
            new("WallSconce", "casino", new Vector3(-6f, 1.9f, 8f), 90f, false),
            new("WallSconce", "casino", new Vector3(6f, 1.9f, 1f), -90f, false),
            new("WallSconce", "casino", new Vector3(6f, 1.9f, 9.5f), -90f, false),
            new("Painting", "casino", new Vector3(-6f, 1.8f, 3.5f), 90f, false),
            new("Painting", "casino", new Vector3(-6f, 1.8f, 6.5f), 90f, false),
            new("Painting", "casino", new Vector3(2.5f, 1.8f, 11f), 180f, false),
            new("PalmPlant", "casino", new Vector3(-5.4f, 0f, 1f), 0f, true),
            new("PalmPlant", "casino", new Vector3(5.4f, 0f, 10.4f), 30f, true)
        };

        [Tooltip("Eşyayla değiştirilen greybox parçalar: renderer kapanır, collider kalır (oyun mantığı değişmez).")]
        [SerializeField]
        private HiddenPart[] _hiddenParts =
        {
            new(KitRoom.Laundromat, "Placeholders/Machine_1"),
            new(KitRoom.Laundromat, "Placeholders/Machine_2"),
            new(KitRoom.Laundromat, "Placeholders/Machine_3"),
            new(KitRoom.Laundromat, "Placeholders/Machine_4"),
            new(KitRoom.Laundromat, "Placeholders/Machine_5"),
            new(KitRoom.Laundromat, "Placeholders/Machine_6"),
            new(KitRoom.Laundromat, "Shell/Counter"),
            new(KitRoom.Laundromat, "Shell/Counter_Top"),
            new(KitRoom.Laundromat, "Shell/Bench"),
            new(KitRoom.Laundromat, "Depot/Props/LaundryBags")
        };

        [Header("Yüzeyler")]
        [Tooltip("Cozy palet malzemesi (CozyStyleConfig adı) ya da Kit malzemesi (Kit_*) için kodla üretilen doku.")]
        [SerializeField]
        private SurfaceTexture[] _surfaces =
        {
            new("Floor", KitPattern.Checker, new Color(0.96f, 0.92f, 0.84f), new Color(0.95f, 0.72f, 0.66f), 0.8f, 2),
            new("Wall", KitPattern.Plaster, new Color(0.98f, 0.88f, 0.72f), new Color(0.93f, 0.81f, 0.64f), 2f, 1),
            new("Ceiling", KitPattern.Tiles, new Color(0.98f, 0.95f, 0.88f), new Color(0.88f, 0.84f, 0.76f), 1.2f, 2),
            new("Wood", KitPattern.Wood, new Color(0.86f, 0.62f, 0.38f), new Color(0.70f, 0.46f, 0.25f), 1f, 3),
            new("DarkWood", KitPattern.Wood, new Color(0.42f, 0.22f, 0.14f), new Color(0.30f, 0.15f, 0.09f), 1f, 3),
            new("CasinoWall", KitPattern.Wallpaper, new Color(0.50f, 0.13f, 0.12f), new Color(0.36f, 0.08f, 0.07f), 0.6f, 4),
            new("CasinoFloor", KitPattern.Carpet, new Color(0.50f, 0.12f, 0.14f), new Color(0.30f, 0.06f, 0.08f), 0.8f, 4),
            new("Felt", KitPattern.Fabric, new Color(0.16f, 0.46f, 0.30f), new Color(0.13f, 0.40f, 0.26f), 0.5f, 24),
            new("Velvet", KitPattern.Fabric, new Color(0.70f, 0.13f, 0.17f), new Color(0.55f, 0.08f, 0.11f), 0.5f, 16),
            new("Street", KitPattern.Noise, new Color(0.55f, 0.55f, 0.56f), new Color(0.45f, 0.45f, 0.47f), 2f, 32),
            new("Kit_WallTile", KitPattern.Tiles, new Color(0.64f, 0.84f, 0.74f), new Color(0.95f, 0.93f, 0.86f), 0.6f, 4),
            new("Kit_Wainscot", KitPattern.Wood, new Color(0.36f, 0.19f, 0.12f), new Color(0.26f, 0.13f, 0.08f), 1f, 3)
        };

        [Header("Lambri")]
        [SerializeField]
        private Wainscot[] _wainscots =
        {
            new(KitRoom.Laundromat, "Wall", "Depot", 1.15f, "Kit_WallTile", "Kit_White"),
            new(KitRoom.BackRoom, "CasinoWall", "", 1.0f, "Kit_Wainscot", "Kit_Brass")
        };

        [Min(0.005f)][SerializeField] private float _wainscotDepth = 0.015f;
        [Min(0.01f)][SerializeField] private float _railHeight = 0.05f;
        [Min(0.005f)][SerializeField] private float _railDepth = 0.03f;

        [Header("Doku")]
        [Range(64, 1024)][SerializeField] private int _textureSize = 512;
        [Tooltip("Blender'daki küp izdüşümünde bir UV birimi kaç metre (kit_build.py cube_size).")]
        [Min(0.1f)][SerializeField] private float _modelUvMeters = 2f;
        [Tooltip("Normal haritasında yükseklik farkının eğime çevrilme katsayısı.")]
        [Min(0f)][SerializeField] private float _normalStrength = 4f;
        [Tooltip("Derz/ek yerlerinin parlaklık çarpanı (pürüzlülük haritası).")]
        [Range(0f, 1f)][SerializeField] private float _groutSmoothness = 0.25f;

        [Header("Eşya ışığı")]
        [Tooltip("En büyük ölçüsü bundan büyük eşyalar lightmap'e pişer (temas gölgesi), küçükler ışık probundan aydınlanır.")]
        [Min(0f)][SerializeField] private float _lightmapMinSize = 0.6f;
        [Range(0.05f, 2f)][SerializeField] private float _propLightmapScale = 0.5f;

        public IReadOnlyList<RoomAnchor> Rooms => _rooms;
        public IReadOnlyList<KitPlacement> Placements => _placements;
        public IReadOnlyList<HiddenPart> HiddenParts => _hiddenParts;
        public IReadOnlyList<SurfaceTexture> Surfaces => _surfaces;
        public IReadOnlyList<Wainscot> Wainscots => _wainscots;
        public float WainscotDepth => _wainscotDepth;
        public float RailHeight => _railHeight;
        public float RailDepth => _railDepth;
        public int TextureSize => _textureSize;
        public float ModelUvMeters => _modelUvMeters;
        public float NormalStrength => _normalStrength;
        public float GroutSmoothness => _groutSmoothness;
        public float LightmapMinSize => _lightmapMinSize;
        public float PropLightmapScale => _propLightmapScale;

        /// <summary>Id'si verilen oda çapası; yoksa false.</summary>
        public bool TryGetRoom(string id, out RoomAnchor room)
        {
            foreach (var r in _rooms)
            {
                if (r.Id == id)
                {
                    room = r;
                    return true;
                }
            }

            room = default;
            return false;
        }

        [Serializable]
        public struct RoomAnchor
        {
            [SerializeField] private string _id;
            [SerializeField] private KitRoom _prefab;
            [Tooltip("Oda prefab'ında dekorun bağlanacağı nesne (oda nesnesi kapalıysa dekoru da görünmez).")]
            [SerializeField] private string _parent;
            [Tooltip("Odanın başlangıcı, üst nesnenin yerel uzayında (ön duvar ortası, zemin).")]
            [SerializeField] private Vector3 _origin;

            public RoomAnchor(string id, KitRoom prefab, string parent, Vector3 origin)
            {
                _id = id;
                _prefab = prefab;
                _parent = parent;
                _origin = origin;
            }

            public string Id => _id;
            public KitRoom Prefab => _prefab;
            public string Parent => _parent;
            public Vector3 Origin => _origin;
        }

        [Serializable]
        public struct KitPlacement
        {
            [SerializeField] private string _model;
            [SerializeField] private string _room;
            [SerializeField] private Vector3 _position;
            [SerializeField] private float _yaw;
            [Tooltip("Zemindeki eşyalar için kutu collider (oyuncu içinden geçmesin).")]
            [SerializeField] private bool _collider;

            public KitPlacement(string model, string room, Vector3 position, float yaw, bool collider)
            {
                _model = model;
                _room = room;
                _position = position;
                _yaw = yaw;
                _collider = collider;
            }

            public string Model => _model;

            /// <summary>Oda çapası id'si (<see cref="RoomAnchor.Id"/>).</summary>
            public string Room => _room;
            public Vector3 Position => _position;
            public float Yaw => _yaw;
            public bool Collider => _collider;
        }

        [Serializable]
        public struct HiddenPart
        {
            [SerializeField] private KitRoom _room;
            [SerializeField] private string _path;

            public HiddenPart(KitRoom room, string path)
            {
                _room = room;
                _path = path;
            }

            public KitRoom Room => _room;
            public string Path => _path;
        }

        [Serializable]
        public struct SurfaceTexture
        {
            [SerializeField] private string _material;
            [SerializeField] private KitPattern _pattern;
            [SerializeField] private Color _colorA;
            [SerializeField] private Color _colorB;
            [Tooltip("Bir doku kaç metreyi kaplar.")]
            [Min(0.05f)][SerializeField] private float _meters;
            [Tooltip("Doku içindeki tekrar (karo, damar, iplik sayısı).")]
            [Min(1)][SerializeField] private int _count;

            public SurfaceTexture(string material, KitPattern pattern, Color a, Color b, float meters, int count)
            {
                _material = material;
                _pattern = pattern;
                _colorA = a;
                _colorB = b;
                _meters = meters;
                _count = count;
            }

            public string Material => _material;
            public KitPattern Pattern => _pattern;
            public Color ColorA => _colorA;
            public Color ColorB => _colorB;
            public float Meters => _meters;
            public int Count => _count;
        }

        [Serializable]
        public struct Wainscot
        {
            [SerializeField] private KitRoom _room;
            [Tooltip("Bu Cozy palet malzemesini kullanan ve zemine değen duvar parçalarına.")]
            [SerializeField] private string _wallMaterial;
            [Tooltip("Yolunda bu ad geçen parçalar hariç (ör. Depot).")]
            [SerializeField] private string _excludePath;
            [Min(0.1f)][SerializeField] private float _height;
            [SerializeField] private string _material;
            [SerializeField] private string _railMaterial;

            public Wainscot(KitRoom room, string wallMaterial, string excludePath, float height, string material, string railMaterial)
            {
                _room = room;
                _wallMaterial = wallMaterial;
                _excludePath = excludePath;
                _height = height;
                _material = material;
                _railMaterial = railMaterial;
            }

            public KitRoom Room => _room;
            public string WallMaterial => _wallMaterial;
            public string ExcludePath => _excludePath;
            public float Height => _height;
            public string Material => _material;
            public string RailMaterial => _railMaterial;
        }
    }
}
