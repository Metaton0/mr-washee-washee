using System;
using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>Kedinin çevresinden dolaştığı yuvarlak engel (dünya konumu, yatay yarıçap).</summary>
    [Serializable]
    public struct CatObstacle
    {
        [SerializeField] private Vector3 _position;
        [SerializeField, Min(0f)] private float _radius;

        public CatObstacle(Vector3 position, float radius)
        {
            _position = position;
            _radius = radius;
        }

        public Vector3 Position => _position;
        public float Radius => _radius;
    }
}
