using System;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Ekrandaki iki büyük yumruk (docs/13: "yumruklar ekranda büyük, vuruşta öne atılır").
    /// Yalnızca yerel oyuncuda açıktır ve yalnızca görseldir: vuruşun sonucunu <c>Combat</c> (#16) belirler,
    /// <see cref="PunchReleased"/>'i dinler. Hareket kuralları <see cref="FistMotion"/>'da.
    /// </summary>
    public sealed class FistsView : MonoBehaviour
    {
        [SerializeField] private PlayerConfig _config;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private Transform _rightFist;
        [SerializeField] private Transform _leftFist;
        [Tooltip("Varsa: eşya tutulurken sol tık yumruk değil fırlatmadır.")]
        [SerializeField] private PlayerGrabber _grabber;

        private readonly FistMotion _motion = new FistMotion();
        private Vector3 _rightRest;
        private Vector3 _leftRest;

        /// <summary>Yumruk atıldı (yerel). Değer dolum oranı, 0-1 (1 = tam dolu güçlü yumruk).</summary>
        public event Action<float> PunchReleased;

        public FistMotion Motion => _motion;

        private float _frozenFor;

        /// <summary>Vuruş anı donması (hit-stop, docs/13: 50-70 ms): yumruklar kısa süre olduğu yerde kalır.</summary>
        public void Freeze(float seconds)
        {
            _frozenFor = Mathf.Max(_frozenFor, seconds);
        }

        private void Awake()
        {
            _rightRest = _rightFist != null ? _rightFist.localPosition : Vector3.zero;
            _leftRest = _leftFist != null ? _leftFist.localPosition : Vector3.zero;
        }

        private void Update()
        {
            var settings = _config.Fists;

            if (_input != null && _input.IsReading)
            {
                var grabberUsesPunch = _grabber != null && (_grabber.IsHolding || _grabber.HandledPunchThisFrame);
                if (_input.PunchPressedThisFrame && !grabberUsesPunch)
                {
                    _motion.BeginCharge();
                }

                if (_input.PunchReleasedThisFrame)
                {
                    var charge = _motion.Release(settings);
                    if (charge >= 0f)
                    {
                        PunchReleased?.Invoke(charge);
                    }
                }
            }

            if (_frozenFor > 0f)
            {
                _frozenFor -= Time.deltaTime;
                return;
            }

            _motion.Tick(settings, Time.deltaTime);
            Place(_rightFist, _rightRest, _motion.ForwardOffset(true, settings));
            Place(_leftFist, _leftRest, _motion.ForwardOffset(false, settings));
        }

        private static void Place(Transform fist, Vector3 rest, float forward)
        {
            if (fist != null)
            {
                fist.localPosition = rest + Vector3.forward * forward;
            }
        }
    }
}
