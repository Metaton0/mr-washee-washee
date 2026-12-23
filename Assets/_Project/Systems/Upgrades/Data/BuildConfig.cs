using System;
using System.Collections.Generic;
using MrWashee.Venue;
using UnityEngine;

namespace MrWashee.Upgrades
{
    /// <summary>
    /// Build modu ve duvar yıkma sayıları (docs/10 "Faz 2 öneri sayıları", docs/26 §3). Alanların ölçüsü Venue'nun
    /// <see cref="VenueLayoutConfig"/>'inden gelir (tek yer); burada grid, eşyalar, odalar ve boş kalacak yollar durur.
    /// </summary>
    [CreateAssetMenu(fileName = "BuildConfig", menuName = "MrWashee/Upgrades/Build Config")]
    public sealed class BuildConfig : ScriptableObject
    {
        [Serializable]
        public sealed class ItemEntry
        {
            [Tooltip("Sabit metin id (kayıtta durur). Sipariş kataloğundaki eşya id'siyle aynı.")]
            public string id = "stool";

            [Tooltip("Alış fiyatı (₺); satışta bunun SellRefundRatio'su geri gelir. Sipariş kataloğuyla aynı tutulur (test denetler).")]
            [Min(0)] public int price = 80;

            [Tooltip("Kapladığı hücre (x, z), döndürülmemiş.")]
            [Min(1)] public int widthCells = 1;
            [Min(1)] public int depthCells = 1;

            [Tooltip("Greybox görünüş ölçüsü (m).")]
            public Vector3 size = new Vector3(0.42f, 0.75f, 0.42f);

            public Material material;
        }

        [Serializable]
        public sealed class RoomEntry
        {
            [Tooltip("Sabit metin id, ör. room.casino_ext (kayıtta durur).")]
            public string id = VenueRooms.CasinoExtension;

            [Tooltip("Temiz para (₺).")]
            [Min(0)] public int price = 1500;

            [Tooltip("Bu günün sonundan itibaren açılabilir.")]
            [Min(1)] public int unlockDay = 6;
        }

        [Serializable]
        public sealed class KeepClearEntry
        {
            [Tooltip("Ne için boş (yalnızca not).")]
            public string note;

            public Vector2 min;
            public Vector2 max;
        }

        [SerializeField] private VenueLayoutConfig _layout;

        [Header("Grid")]
        [Tooltip("Hücre (m).")]
        [Min(0.1f)][SerializeField] private float _cellSize = 0.5f;

        [Tooltip("Satışta alış fiyatının geri gelen oranı (temiz).")]
        [Range(0f, 1f)][SerializeField] private float _sellRefundRatio = 0.5f;

        [Header("Eşyalar")]
        [SerializeField] private List<ItemEntry> _items = new List<ItemEntry> { new ItemEntry() };

        [Header("Odalar (sırayla açılır)")]
        [SerializeField]
        private List<RoomEntry> _rooms = new List<RoomEntry>
        {
            new RoomEntry { id = VenueRooms.CasinoBack, price = 600, unlockDay = 2 },
            new RoomEntry { id = VenueRooms.LaundromatLeft, price = 900, unlockDay = 4 },
            new RoomEntry()
        };

        [Header("Boş kalacak yollar (x, z metre)")]
        [SerializeField]
        private List<KeepClearEntry> _keepClear = new List<KeepClearEntry>
        {
            new KeepClearEntry { note = "Depo dolabının önü", min = new Vector2(2.1f, 14f), max = new Vector2(3.9f, 15.6f) },
            new KeepClearEntry { note = "Yıkılan duvarın iki yanı", min = new Vector2(5f, 16f), max = new Vector2(7.2f, 21.2f) }
        };

        [Header("Engel denetimi ve hayalet")]
        [Tooltip("Fiziksel engel aranan yükseklik aralığı (m): zemin sayılmasın diye alttan boşluk.")]
        [SerializeField] private Vector2 _obstacleHeight = new Vector2(0.08f, 1.6f);

        [Tooltip("Hayaletin göz önünde en uzak mesafesi (m).")]
        [Min(1f)][SerializeField] private float _ghostReach = 8f;

        [SerializeField] private Color _ghostValid = new Color(0.3f, 1f, 0.45f, 0.45f);
        [SerializeField] private Color _ghostInvalid = new Color(1f, 0.25f, 0.2f, 0.45f);

        public VenueLayoutConfig Layout => _layout;
        public float CellSize => _cellSize;
        public float SellRefundRatio => _sellRefundRatio;
        public IReadOnlyList<ItemEntry> Items => _items;
        public IReadOnlyList<RoomEntry> RoomEntries => _rooms;
        public Vector2 ObstacleHeight => _obstacleHeight;
        public float GhostReach => _ghostReach;
        public Color GhostValid => _ghostValid;
        public Color GhostInvalid => _ghostInvalid;

        public BuildRules CreateRules() => new BuildRules(_cellSize, _sellRefundRatio);

        public ItemEntry FindItem(string id) => _items.Find(i => i != null && i.id == id);

        public List<BuildItemSpec> CreateItems()
        {
            var list = new List<BuildItemSpec>();
            foreach (var item in _items)
            {
                if (item != null && !string.IsNullOrEmpty(item.id))
                {
                    list.Add(new BuildItemSpec(item.id, item.price, item.widthCells, item.depthCells));
                }
            }

            return list;
        }

        /// <summary>
        /// Odalar; yerleşim alanı Venue ölçüsünden (gazino arka bölümü ve gazino genişletme). Eşya yalnızca gazinoya konduğu için
        /// çamaşırhanenin sol bölümünün alanı boştur.
        /// </summary>
        public List<RoomSpec> CreateRooms()
        {
            var list = new List<RoomSpec>();
            foreach (var room in _rooms)
            {
                if (room == null || string.IsNullOrEmpty(room.id))
                {
                    continue;
                }

                var area = default(CellRect);
                if (_layout != null && room.id == VenueRooms.CasinoExtension)
                {
                    area = Inside(_layout.ExtensionArea());
                }
                else if (_layout != null && room.id == VenueRooms.CasinoBack)
                {
                    area = Inside(_layout.CasinoBackArea());
                }

                list.Add(new RoomSpec(room.id, room.price, room.unlockDay, area));
            }

            return list;
        }

        /// <summary>
        /// Baştan açık yerleşim alanı: gazino. Odalar arasında gazino arka bölümü varsa (küçük başlangıç, #155) yalnızca
        /// gazinonun açık kısmı (ön bölüm ve bar koridoru); arka bölüm odası açılınca kendi alanıyla eklenir.
        /// </summary>
        public List<CellRect> CreateBaseAreas()
        {
            var list = new List<CellRect>();
            if (_layout == null)
            {
                return list;
            }

            if (_rooms.Exists(r => r != null && r.id == VenueRooms.CasinoBack))
            {
                foreach (var area in _layout.CasinoOpenAreas())
                {
                    list.Add(Inside(area));
                }
            }
            else
            {
                list.Add(Inside(_layout.CasinoArea()));
            }

            return list;
        }

        public List<CellRect> CreateKeepClear()
        {
            var list = new List<CellRect>();
            foreach (var keep in _keepClear)
            {
                if (keep != null)
                {
                    list.Add(CellRect.Touching(keep.min.x, keep.min.y, keep.max.x, keep.max.y, _cellSize));
                }
            }

            return list;
        }

        /// <summary>Hücrenin köşesi (dünya, y=0).</summary>
        public Vector3 CellCorner(int x, int z) => new Vector3(x * _cellSize, 0f, z * _cellSize);

        /// <summary>Dünya noktasının içinde olduğu hücre.</summary>
        public Vector2Int CellOf(Vector3 world) =>
            new Vector2Int(Mathf.FloorToInt(world.x / _cellSize), Mathf.FloorToInt(world.z / _cellSize));

        private CellRect Inside(Rect rect) => CellRect.Inside(rect.xMin, rect.yMin, rect.xMax, rect.yMax, _cellSize);
    }
}
