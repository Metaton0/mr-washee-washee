using System;
using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>Kedinin gidebildiği nokta türü (docs/30).</summary>
    public enum CatSpotKind : byte
    {
        /// <summary>Zeminde dolaşma.</summary>
        Floor = 0,

        /// <summary>Uyuma (makine üstü, bank).</summary>
        Sleep = 1,

        /// <summary>Raf/tezgah: yakındaki eşyayı iter.</summary>
        Shelf = 2,

        /// <summary>Polis içerideyken gazino dolabının önünde oturur (küçük ipucu).</summary>
        Guard = 3
    }

    /// <summary>Kedi noktası (dünya konumu, tür). <c>CatConfig</c>'te durur.</summary>
    [Serializable]
    public struct CatSpot
    {
        /// <summary>Dibinden bu kadar yüksekteki nokta zıplanarak çıkılan yerdir (m).</summary>
        private const float HighEnough = 0.05f;

        [SerializeField] private Vector3 _position;
        [SerializeField] private CatSpotKind _kind;

        [Tooltip("Yüksekteki noktanın dibi: oraya buradan zıplar, inerken buraya atlar. Zemindekinde kullanılmaz.")]
        [SerializeField] private Vector3 _foot;

        [Tooltip("Varınca döndüğü yön (derece). Zeminde dolaşırken geldiği yöne bakar.")]
        [SerializeField] private float _yaw;

        [Tooltip("Nokta duvarla kapalı başlayan bir odadaysa odanın id'si (ör. room.laundromat_left): oda açılmadan gitmez. Boş: hep açık.")]
        [SerializeField] private string _room;

        public CatSpot(Vector3 position, CatSpotKind kind, string room = null)
            : this(position, kind, new Vector3(position.x, 0f, position.z), 0f, room)
        {
        }

        public CatSpot(Vector3 position, CatSpotKind kind, Vector3 foot, float yaw, string room = null)
        {
            _position = position;
            _kind = kind;
            _foot = foot;
            _yaw = yaw;
            _room = room;
        }

        public Vector3 Position => _position;
        public CatSpotKind Kind => _kind;
        public Vector3 Foot => _foot;
        public float Yaw => _yaw;

        /// <summary>Noktanın odası (<see cref="VenueRooms"/>); baştan açık yerdeyse boş.</summary>
        public string Room => _room;

        public bool IsHigh => _position.y > _foot.y + HighEnough;
    }

    /// <summary>Kedinin durumu (ağda bayt olarak gider).</summary>
    public enum CatState : byte
    {
        Idle = 0,
        Walking = 1,
        Sleeping = 2,
        Knocking = 3,
        Guarding = 4,
        Purring = 5
    }
}
