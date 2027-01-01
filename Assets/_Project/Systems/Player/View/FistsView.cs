using System;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Ekrandaki iki büyük yumruk (docs/13: "yumruklar ekranda büyük, vuruşta öne atılır").
    /// Yalnızca yerel oyuncuda açıktır ve yalnızca görseldir: vuruşun sonucunu <c>Combat</c> (#16) belirler,
    /// <see cref="PunchReleased"/>'i dinler. Eller neye değiyorsa oraya gider (#186): tutulan eşyanın tutma yerine
    /// (<see cref="HoldRules"/>), yumruk ve itme hedefe, E'de bakılan noktaya (<see cref="ArmReach"/>). Hareket kuralları
    /// <see cref="FistMotion"/>'da.
    /// </summary>
    [DefaultExecutionOrder(100)] // Kamera ve tutulan eşya bu karedeki yerini aldıktan sonra.
    public sealed class FistsView : MonoBehaviour
    {
        [SerializeField] private PlayerConfig _config;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private Transform _rightFist;
        [SerializeField] private Transform _leftFist;
        [Tooltip("Yumruk biçimindeki eller (sağ, sol): vururken görünür; boşta eller ekranda yoktur.")]
        [SerializeField] private GameObject[] _fistModels = new GameObject[0];
        [Tooltip("Tutan eller (sağ, sol): eşya taşırken görünür.")]
        [SerializeField] private GameObject[] _gripModels = new GameObject[0];
        [Tooltip("Bardak tutan sağ el: içki taşırken görünür.")]
        [SerializeField] private GameObject _cupModel;
        [Tooltip("Varsa: eşya tutulurken sol tık yumruk değil fırlatmadır.")]
        [SerializeField] private PlayerGrabber _grabber;

        private readonly FistMotion _motion = new FistMotion();
        private readonly FistGuard _guard = new FistGuard();
        private Arm _right;
        private Arm _left;
        private Vector3? _hitPoint;
        private Vector3? _touchPoint;
        private Vector3 _lastPosition;
        private float _walked;
        private float _swayWeight;
        private float _readyAt;
        private bool _holdsTool;
        private HandGrip _toolGrip;
        private readonly PunchBuffer _punch = new PunchBuffer();

        /// <summary>Yumruk atıldı (yerel). Değer dolum oranı, 0-1 (1 = tam dolu güçlü yumruk).</summary>
        public event Action<float> PunchReleased;

        public FistMotion Motion => _motion;

        /// <summary>Sağ elde küçük bir eşya (içki) var: el açık ve önde durur.</summary>
        public bool CarriesItem { get; set; }

        /// <summary>Elindeki alet (makine tamirinde İngiliz anahtarı); sağ el sapını tutar.</summary>
        public ToolWorkView Tool { get; set; }

        /// <summary>Vuruş anı donması (hit-stop, docs/13: 50-70 ms): el değdiği yerde kısa süre kalır.</summary>
        public void Freeze(float seconds)
        {
            _motion.StopOnContact(seconds);
            if (_grabber != null)
            {
                _grabber.Swing.StopOnContact(seconds);
            }
        }

        /// <summary>Bu saatten önce yeni yumruk atılmaz (vuruş bekleme süresi, <c>Combat</c>): erken basılan tuş o anı bekler.</summary>
        public void RestUntil(float time) => _readyAt = time;

        /// <summary>Atılan yumruğun değeceği yer (dünya); <c>null</c> = boşa.</summary>
        public void AimPunch(Vector3? point) => _hitPoint = point;

        /// <summary>İtme: iki el öne gider; hedef varsa ona değer.</summary>
        public void Shove(Vector3? point)
        {
            _hitPoint = point;
            _guard.Raise(_config.GuardSeconds);
            _motion.BeginShove();
        }

        private void Awake()
        {
            _right = new Arm(_rightFist, true, Model(_fistModels, 0), Model(_gripModels, 0), _cupModel);
            _left = new Arm(_leftFist, false, Model(_fistModels, 1), Model(_gripModels, 1), null);
            _lastPosition = transform.position;
        }

        private static GameObject Model(GameObject[] models, int index) => index < models.Length ? models[index] : null;

        private void Update()
        {
            var settings = _config.Fists;
            if (_input != null && _input.IsReading)
            {
                ReadInput(settings);
            }

            _motion.Tick(settings, Time.deltaTime);
            var holding = _grabber != null && _grabber.IsHolding;
            if (_motion.IsCharging || _motion.IsLunging)
            {
                _guard.Raise(_config.GuardSeconds);
            }

            // Eşyayı yalnızca tutan el gösterir (GripHand); boştaki öteki el yumruk olup beklemez.
            var carries = CarriesItem && !holding;
            var seconds = carries ? _config.GuardRaiseSeconds : _config.GuardLowerSeconds;
            _right.Carry = Mathf.MoveTowards(_right.Carry, carries ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, seconds));

            _guard.Tick(Time.deltaTime, _config.GuardRaiseSeconds, _config.GuardLowerSeconds, _config.ReachSeconds);
        }

        private void ReadInput(in FistSettings settings)
        {
            var grabberUsesPunch = _grabber != null && (_grabber.IsHolding || _grabber.HandledPunchThisFrame);
            if (_input.PunchPressedThisFrame && !grabberUsesPunch)
            {
                _punch.Press(_motion);
                _guard.Raise(_config.GuardSeconds);
            }

            if (_input.PushPressedThisFrame)
            {
                _guard.Raise(_config.GuardSeconds);
            }

            if (_input.InteractPressedThisFrame && (_grabber == null || !_grabber.HandledInteractThisFrame))
            {
                _touchPoint = LookedAt();
                _guard.BeginReach();
            }

            if (_input.PunchReleasedThisFrame)
            {
                _punch.Release(_motion);
            }

            if (_punch.Tick(_motion, Time.time >= _readyAt))
            {
                _hitPoint = null;
                var charge = _motion.Release(settings);
                if (charge >= 0f)
                {
                    PunchReleased?.Invoke(charge);
                }
            }
        }

        /// <summary>E'ye basınca elin değeceği yer: bakılan nokta; erişimde bir şey yoksa <c>null</c>.</summary>
        private Vector3? LookedAt()
        {
            var self = _grabber != null ? _grabber.transform : transform.root;
            return PlayerRaycast.TryHit(transform.position, transform.forward, _config.InteractRange, _config.InteractLayers,
                QueryTriggerInteraction.Collide, self, out var hit)
                ? hit.point
                : (Vector3?)null;
        }

        private void LateUpdate()
        {
            var settings = _config.Fists;
            var held = _grabber != null ? _grabber.Held : null;
            var free = !_motion.IsCharging && !_motion.IsLunging && !_motion.IsShoving;
            _toolGrip = default;
            _holdsTool = Tool != null && Tool.TryHoldOwn(transform, free, out _toolGrip);
            Place(_right, held, settings);
            Place(_left, held, settings);
            TrackWalk();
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

        private void Place(Arm arm, GrabbableBody held, in FistSettings settings)
        {
            if (arm.Fist == null)
            {
                return;
            }

            var low = Lowered(arm);
            var free = FreeHand(arm, settings, low, out var stretch);
            var grips = GripHand(arm, held);
            arm.Hold = Mathf.MoveTowards(arm.Hold, grips ? 1f : 0f, Time.deltaTime / Mathf.Max(0.01f, _config.Hold.PullSeconds));
            var weight = Mathf.SmoothStep(0f, 1f, arm.Hold);
            arm.Fist.localPosition = Vector3.Lerp(free.position, arm.Grip.position, weight);
            arm.Fist.localRotation = Quaternion.Slerp(free.rotation, arm.Grip.rotation, weight);
            arm.Fist.localScale = new Vector3(1f, 1f, Mathf.Lerp(stretch, 1f, weight));
            var reaching = arm.Right && _guard.IsReaching;
            var cup = arm.Right && CarriesItem && !grips;
            var letsGo = _guard.Weight <= 0f && (arm.Hold > 0f || arm.Carry > 0f); // Bırakan el açık iner, yumruk olmaz.
            if (low >= 1f && !grips && arm.Hold <= 0f)
            {
                arm.Show(HandShape.None);
                return;
            }

            arm.Show(cup ? HandShape.Cup : grips || reaching || _motion.IsShoving || letsGo ? HandShape.Open : HandShape.Fist);
        }

        /// <summary>Bu el tutulan eşyayı ya da aleti tutuyorsa bileğin yeri: avuç, çizilen yerindeki tutma noktasında.</summary>
        private bool GripHand(Arm arm, GrabbableBody held)
        {
            HandGrip world;
            if (held != null && HoldRules.TryGetGrip(held.Shape, arm.Right, _config.Hold, out var grip))
            {
                world = grip.At(held.ShownPose);
            }
            else if (held == null && arm.Right && _holdsTool)
            {
                world = _toolGrip;
            }
            else
            {
                return false;
            }

            var local = new HandGrip(transform.InverseTransformPoint(world.Point), transform.InverseTransformDirection(world.Thumb));
            arm.Grip = HoldRules.Wrist(local, arm.Right, Mirror(_config.Shoulder, arm.Side), _config.Palm);
            return true;
        }

        /// <summary>Elin ekranın altına inme payı; 1 = görünmez.</summary>
        private float Lowered(Arm arm) =>
            FistGuard.Lowered(Mathf.SmoothStep(0f, 1f, _guard.Weight), arm.Right ? _guard.Reach : 0f, Mathf.SmoothStep(0f, 1f, arm.Carry));

        /// <summary>Boş el: gard, yürüme, yumruk, itme, E'de uzanma.</summary>
        private Pose FreeHand(Arm arm, in FistSettings settings, float low, out float stretch)
        {
            var side = arm.Side;
            var rest = arm.Rest;
            var shoulder = Mirror(_config.Shoulder, side);
            var out01 = _motion.Extension(arm.Right, settings);
            var reach = arm.Right ? _guard.Reach : 0f;
            var position = rest.position + Sway(arm.Right) + Mirror(_config.HandLowOffset, side) * low;
            if (_motion.IsCharging)
            {
                position += Vector3.forward * _motion.ForwardOffset(arm.Right, settings);
                if (arm.Right == _motion.RightActive)
                {
                    var shake = _motion.Charge01 * _config.ChargeShake;
                    position += new Vector3(Mathf.Sin(Time.time * 71f), Mathf.Sin(Time.time * 59f), 0f) * shake;
                }
            }

            stretch = 1f;
            var turn = 0f;
            var end = default(ArmReach);
            var tip = _motion.IsShoving || reach > 0f ? _config.Fingertips : _config.Knuckles;
            var touch = 0f;
            if (out01 > 0f)
            {
                end = _motion.IsShoving ? ShoveEnd(arm, shoulder) : PunchEnd(arm, shoulder, settings);
                position = Vector3.Lerp(position, end.Wrist, out01);
                stretch = Mathf.Lerp(1f, end.Stretch, out01);
                turn = _motion.IsShoving ? 0f : out01;
                touch = out01;
            }

            if (reach > 0f)
            {
                if (_touchPoint.HasValue)
                {
                    end = Toward(transform.InverseTransformPoint(_touchPoint.Value), shoulder, tip.z, 0f, arm);
                    position = Vector3.Lerp(position, end.Wrist, reach);
                    stretch = Mathf.Lerp(stretch, end.Stretch, reach);
                    touch = reach;
                }
                else
                {
                    position += Mirror(_config.ReachOffset, side) * reach;
                }
            }

            // Kol omuzdan (ekranın alt köşesinden) uzanır.
            var aim = Quaternion.FromToRotation(rest.position - shoulder, position - shoulder);
            var rotation = Quaternion.Slerp(Quaternion.identity, aim, Mathf.Max(out01, reach)) * rest.rotation
                * Quaternion.Euler(_config.HandLowTilt * low, 0f, _config.PunchRoll * side * turn);
            if (touch > 0f)
            {
                position += (end.WristFor(shoulder, rotation, Mirror(tip, side)) - end.Wrist) * touch;
            }

            return new Pose(position, rotation);
        }

        /// <summary>Yumruğun en ileri yeri: hedef varsa ona değer; yoksa ekranın ortasına kıvrılarak öne.</summary>
        private ArmReach PunchEnd(Arm arm, Vector3 shoulder, in FistSettings settings)
        {
            var tip = _config.Knuckles.z;
            if (_hitPoint.HasValue)
            {
                return Toward(transform.InverseTransformPoint(_hitPoint.Value), shoulder, tip, _config.PunchStretch, arm);
            }

            var rest = arm.Rest.position;
            var wrist = rest + new Vector3(-rest.x * _config.PunchInward, _config.PunchRise, _motion.LungeLength(settings));
            var ahead = wrist + (wrist - shoulder).normalized * (tip * (1f + _config.PunchStretch));
            return Toward(ahead, shoulder, tip, _config.PunchStretch, arm);
        }

        /// <summary>İtmede elin en ileri yeri: iki avuç hedefin iki yanında.</summary>
        private ArmReach ShoveEnd(Arm arm, Vector3 shoulder)
        {
            var tip = _config.Fingertips.z;
            var spread = Vector3.right * (arm.Side * _config.ShoveSpread * 0.5f);
            var target = _hitPoint.HasValue
                ? transform.InverseTransformPoint(_hitPoint.Value) + spread
                : new Vector3(spread.x, arm.Rest.position.y + _config.PunchRise, arm.Rest.position.z + _config.ShoveDistance + tip);
            return Toward(target, shoulder, tip, 0f, arm);
        }

        private ArmReach Toward(Vector3 target, Vector3 shoulder, float tip, float stretch, Arm arm) =>
            ArmReach.Toward(shoulder, target, tip, _config.ArmLength, stretch, Vector3.Distance(arm.Rest.position, shoulder), _config.HandReach);

        private static Vector3 Mirror(Vector3 offset, float side) => new Vector3(offset.x * side, offset.y, offset.z);

        private enum HandShape
        {
            None,
            Fist,
            Open,
            Cup
        }

        /// <summary>Ekrandaki bir el: dinlenme yeri, tuttuğu yer ve modelleri (yumruk, tutan el, bardak tutan el).</summary>
        private sealed class Arm
        {
            public readonly Transform Fist;
            public readonly bool Right;
            public readonly Pose Rest;
            private readonly GameObject _closed;
            private readonly GameObject _open;
            private readonly GameObject _cup;
            private HandShape? _shown;

            /// <summary>Tutma payı: 0 = boş, 1 = eşyada.</summary>
            public float Hold;

            /// <summary>Küçük eşya (içki) taşıma payı: 0 = yok, 1 = elinde.</summary>
            public float Carry;

            /// <summary>Eşyadaki bileğin (son) yeri; bırakınca el oradan döner.</summary>
            public Pose Grip;

            public Arm(Transform fist, bool right, GameObject closed, GameObject open, GameObject cup)
            {
                Fist = fist;
                Right = right;
                Rest = fist != null ? new Pose(fist.localPosition, fist.localRotation) : Pose.identity;
                Grip = Rest;
                _closed = closed;
                _open = open;
                _cup = cup;
                Show(HandShape.None);
            }

            public float Side => Right ? 1f : -1f;

            /// <summary>İşi olmayan el görünmez; vuran elde yumruk; tutan, iten, uzanan elde açık model; içki taşırken bardak tutan el.</summary>
            public void Show(HandShape shape)
            {
                if (_shown == shape)
                {
                    return;
                }

                _shown = shape;
                if (_closed != null)
                {
                    _closed.SetActive(shape == HandShape.Fist);
                }

                if (_open != null)
                {
                    _open.SetActive(shape == HandShape.Open);
                }

                if (_cup != null)
                {
                    _cup.SetActive(shape == HandShape.Cup);
                }
            }
        }
    }
}
