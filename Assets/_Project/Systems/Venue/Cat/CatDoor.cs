using System;
using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>
    /// İki oda arasındaki geçiş (dünya konumu): kedi bir yandan öbür yana ancak <see cref="A"/> ve <see cref="B"/>'den geçerek gider,
    /// duvarın içinden geçmez. İkisi aynıysa kapı yok sayılır.
    /// </summary>
    [Serializable]
    public struct CatDoor
    {
        [SerializeField] private Vector3 _a;
        [SerializeField] private Vector3 _b;

        public CatDoor(Vector3 a, Vector3 b)
        {
            _a = a;
            _b = b;
        }

        public Vector3 A => _a;
        public Vector3 B => _b;

        /// <summary>Bu iki yer duvarın ayrı yanlarında mı; öyleyse önce uğranacak kapı ağzı ve öbürü.</summary>
        public bool IsBetween(Vector3 from, Vector3 to, out Vector3 near, out Vector3 far)
        {
            var across = Flat(_b - _a);
            var middle = (_a + _b) * 0.5f;
            var start = Vector3.Dot(Flat(from - middle), across);
            var end = Vector3.Dot(Flat(to - middle), across);
            near = start < 0f ? _a : _b;
            far = start < 0f ? _b : _a;
            return start * end < 0f;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
