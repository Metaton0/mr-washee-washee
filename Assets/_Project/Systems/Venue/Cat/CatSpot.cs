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
        [SerializeField] private Vector3 _position;
        [SerializeField] private CatSpotKind _kind;

        public CatSpot(Vector3 position, CatSpotKind kind)
        {
            _position = position;
            _kind = kind;
        }

        public Vector3 Position => _position;
        public CatSpotKind Kind => _kind;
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
