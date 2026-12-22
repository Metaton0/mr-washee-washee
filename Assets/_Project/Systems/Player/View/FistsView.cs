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
        [Tooltip("Yumruk biçimindeki eller (sağ, sol): boşken görünür.")]
        [SerializeField] private GameObject[] _fistModels = new GameObject[0];
        [Tooltip("Tutan eller (sağ, sol): eşya taşırken görünür.")]
        [SerializeField] private GameObject[] _gripModels = new GameObject[0];
        [Tooltip("Varsa: eşya tutulurken sol tık yumruk değil fırlatmadır.")]
        [SerializeField] private PlayerGrabber _grabber;

        private readonly FistMotion _motion = new FistMotion();
        private Vector3 _rightRest;
        private Vector3 _leftRest;
        private Quaternion _rightRotation;
        private Quaternion _leftRotation;
        private Vector3 _lastPosition;
        private float _walked;
        private float _swayWeight;
        private bool _holdingShown;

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
            _rightRotation = _rightFist != null ? _rightFist.localRotation : Quaternion.identity;
            _leftRotation = _leftFist != null ? _leftFist.localRotation : Quaternion.identity;
            _lastPosition = transform.position;
            ShowHolding(false);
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
            var holding = _grabber != null && _grabber.IsHolding;
            if (holding != _holdingShown)
            {
                ShowHolding(holding);
            }

            Place(_rightFist, _rightRest + Sway(true), _rightRotation, _motion.ForwardOffset(true, settings), _config.PunchRoll, settings);
            Place(_leftFist, _leftRest + Sway(false), _leftRotation, _motion.ForwardOffset(false, settings), -_config.PunchRoll, settings);
            TrackWalk();
        }

        /// <summary>Boş elde yumruk, eşya taşırken tutan el.</summary>
        private void ShowHolding(bool holding)
        {
            _holdingShown = holding;
            foreach (var model in _fistModels)
            {
                if (model != null)
                {
                    model.SetActive(!holding);
                }
            }

            foreach (var model in _gripModels)
            {
                if (model != null)
                {
                    model.SetActive(holding);
                }
            }
        }

        private void TrackWalk()
        {
            var step = transform.position - _lastPosition;
            _lastPosition = transform.position;
            step.y = 0f;
            var distance = step.magnitude;
            var speed = Time.deltaTime > 0f ? distance / Time.deltaTime : 0f;
            _walked += distance;
            _swayWeight = Mathf.MoveTowards(_swayWeight, speed > 0.3f && speed < 15f ? 1f : 0f, Time.deltaTime * 5f);
        }

        private Vector3 Sway(bool right)
        {
            var phase = _walked * _config.HandSwayPerMeter + (right ? 0f : Mathf.PI);
            var sway = _config.HandSway * _swayWeight;
            var breath = Mathf.Sin(Time.time * 1.6f + (right ? 0f : 0.6f)) * _config.HandBreath;
            return new Vector3(Mathf.Cos(phase) * sway * 0.5f, -Mathf.Abs(Mathf.Sin(phase)) * sway + breath, Mathf.Sin(phase) * sway);
        }

        private static void Place(Transform fist, Vector3 rest, Quaternion rotation, float forward, float roll, in FistSettings settings)
        {
            if (fist != null)
            {
                fist.localPosition = rest + Vector3.forward * forward;
                var reach = settings.LungeDistance > 0f ? Mathf.Clamp01(forward / settings.LungeDistance) : 0f;
                fist.localRotation = rotation * Quaternion.Euler(0f, 0f, roll * reach);
            }
        }
    }
}
