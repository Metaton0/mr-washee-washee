using System;
using UnityEngine;

namespace MrWashee.Street
{
    public enum SignalColor
    {
        Red = 0,
        Amber = 1,
        Green = 2
    }

    /// <summary>Trafik ışığı süreleri (sn).</summary>
    [Serializable]
    public sealed class SignalTuning
    {
        [Min(1f)] public float mainGreen = 16f;
        [Min(1f)] public float sideGreen = 8f;
        [Min(0.5f)] public float amber = 2.2f;
        [Tooltip("İki yön de kırmızı: kavşak boşalır.")]
        [Min(0f)] public float allRed = 1.6f;
    }

    /// <summary>İki gruplu kavşak: ana cadde ve yan sokak sırayla geçer.</summary>
    public sealed class SignalPlan
    {
        public const string Main = "main";
        public const string Side = "side";

        private readonly SignalTuning _tuning;
        private float _time;

        public SignalPlan(SignalTuning tuning, float start = 0f)
        {
            _tuning = tuning;
            _time = start;
        }

        public float Cycle => _tuning.mainGreen + _tuning.sideGreen + 2f * (_tuning.amber + _tuning.allRed);

        public void Tick(float dt) => _time = Mathf.Repeat(_time + dt, Cycle);

        public SignalColor Color(string group)
        {
            if (string.IsNullOrEmpty(group))
            {
                return SignalColor.Green;
            }

            var half = _tuning.mainGreen + _tuning.amber + _tuning.allRed;
            return group == Side ? Phase(_time - half, _tuning.sideGreen) : Phase(_time, _tuning.mainGreen);
        }

        private SignalColor Phase(float t, float green)
        {
            if (t < 0f || t >= green + _tuning.amber)
            {
                return SignalColor.Red;
            }

            return t < green ? SignalColor.Green : SignalColor.Amber;
        }
    }
}
