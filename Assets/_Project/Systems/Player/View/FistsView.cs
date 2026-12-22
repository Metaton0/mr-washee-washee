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
        private readonly FistGuard _guard = new FistGuard();
        private bool _reachShown;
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

        /// <summary>Sağ elde küçük bir eşya (içki) var: el açık ve önde durur.</summary>
        public bool CarriesItem { get; set; }

        private bool _itemShown;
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
                    _guard.Raise(_config.GuardSeconds);
                }

                if (_input.PushPressedThisFrame)
                {
                    _guard.Raise(_config.GuardSeconds);
                }

                if (_input.InteractPressedThisFrame)
                {
                    _guard.BeginReach();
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
            if (_motion.IsCharging || _motion.IsLunging || holding)
            {
                _guard.Raise(holding ? 0.1f : _config.GuardSeconds);
            }

            _guard.Tick(Time.deltaTime, _config.GuardRaiseSeconds, _config.GuardLowerSeconds, _config.ReachSeconds);
            if (holding != _holdingShown || _guard.IsReaching != _reachShown || CarriesItem != _itemShown)
            {
                ShowHolding(holding);
            }

            Place(_rightFist, _rightRest, _rightRotation, true, settings);
            Place(_leftFist, _leftRest, _leftRotation, false, settings);
            TrackWalk();
        }

        /// <summary>Boş elde yumruk, eşya taşırken tutan el.</summary>
        private void ShowHolding(bool holding)
        {
            _holdingShown = holding;
            _reachShown = _guard.IsReaching;
            _itemShown = CarriesItem;
            for (var i = 0; i < _fistModels.Length; i++)
            {
                // Sıra: sağ, sol. E'ye basınca yalnızca sağ el açılır.
                var open = holding || ((_reachShown || _itemShown) && i == 0);
                Show(_fistModels, i, !open);
                Show(_gripModels, i, open);
            }
        }

        private static void Show(GameObject[] models, int index, bool shown)
        {
            if (index < models.Length && models[index] != null)
            {
                models[index].SetActive(shown);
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

        private void Place(Transform fist, Vector3 rest, Quaternion rotation, bool right, in FistSettings settings)
        {
            if (fist == null)
            {
                return;
            }

            var side = right ? 1f : -1f;
            var forward = _motion.ForwardOffset(right, settings);
            var lunge = settings.LungeDistance > 0f ? Mathf.Clamp01(forward / settings.LungeDistance) : 0f;
            var guard = Mathf.SmoothStep(0f, 1f, _guard.Weight);
            var reach = right ? _guard.Reach : 0f;
            var low = right && CarriesItem ? 0f : (1f - guard) * (1f - reach);
            var position = rest + Sway(right) + Mirror(_config.HandLowOffset, side) * low + Mirror(_config.ReachOffset, side) * reach;
            // Yumruk düz değil, ekranın ortasına doğru kıvrılarak gider.
            position += new Vector3(-rest.x * _config.PunchInward * lunge, _config.PunchRise * lunge, forward);
            if (_motion.IsCharging && right == _motion.RightActive)
            {
                var shake = _motion.Charge01 * _config.ChargeShake;
                position += new Vector3(Mathf.Sin(Time.time * 71f), Mathf.Sin(Time.time * 59f), 0f) * shake;
            }

            fist.localPosition = position;
            // Kol omuzdan (ekranın alt köşesinden) uzanır.
            var shoulder = new Vector3(rest.x * 1.3f, rest.y - 0.15f, 0f);
            var aim = Quaternion.FromToRotation(rest - shoulder, position - shoulder);
            fist.localRotation = Quaternion.Slerp(Quaternion.identity, aim, lunge) * rotation * Quaternion.Euler(_config.HandLowTilt * low, 0f, _config.PunchRoll * side * lunge);
            fist.localScale = new Vector3(1f, 1f, 1f + _config.PunchStretch * lunge);
        }

        private static Vector3 Mirror(Vector3 offset, float side) => new Vector3(offset.x * side, offset.y, offset.z);
    }
}
