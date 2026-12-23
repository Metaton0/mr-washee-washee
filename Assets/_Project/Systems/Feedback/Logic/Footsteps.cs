using System;
using UnityEngine;

namespace MrWashee.Feedback
{
    /// <summary>Yürüyenin yatayda aldığı yola göre adım anını bulur. Işınlanma ve yerinde titreme adım sayılmaz.</summary>
    [Serializable]
    public struct StepSettings
    {
        [Tooltip("Yürürken adım boyu (m).")] public float WalkStride;
        [Tooltip("Koşarken adım boyu (m).")] public float RunStride;
        [Tooltip("Bu hızdan (m/sn) sonra koşu sayılır.")] public float RunSpeed;
        [Tooltip("Bu hızın altı duruyor sayılır (m/sn).")] public float MinSpeed;
        [Tooltip("Bir karede bundan çok yol (m) ışınlanmadır.")] public float MaxJump;
    }

    public struct Footsteps
    {
        private Vector3 _last;
        private float _walked;
        private bool _started;

        /// <returns>Bu karede ayak yere bastıysa true.</returns>
        public bool Advance(Vector3 position, float deltaTime, in StepSettings settings)
        {
            var delta = position - _last;
            delta.y = 0f;
            var distance = delta.magnitude;
            var first = !_started;
            _last = position;
            _started = true;
            if (first || deltaTime <= 0f || distance > settings.MaxJump)
            {
                _walked = 0f;
                return false;
            }

            var speed = distance / deltaTime;
            if (speed < settings.MinSpeed)
            {
                // Durunca bir sonraki ilk adım gecikmeden gelsin.
                _walked = Mathf.MoveTowards(_walked, settings.WalkStride * 0.5f, deltaTime);
                return false;
            }

            _walked += distance;
            var stride = Mathf.Max(0.1f, speed >= settings.RunSpeed ? settings.RunStride : settings.WalkStride);
            if (_walked < stride)
            {
                return false;
            }

            _walked %= stride;
            return true;
        }
    }
}
