using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Characters
{
    /// <summary>
    /// Bir NPC'ye ya da oyuncuya karakter modeli giydirir. Oyun mantığına karışmaz: eski greybox parçalarını (Pelvis, Chest,
    /// ArmL…) izler. Yürürken animasyon oynar; parçalar oturma, eğilme ya da yere serilme pozuna geçince model onlara uyar.
    /// Her makine kendi oynatır, ağdan ek bilgi gitmez.
    /// </summary>
    public sealed class CharacterView : MonoBehaviour
    {
        /// <summary>Bir kerelik hareketler (animator tetik adları).</summary>
        public static class Actions
        {
            public const string Hit = "Hit";
            public const string PunchL = "PunchL";
            public const string PunchR = "PunchR";
            public const string Interact = "Interact";
            public const string Wave = "Wave";
        }

        private static readonly int SpeedId = Animator.StringToHash("Speed");
        private static readonly int RateId = Animator.StringToHash("Rate");

        private const float MaxSpeed = 12f;
        private const float RagdollBlendIn = 0.08f;

        [SerializeField] private CharacterSet _set;

        [Tooltip("Baştan giyilecek görünüş; boşsa kod verir.")]
        [SerializeField] private string _lookId = string.Empty;

        [Tooltip("Modelin altına konacağı nesne; boşsa bu nesne.")]
        [SerializeField] private Transform _anchor;

        [Tooltip("Model gelince gizlenen greybox parçalar.")]
        [SerializeField] private Renderer[] _greybox = new Renderer[0];

        [Tooltip("Modelin aşağı kayması (m): nesnenin kökü zeminden biraz yukarıda durur, ayaklar yere bassın.")]
        [SerializeField, Min(0f)] private float _groundOffset;

        private readonly List<Link> _links = new List<Link>();
        private CharacterVisual _visual;
        private CharacterSet.Look _look;
        private Color _tint = Color.white;
        private bool _shadowsOnly;
        private Vector3 _lastPosition;
        private float _speed;
        private float _phase;

        private Transform _pelvis;
        private Transform _thigh;
        private Transform _arm;
        private Rigidbody _limbBody;
        private Vector3 _pelvisRest;
        private Quaternion _thighRest;
        private Quaternion _armRest;

        private Transform _body;
        private Transform _abdomen;
        private Transform _head;
        private Limb _armL;
        private Limb _armR;
        private Limb _legL;
        private Limb _legR;
        private Vector3 _bodyHeld;
        private Vector3 _bodyFromPelvis;
        private Pose? _pelvisShown;
        private float _ragdollWeight;
        private float _drop;
        private float _lean;
        private float _sit;
        private float? _seatHip;
        private bool _kneesUp;
        private float _reach;
        private Hand _handL;
        private Hand _handR;
        private bool _acting;
        private readonly ReachMotion _strike = new ReachMotion();
        private readonly ReachMotion _touch = new ReachMotion();
        private bool _strikeLeft;
        private bool _strikeRight;
        private Vector3? _strikeTarget;
        private bool _windUpLeft;
        private float _windUpSeconds;
        private Vector3 _touchPoint;
        private bool _handlingOn;
        private bool _handlingLeft;
        private bool _handlingRight;
        private float _holdL;
        private float _holdR;
        private SeatActing _handlingTarget;
        private SeatActing _handlingNow;
        private bool _crouching;
        private float _squat;
        private bool _lying;
        private float _lie;
        private float _hips;
        private Quaternion _visualRest = Quaternion.identity;
        private float _armLength;
        private bool _gesturing;
        private float _gesture;
        private SeatActing _actingTarget;
        private SeatActing _actingNow;
        private Face _face;
        private LifeRhythm _rhythm;
        private bool _speaking;
        private float _mouthOpen;
        private Vector2 _gazeWant;
        private bool _exactRight;
        private float _exact;
        private Transform _mouth;
        private Vector3? _lookAt;
        private Vector2 _gaze;

        public CharacterSet Set => _set;

        public string LookId => _look != null ? _look.Id : string.Empty;

        /// <summary>Bu görünüş masada yemek yer mi (obur misafir).</summary>
        public bool Eats => _look != null && _look.Eats;

        public CharacterVisual Visual => _visual;

        /// <summary>Modelin izlediği yatay hız (m/sn).</summary>
        public float Speed => _speed;

        /// <summary>Oturuyor mu (0-1, yumuşatılmış).</summary>
        public float SitWeight => _sit;

        /// <summary>Yerde mi (ragdoll ya da sırtüstü). Elindekiler düşer.</summary>
        public bool IsDown { get; private set; }

        /// <summary>Kökün zeminden yüksekliği (m).</summary>
        public float GroundOffset => _groundOffset;

        /// <summary>Bu karenin pozu bitti (IK ve ragdoll sonrası): elden sarkan, ayağa giyilen şeyler şimdi yerleşir.</summary>
        public event Action Posed;

        /// <summary><see cref="Strike"/> çağrıldıktan kaç sn sonra el hedefe değer.</summary>
        public float StrikeReachSeconds => _set != null ? _set.StrikeSeconds * ReachMotion.Arrives : 0f;

        /// <summary><see cref="Touch"/>'ta elin noktaya varma süresi (sn).</summary>
        public float TouchReachSeconds => _set != null ? _set.TouchSeconds * ReachMotion.Arrives : 0f;

        /// <summary>Başın kişiye göre yeri (son kare); masadaki hareketler ona göre kurulur.</summary>
        public Vector3 HeadLocal { get; private set; } = new Vector3(0f, 1.1f, 0.05f);

        /// <summary>Dudakların kişiye göre yeri (son kare): bardak ve lokma buraya gelir.</summary>
        public Vector3 MouthLocal { get; private set; } = new Vector3(0f, 1.12f, 0.15f);

        /// <summary>Yiyenin elindekinden kalan pay (0-1).</summary>
        public float FoodLeft { get; private set; } = 1f;

        /// <summary>Yiyenin sol elindeki yiyeceğin pozu (köken alt ucu, y boyunca).</summary>
        public bool TryGetFood(out Pose food)
        {
            food = default;
            if (!TryGetHand(true, out var wrist, out var hand))
            {
                return false;
            }

            food = GlassGrip.Glass(wrist, hand, _set.Food, true);
            return true;
        }

        /// <summary>Otururken üst gövdenin hedef duruşu; geçişi görünüş yumuşatır. <c>null</c> = eller masada.</summary>
        /// <param name="exactRight">Sağ el bir şeye dokunuyor (bardak): yumuşatma ve gezinme olmadan tam yerine gider.</param>
        public void SetActing(SeatActing? acting, bool exactRight = false)
        {
            _exactRight = exactRight && acting.HasValue;
            if (acting.HasValue && !_acting)
            {
                _actingNow = acting.Value;
            }

            _acting = acting.HasValue;
            _actingTarget = acting ?? _actingTarget;
        }

        /// <summary>Ayaktayken el hareketi (konuşma); <c>null</c> = animasyondaki kollar.</summary>
        public void SetGesture(SeatActing? gesture)
        {
            if (gesture.HasValue)
            {
                if (_gesture <= 0f)
                {
                    _actingNow = gesture.Value;
                }

                _actingTarget = gesture.Value;
            }

            _gesturing = gesture.HasValue;
        }

        /// <summary>
        /// Eller bir şeyde: taşıma, itme, makinede çalışma. Konuşma ve masa hareketinden önce gelir; tutmayan kol animasyonda kalır.
        /// </summary>
        public void SetHandling(SeatActing pose, bool left = true, bool right = true)
        {
            // Boştaki el eski duruşundan değil, doğrudan yeni yerine gider.
            _handlingNow.Left = _holdL <= 0f ? pose.Left : _handlingNow.Left;
            _handlingNow.Right = _holdR <= 0f ? pose.Right : _handlingNow.Right;
            if (_holdL <= 0f && _holdR <= 0f)
            {
                _handlingNow.Lean = pose.Lean;
                _handlingNow.Nod = pose.Nod;
            }

            _handlingOn = true;
            _handlingTarget = pose;
            _handlingLeft = left;
            _handlingRight = right;
        }

        /// <summary>Eller bırakır.</summary>
        public void ClearHandling() => _handlingOn = false;

        /// <summary>
        /// Yumruk (tek el) ya da itme (iki el): el hedefe değer, kol yetmezse gövde atılır. Hedef yoksa önüne (<c>null</c>).
        /// </summary>
        public void Strike(bool left, bool right, Vector3? target)
        {
            if (_set == null)
            {
                return;
            }

            EndWindUp();
            _strikeLeft = left;
            _strikeRight = right;
            _strikeTarget = target;
            _strike.Begin(_set.StrikeSeconds);
            if (left != right)
            {
                Play(left ? Actions.PunchL : Actions.PunchR);
            }
        }

        /// <summary>
        /// Yumruk kurar: vuracak el geri çekilir, öbürü yüzü korur. <see cref="Strike"/> gelince ya da süre dolunca biter
        /// (vuruş yarıda kalırsa kollar havada kalmasın).
        /// </summary>
        public void WindUp(bool left, float seconds)
        {
            _windUpLeft = left;
            _windUpSeconds = seconds;
        }

        private void TickWindUp(float dt)
        {
            if (_windUpSeconds <= 0f)
            {
                return;
            }

            if (_windUpSeconds <= dt || !TryGetShoulder(false, out var shoulder))
            {
                EndWindUp();
                return;
            }

            _windUpSeconds -= dt;
            SetHandling(CarryPoses.WindUp(_windUpLeft, shoulder, _set.CockedFist, _set.GuardFist, _set.WindUpLean));
        }

        private void EndWindUp()
        {
            if (_windUpSeconds > 0f)
            {
                _windUpSeconds = 0f;
                ClearHandling();
            }
        }

        /// <summary>Sağ el bir noktaya (düğme, kapak) uzanıp döner.</summary>
        public void Touch(Vector3 point)
        {
            if (_set != null)
            {
                _touchPoint = point;
                _touch.Begin(_set.TouchSeconds);
            }
        }

        /// <summary>
        /// Yerdeki kişi taşınırken pelvisin bu karede görüneceği yer: beden fizikteki pozuyla, ama taşıyanın elinde çizilir.
        /// <c>null</c> = fizikteki yerinde.
        /// </summary>
        public void ShowPelvisAt(Pose? pelvis) => _pelvisShown = pelvis;

        /// <summary>Eğilme (parçaları olmayan karakterde: oyuncu).</summary>
        public void SetCrouching(bool crouching) => _crouching = crouching;

        /// <summary>
        /// Çömelme: kalça bu kadar (m) iner, dizler kırılır, ayaklar yerinde kalır (yere koli bırakırken, makinenin kapağında).
        /// Öne eğilme el duruşundan gelir (<see cref="SeatActing.Lean"/>).
        /// </summary>
        public void SetSquat(float drop) => _squat = Mathf.Max(0f, drop);

        /// <summary>Sırtüstü yere serilir / kalkar (parçaları olmayan karakterde: oyuncu; NPC ragdoll olur).</summary>
        public void SetLying(bool lying) => _lying = lying;

        /// <summary>
        /// Otururken kalçanın yerden yüksekliği (m); <c>null</c> = sandalye. <paramref name="kneesUp"/>: yerde oturur, dizler
        /// yukarıda, tabanlar yerde.
        /// </summary>
        public void SetSeatHip(float? hip, bool kneesUp = false)
        {
            _seatHip = hip;
            _kneesUp = kneesUp;
        }

        /// <summary>Omzun kişiye göre yeri; model yoksa <c>false</c>.</summary>
        public bool TryGetShoulder(bool left, out Vector3 local)
        {
            var arm = left ? _armL : _armR;
            local = arm != null ? transform.InverseTransformPoint(arm.Upper.position) : default;
            return arm != null;
        }

        /// <summary>Konuşuyor: ağzı oynar.</summary>
        public void SetSpeaking(bool speaking) => _speaking = speaking;

        /// <summary>Bakılan nokta (dünya); <c>null</c> = önüne.</summary>
        public void LookAt(Vector3? point) => _lookAt = point;

        /// <summary>Elin dünyadaki yeri ve dönüşü (z parmaklar, y avuç içi); model yoksa <c>false</c>.</summary>
        public bool TryGetHand(bool left, out Vector3 wrist, out Quaternion rotation)
        {
            var hand = left ? _handL : _handR;
            wrist = hand != null ? hand.Wrist.position : default;
            rotation = hand != null ? hand.Rotation : Quaternion.identity;
            return hand != null;
        }

        /// <summary>Kurulum scripti bağlar.</summary>
        public void Configure(CharacterSet set, string lookId, Transform anchor, Renderer[] greybox)
        {
            _set = set;
            _lookId = lookId ?? string.Empty;
            _anchor = anchor;
            _greybox = greybox ?? new Renderer[0];
        }

        /// <summary>Kurulum scripti bağlar: kökün zeminden yüksekliği.</summary>
        public void SetGroundOffset(float offset) => _groundOffset = offset;

        private void Awake()
        {
            _phase = Mathf.Repeat(GetInstanceID() * 0.137f, 10f);
            FindProxies();
            if (!string.IsNullOrEmpty(_lookId))
            {
                SetLook(_lookId);
            }
        }

        /// <summary>
        /// Görünüşü değiştirir: id ya da renk çeşidiyle anahtar (<see cref="CharacterSet.Key"/>). Bilinmeyen id'de greybox kalır.
        /// </summary>
        public void SetLook(string key)
        {
            if (_set == null)
            {
                return;
            }

            if (_look != null && _look.Id == CharacterSet.IdOf(key))
            {
                _visual.SetVariant(CharacterSet.VariantOf(key));
                return;
            }

            var look = _set.Find(key);
            if (look == null || look.Prefab == null)
            {
                return;
            }

            if (_visual != null)
            {
                Destroy(_visual.gameObject);
            }

            _look = look;
            _visual = Instantiate(look.Prefab, _anchor != null ? _anchor : transform, false);
            _visual.name = "Character";
            _visualRest = _visual.transform.localRotation;
            _visual.SetVariant(CharacterSet.VariantOf(key));
            _visual.SetTint(_tint);
            _visual.SetShadowsOnly(_shadowsOnly);
            foreach (var r in _greybox)
            {
                if (r != null)
                {
                    r.enabled = false;
                }
            }

            FindBones();
            _lastPosition = transform.position;
        }

        public void SetTint(Color color)
        {
            _tint = color;
            if (_visual != null)
            {
                _visual.SetTint(color);
            }
        }

        public void SetShadowsOnly(bool shadowsOnly)
        {
            _shadowsOnly = shadowsOnly;
            if (_visual != null)
            {
                _visual.SetShadowsOnly(shadowsOnly);
            }
        }

        /// <summary>Bir kerelik hareket (<see cref="Actions"/>).</summary>
        public void Play(string action)
        {
            if (_visual != null && _visual.Animator != null && _visual.Animator.isActiveAndEnabled)
            {
                _visual.Animator.SetTrigger(action);
            }
        }

        private void Update()
        {
            // Animator yazmadan önce: değiştirdiğimiz kemikler dinlenme pozuna döner ki kaydırmalar birikmesin.
            foreach (var link in _links)
            {
                link.Bone.localPosition = link.LocalPosition;
                link.Bone.localRotation = link.LocalRotation;
            }
        }

        private void LateUpdate()
        {
            var dt = Time.deltaTime;
            if (_visual == null || dt <= 0f)
            {
                return;
            }

            TrackSpeed(dt);
            if (_body == null)
            {
                return;
            }

            // Greybox parçaları olmayan karakter (yaşlı adam) yalnızca ayakta durur: bakar ve konuşur.
            var ragdoll = _pelvis != null && _limbBody != null && !_limbBody.isKinematic;
            IsDown = ragdoll || _lying;
            _ragdollWeight = Mathf.MoveTowards(_ragdollWeight, ragdoll ? 1f : 0f, dt / (ragdoll ? RagdollBlendIn : _set.GetUpSeconds));
            if (_pelvis != null)
            {
                TrackPose(ragdoll, dt);
            }
            else
            {
                var ease = LimbMath.Ease(_set.PoseEase, dt);
                var crouching = _crouching && !_lying;
                _drop = Mathf.Lerp(_drop, crouching ? _set.CrouchDrop : _squat, ease);
                _lean = Mathf.Lerp(_lean, crouching ? _set.CrouchLean : 0f, ease);
                _lie = Mathf.MoveTowards(_lie, _lying ? 1f : 0f, dt / (_lying ? _set.FallSeconds : _set.GetUpSeconds));
            }

            TickWindUp(dt);
            StepOut(ragdoll, dt);
            ApplyPose(dt);
            TickLife(dt);
            ApplyStance();
            ApplyLying();
            _gesture = Mathf.MoveTowards(_gesture, _gesturing && !ragdoll && _sit < 0.05f ? 1f : 0f, dt * _set.GestureEase);
            _holdL = Mathf.MoveTowards(_holdL, _handlingOn && _handlingLeft && !ragdoll ? 1f : 0f, dt * _set.HandlingEase);
            _holdR = Mathf.MoveTowards(_holdR, _handlingOn && _handlingRight && !ragdoll ? 1f : 0f, dt * _set.HandlingEase);
            ApplyHabit();
            ApplyHands(dt);
            ApplyReach();
            ApplyGaze(ragdoll, dt);
            ApplyFace(dt);
            HeadLocal = transform.InverseTransformPoint(_head.position);
            MouthLocal = _mouth != null ? transform.InverseTransformPoint(_mouth.position) : HeadLocal + new Vector3(0f, 0.05f, 0.1f);
            ApplyRagdoll(ragdoll);
            Posed?.Invoke();
        }

        /// <summary>Model zemine basar; vururken kol yetmiyorsa hedefe atılıp döner.</summary>
        private void StepOut(bool ragdoll, float dt)
        {
            _strike.Tick(dt);
            _touch.Tick(dt);
            var place = _visual.transform.parent.position - transform.up * _groundOffset;
            if (_pelvis == null)
            {
                // Sırtüstü yatan kalçasının üstüne devrilir: kök, ayaktaki yerinin altında kalır.
                var tilt = 90f * Mathf.SmoothStep(0f, 1f, _lie);
                var turn = Quaternion.AngleAxis(-tilt, transform.right);
                place += transform.up * LimbMath.FallingHips(_hips, _set.LieHeight, tilt) - turn * (transform.up * _hips);
                _visual.transform.rotation = turn * _visual.transform.parent.rotation * _visualRest;
            }

            _visual.transform.position = place;
            if (ragdoll || _lie > 0f)
            {
                return;
            }

            var arm = _armLength * _set.ArmStretch;
            if (_strike.Active && _strikeTarget.HasValue)
            {
                var shoulder = (_armL.Upper.position + _armR.Upper.position) * 0.5f;
                place += ReachMotion.Lunge(shoulder, _strikeTarget.Value, arm + CarryPoses.Knuckles, _set.StrikeLunge) * _strike.Weight;
            }
            else if (_touch.Active)
            {
                place += ReachMotion.Lunge(_armR.Upper.position, _touchPoint, arm + CarryPoses.Fingertips, _set.TouchLunge) * _touch.Weight;
            }

            _visual.transform.position = place;
        }

        private void TrackSpeed(float dt)
        {
            var step = transform.position - _lastPosition;
            _lastPosition = transform.position;
            step.y = 0f;
            var speed = step.magnitude / dt * (1f - _sit); // Sandalyesine kayan yürümez.
            _speed = Mathf.Lerp(_speed, speed > MaxSpeed ? 0f : speed, LimbMath.Ease(_set.SpeedEase, dt));
            var animator = _visual.Animator;
            if (animator == null)
            {
                return;
            }

            // Kliplerin arası: yürüyüşten yavaşta klip yavaşlar, koşudan hızlıda hızlanır; arada karışım zaten doğru hızdadır.
            var rate = _speed < 0.05f ? 1f
                : _speed < _set.WalkClipSpeed ? Mathf.Max(0.6f, _speed / _set.WalkClipSpeed)
                : Mathf.Max(1f, _speed / _set.RunClipSpeed);
            animator.SetFloat(SpeedId, _speed);
            animator.SetFloat(RateId, rate);
        }

        private void TrackPose(bool ragdoll, float dt)
        {
            var ease = LimbMath.Ease(_set.PoseEase, dt);
            var drop = 0f;
            var lean = 0f;
            var sit = 0f;
            var reach = 0f;
            if (!ragdoll)
            {
                drop = Mathf.Max(0f, _pelvisRest.y - _pelvis.localPosition.y) + _squat;
                lean = LimbMath.Signed(_pelvis.localEulerAngles.x);
                sit = _thigh != null ? Mathf.Clamp01(Quaternion.Angle(_thighRest, _thigh.localRotation) / 85f) : 0f;
                reach = _arm != null && Quaternion.Angle(_armRest, _arm.localRotation) > 20f ? 1f : 0f;
            }

            _drop = Mathf.Lerp(_drop, drop, ease);
            _lean = Mathf.Lerp(_lean, lean, ease);
            _sit = Mathf.Lerp(_sit, sit, ease);
            _reach = Mathf.Lerp(_reach, reach, ease);
        }

        private void ApplyPose(float dt)
        {
            if (_drop < 0.005f && Mathf.Abs(_lean) < 0.5f && _sit < 0.01f)
            {
                return;
            }

            var right = transform.right;
            var forward = transform.forward;
            var footL = _legL.EndPosition;
            var footR = _legR.EndPosition;
            _body.position += Vector3.down * _drop;
            if (Mathf.Abs(_lean) > 0.5f)
            {
                _abdomen.rotation = Quaternion.AngleAxis(_lean, right) * _abdomen.rotation;
            }

            if (_sit > 0.01f && _kneesUp)
            {
                var hips = Mathf.Min(_legL.Upper.position.y, _legR.Upper.position.y) - transform.position.y;
                _body.position += Vector3.down * (Mathf.Max(0f, hips - (_seatHip ?? 0f)) * _sit);
                var ahead = forward * (_set.FloorFeet.y * _sit);
                var pole = forward + transform.up * 2f;
                _legL.Reach(footL + ahead - right * (_set.FloorFeet.x * _sit), pole, 1f);
                _legR.Reach(footR + ahead + right * (_set.FloorFeet.x * _sit), pole, 1f);
            }
            else if (_sit > 0.01f)
            {
                _legL.Swing(-85f * _sit, right);
                _legR.Swing(-85f * _sit, right);
                // Ayak tabanı yerde: kalça, dizin altındaki boy kadar yüksekte durur. Bacağı kısa olanın ayağı minderden sallanır.
                var gap = Mathf.Min(_legL.EndPosition.y - footL.y, _legR.EndPosition.y - footR.y) - _set.SeatLift;
                var hip = Mathf.Min(_legL.Upper.position.y, _legR.Upper.position.y) - transform.position.y;
                var settle = Vector3.down * (LimbMath.SeatDrop(gap, hip, _seatHip ?? _set.SeatedHip) * _sit);
                _body.position += settle;
                _legL.Shift(settle);
                _legR.Shift(settle);
            }
            else
            {
                _legL.Reach(footL, forward, 1f);
                _legR.Reach(footR, forward, 1f);
            }

        }

        // Ayakta, yere serili değil, oturmuyor (0-1).
        private float Standing => (1f - Mathf.Clamp01(_sit * 4f)) * (1f - _ragdollWeight) * (1f - Mathf.Clamp01(_lie * 4f));

        private void TickLife(float dt)
        {
            var standing = Standing > 0.95f && !_crouching && _drop < 0.02f;
            var busy = _holdL > 0f || _holdR > 0f || _gesture > 0f || _handlingOn || _gesturing || _strike.Active || _touch.Active || _windUpSeconds > 0f;
            _rhythm.Tick(dt, _look.Manner, standing && _speed < 0.12f, standing && !busy);
        }

        /// <summary>Kişinin duruşu: eğimi, nefesi, ağırlığını verdiği bacak.</summary>
        private void ApplyStance()
        {
            var weight = 1f - _ragdollWeight;
            if (weight <= 0f || _lie > 0f)
            {
                return;
            }

            var right = transform.right;
            var manner = _look.Manner;
            var breath = Mathf.Sin((Time.time + _phase) * _set.BreathSpeed) * _set.BreathDegrees * 0.5f * Standing;
            var shift = _rhythm.Weight * Standing;
            _abdomen.rotation = Quaternion.AngleAxis(shift * manner.Sway * 90f, transform.forward) * Quaternion.AngleAxis(manner.Lean * weight + breath, right) * _abdomen.rotation;
            _head.rotation = Quaternion.AngleAxis(-shift * manner.Sway * 60f, transform.forward) * Quaternion.AngleAxis(-manner.HeadUp * weight - breath, right) * _head.rotation;
            if (Mathf.Abs(shift) * manner.Sway < 0.001f)
            {
                return;
            }

            // Kalça bir bacağın üstüne kayar, ayaklar yerinde kalır.
            var footL = _legL.EndPosition;
            var footR = _legR.EndPosition;
            _body.position += right * (shift * manner.Sway) - transform.up * (Mathf.Abs(shift) * manner.Sway * 0.18f);
            _legL.Reach(footL, transform.forward, 1f);
            _legR.Reach(footR, transform.forward, 1f);
        }

        /// <summary>Kravat düzeltme, gözlük itme, etrafa bakma…</summary>
        private void ApplyHabit()
        {
            var weight = Mathf.SmoothStep(0f, 1f, _rhythm.HabitWeight);
            if (weight < 0.01f || !TryGetShoulder(false, out var shoulder))
            {
                return;
            }

            var pose = HabitPoses.Pose(_look.Manner.Habit, _rhythm.HabitPhase, MouthLocal, shoulder, _look.Manner.Depth, out var left, out var right);
            var side = transform.right;
            _abdomen.rotation = Quaternion.AngleAxis(pose.Lean * weight, side) * _abdomen.rotation;
            _head.rotation = Quaternion.AngleAxis(pose.Turn * weight, transform.up) * Quaternion.AngleAxis(pose.Nod * weight, side) * _head.rotation;
            if (left)
            {
                PlaceArm(_armL, _handL, -1f, pose.Left, weight, 1f);
            }

            if (right)
            {
                PlaceArm(_armR, _handR, 1f, pose.Right, weight, 1f);
            }
        }

        /// <summary>Göz kapağı, gözler ve çene; hareketler başın kendi yönüne göre.</summary>
        private void ApplyFace(float dt)
        {
            if (_face == null)
            {
                return;
            }

            var bite = _look.Eats && _reach > 0.01f ? LimbMath.Bite(Time.time + _phase, _set.BitePeriod, _set.BiteShare) : 0f;
            var jaw = _set.JawDegrees;
            var open = _exactRight ? jaw.z * 0.35f * _exact : 0f;
            if (_speaking)
            {
                // Heceler: iki farklı hızın çarpımı tekdüze durmaz.
                var time = Time.time + _phase;
                open = jaw.x * Mathf.Abs(Mathf.Sin(time * 9.3f) * Mathf.Sin(time * 3.1f + 1f));
            }
            else if (_look.Eats && _reach > 0.5f)
            {
                open = Mathf.Lerp(jaw.y * (0.5f + 0.5f * Mathf.Sin((Time.time + _phase) * _set.ChewSpeed)), jaw.z, bite);
            }

            _mouthOpen = Mathf.Lerp(_mouthOpen, open, LimbMath.Ease(18f, dt));
            // Gözler baştan önce döner; baş yetişince ortaya gelir.
            var lead = _lookAt.HasValue ? _gazeWant - _gaze : Vector2.zero;
            _face.Apply(IsDown ? 1f : _rhythm.Lids, _rhythm.Glance * (_lookAt.HasValue ? 0.3f : 1f) + lead * 0.6f, _mouthOpen);
        }

        /// <summary>Yerde kütük gibi durmaz: kollar yana açılır, bir diz kırılır.</summary>
        private void ApplyLying()
        {
            if (_lie <= 0f)
            {
                return;
            }

            var weight = Mathf.SmoothStep(0f, 1f, _lie);
            var up = transform.up;
            _armL.Upper.rotation = Quaternion.AngleAxis(-_set.LieArms * weight, up) * _armL.Upper.rotation;
            _armR.Upper.rotation = Quaternion.AngleAxis(_set.LieArms * weight, up) * _armR.Upper.rotation;
            _legR.Reach(_legR.EndPosition - transform.forward * _set.LieKnee, up, weight);
        }

        /// <summary>Kollar, eller ve üst gövde: masada oyun, ayakta konuşma ya da bir şey taşıma.</summary>
        private void ApplyHands(float dt)
        {
            var weight = Mathf.Max(_reach, Mathf.SmoothStep(0f, 1f, _gesture));
            var holdL = Mathf.SmoothStep(0f, 1f, _holdL);
            var holdR = Mathf.SmoothStep(0f, 1f, _holdR);
            var hold = Mathf.Max(holdL, holdR);
            if (weight < 0.01f && hold < 0.01f)
            {
                return;
            }

            var pose = default(SeatActing);
            var nod = 0f;
            var lean = 0f;
            if (weight >= 0.01f)
            {
                pose = Act(dt, out nod);
                lean = (pose.Lean + Mathf.Sin((Time.time + _phase) * _set.BreathSpeed) * _set.BreathDegrees) * weight;
            }

            _handlingNow = SeatActing.Lerp(_handlingNow, _handlingTarget, LimbMath.Ease(_set.HandlingFollow, dt));
            lean += _handlingNow.Lean * hold;
            var right = transform.right;
            _abdomen.rotation = Quaternion.AngleAxis(lean, right) * _abdomen.rotation;
            _head.rotation = Quaternion.AngleAxis(pose.Turn * weight, transform.up)
                * Quaternion.AngleAxis(nod * weight + _handlingNow.Nod * hold, right) * _head.rotation;
            PlaceArm(_armL, _handL, -1f, pose.Left, weight, _handlingNow.Left, holdL);
            PlaceArm(_armR, _handR, 1f, pose.Right, weight, _handlingNow.Right, holdR);
        }

        /// <summary>Masada oyun ya da konuşma: yumuşatılmış duruş, ellerin gezinmesi, yemek.</summary>
        private SeatActing Act(float dt, out float nod)
        {
            var time = Time.time + _phase;
            if (!_acting && _gesture <= 0f)
            {
                _actingTarget = _set.RestActing;
            }

            _actingNow = SeatActing.Lerp(_actingNow, _actingTarget, LimbMath.Ease(_set.ActingEase, dt));
            _exact = Mathf.MoveTowards(_exact, _exactRight ? 1f : 0f, dt * _set.HandlingEase);
            if (_exactRight)
            {
                _actingNow.Right = HandPose.Lerp(_actingNow.Right, _actingTarget.Right, _exact);
            }

            var pose = _actingNow;
            var drift = _set.TableHandDrift;
            pose.Left.Wrist += new Vector3(Mathf.Sin(time * 0.7f + 2f), 0f, Mathf.Cos(time * 1.1f)) * drift;
            pose.Right.Wrist += new Vector3(Mathf.Sin(time * 0.9f), 0f, Mathf.Sin(time * 1.3f)) * (drift * (1f - _exact));
            nod = pose.Nod;
            if (_look.Eats && _reach > 0.01f)
            {
                var bite = LimbMath.Bite(time, _set.BitePeriod, _set.BiteShare);
                FoodLeft = LimbMath.FoodLeft(time, _set.BitePeriod, _set.BiteShare, _set.BitesPerFood, _set.FoodLeft);
                var tilt = _set.FoodTilt;
                pose.Left = GlassGrip.Food(pose.Left.Wrist + _set.FoodRest, MouthLocal, bite, tilt.x, tilt.y, _set.Food.Height * FoodLeft, _set.Food);
                nod += Mathf.Sin(time * _set.ChewSpeed) * _set.ChewDegrees * (1f - bite) + bite * 8f;
            }

            return pose;
        }

        /// <summary>Bir kolu duruşuna götürür; taşınan şey konuşma / masa duruşunun üstüne gelir.</summary>
        private void PlaceArm(Limb arm, Hand hand, float side, HandPose act, float actWeight, HandPose hold, float holdWeight)
        {
            var weight = 1f - (1f - actWeight) * (1f - holdWeight);
            if (weight < 0.01f)
            {
                return;
            }

            var pose = holdWeight < 0.01f ? act : actWeight < 0.01f ? hold : HandPose.Lerp(act, hold, holdWeight);
            PlaceArm(arm, hand, side, pose, weight, Mathf.Lerp(1f, _set.ArmStretch, holdWeight));
        }

        private void PlaceArm(Limb arm, Hand hand, float side, HandPose pose, float weight, float longest)
        {
            var elbow = -transform.up + transform.right * (0.6f * side) - transform.forward * 0.3f;
            arm.Reach(transform.TransformPoint(pose.Wrist), elbow, weight, longest);
            hand?.Apply(transform, pose, weight);
        }

        /// <summary>Kısa hareketler: yumruk, itme, dokunma. El hedefe değer.</summary>
        private void ApplyReach()
        {
            if (_strike.Active)
            {
                var target = _strikeTarget.HasValue
                    ? transform.InverseTransformPoint(_strikeTarget.Value)
                    : transform.InverseTransformPoint(_head.position) + new Vector3(0f, -0.2f, _armLength + CarryPoses.Knuckles);
                Strike(true, target);
                Strike(false, target);
            }

            if (_touch.Active)
            {
                TryGetShoulder(false, out var shoulder);
                PlaceArm(_armR, _handR, 1f, CarryPoses.Point(transform.InverseTransformPoint(_touchPoint), shoulder), _touch.Weight, _set.ArmStretch);
            }
        }

        private void Strike(bool left, Vector3 target)
        {
            if (left ? !_strikeLeft : !_strikeRight)
            {
                return;
            }

            var side = left ? -1f : 1f;
            TryGetShoulder(left, out var shoulder);
            var pose = _strikeLeft && _strikeRight
                ? CarryPoses.Push(target + Vector3.right * (side * _set.PushSpread * 0.5f), shoulder)
                : CarryPoses.Punch(target, shoulder, !left);
            PlaceArm(left ? _armL : _armR, left ? _handL : _handR, side, pose, _strike.Weight, _set.ArmStretch);
        }

        /// <summary>Baş, bakılan noktaya sınırlı döner.</summary>
        private void ApplyGaze(bool ragdoll, float dt)
        {
            // Bakacak bir şey yoksa ve duruyorsa etrafa göz gezdirir.
            var idle = Standing > 0.95f && _speed < 0.12f && _rhythm.HabitWeight <= 0f;
            var want = idle && !ragdoll ? _rhythm.Look : Vector2.zero;
            if (_lookAt.HasValue && !ragdoll)
            {
                var to = transform.InverseTransformPoint(_lookAt.Value) - transform.InverseTransformPoint(_head.position);
                want = LimbMath.Gaze(to, _set.GazeLimit);
            }

            _gazeWant = want;
            _gaze = Vector2.Lerp(_gaze, want, LimbMath.Ease(_lookAt.HasValue ? _set.GazeEase : _set.GazeEase * 0.5f, dt));
            if (_gaze.sqrMagnitude > 0.01f)
            {
                _head.rotation = Quaternion.AngleAxis(_gaze.x, transform.up) * Quaternion.AngleAxis(_gaze.y, transform.right) * _head.rotation;
            }
        }

        /// <summary>Yere serilince kemikler fizik parçalarını izler; kalkınca son pozdan animasyona yumuşak döner.</summary>
        private void ApplyRagdoll(bool ragdoll)
        {
            if (_ragdollWeight <= 0f)
            {
                return;
            }

            var turn = Quaternion.identity;
            if (ragdoll)
            {
                var pelvis = _pelvisShown ?? new Pose(_pelvis.position, _pelvis.rotation);
                turn = pelvis.rotation * Quaternion.Inverse(_pelvis.rotation);
                _bodyHeld = pelvis.position + pelvis.rotation * _bodyFromPelvis;
            }

            _body.position = Vector3.Lerp(_body.position, _bodyHeld, _ragdollWeight);
            foreach (var link in _links)
            {
                if (link.Proxy == null)
                {
                    continue;
                }

                if (ragdoll)
                {
                    link.Held = turn * link.Proxy.rotation * link.FromProxy;
                }

                link.Bone.rotation = Quaternion.Slerp(link.Bone.rotation, link.Held, _ragdollWeight);
            }

            _armL.Relax(_ragdollWeight);
            _armR.Relax(_ragdollWeight);
            _legL.Relax(_ragdollWeight);
            _legR.Relax(_ragdollWeight);
        }

        private void FindProxies()
        {
            _pelvis = FindProxy("Pelvis");
            _thigh = FindProxy("LegL");
            _arm = FindProxy("ArmL");
            if (_pelvis == null)
            {
                return;
            }

            _pelvisRest = _pelvis.localPosition;
            _thighRest = _thigh != null ? _thigh.localRotation : Quaternion.identity;
            _armRest = _arm != null ? _arm.localRotation : Quaternion.identity;
            _limbBody = _thigh != null ? _thigh.GetComponent<Rigidbody>() : null;
        }

        private Transform FindProxy(string proxyName)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == proxyName)
                {
                    return t;
                }
            }

            return null;
        }

        private void FindBones()
        {
            _links.Clear();
            _body = _visual.Bone("Body");
            if (_body == null)
            {
                return;
            }

            // Karşılaştırma pozu: ayakta duruşun ilk karesi (greybox parçalar da ayakta dururken böyle).
            if (_visual.Animator != null)
            {
                _visual.Animator.Rebind();
                _visual.Animator.Update(0f);
            }

            _hips = Vector3.Dot(_body.position - _visual.transform.position, transform.up);
            _visual.FollowWithBounds(_body);
            _abdomen = _visual.Bone("Abdomen");
            _head = _visual.Bone("Head");
            _mouth = _visual.Bone("Mouth");
            _armL = new Limb(_visual, "UpperArm.L", "LowerArm.L", "Wrist.L", false, 12f);
            _armR = new Limb(_visual, "UpperArm.R", "LowerArm.R", "Wrist.R", false, 12f);
            _armLength = _armR.Length;
            _legL = new Limb(_visual, "UpperLeg.L", "LowerLeg.L", "Foot.L", true, -14f);
            _legR = new Limb(_visual, "UpperLeg.R", "LowerLeg.R", "Foot.R", true, -14f);
            _face = Face.Create(_visual, _head, transform.rotation);
            _rhythm = new LifeRhythm(_set.Life, GetInstanceID());
            foreach (var bone in new[] { "Eye.L", "Eye.R", "Lid.L", "Lid.R", "Jaw" })
            {
                AddLink(_visual.Bone(bone), null);
            }

            AddLink(_body, "Pelvis");
            AddLink(_abdomen, null);
            AddLink(_visual.Bone("Torso"), "Chest");
            AddLink(_head, "Head");
            AddLink(_armL.Upper, "ArmL");
            AddLink(_armR.Upper, "ArmR");
            AddLink(_legL.Upper, "LegL");
            AddLink(_legR.Upper, "LegR");
            foreach (var limb in new[] { _armL, _armR, _legL, _legR })
            {
                AddLink(limb.Lower, null);
                AddLink(limb.End, null);
            }

            _handL = Hand.Create(_visual, "L", false);
            _handR = Hand.Create(_visual, "R", true);
            foreach (var hand in new[] { _handL, _handR })
            {
                if (hand == null)
                {
                    continue;
                }

                foreach (var finger in hand.Joints)
                {
                    AddLink(finger, null);
                }
            }

            if (_pelvis == null)
            {
                return;
            }

            var pelvisRotation = transform.rotation;
            _bodyFromPelvis = Quaternion.Inverse(pelvisRotation) * (_body.position - transform.TransformPoint(_pelvisRest));
        }

        private void AddLink(Transform bone, string proxyName)
        {
            if (bone == null)
            {
                return;
            }

            var proxy = proxyName != null ? FindProxy(proxyName) : null;
            // Parçaların dinlenme dönüşü köke göre düz (greybox prefab'larda birim dönüş).
            _links.Add(new Link(bone, proxy, Quaternion.Inverse(transform.rotation) * bone.rotation));
        }

        /// <summary>Gözler, kapaklar ve çene.</summary>
        private sealed class Face
        {
            // Kapağın gözü tümüyle örttüğü dönüş (modelden, derece).
            private const float LidDegrees = 74f;

            private readonly Transform _head;
            private readonly Quaternion _fromHead;
            private readonly Transform[] _eyes;
            private readonly Transform[] _lids;
            private readonly Transform _jaw;

            private Face(Transform head, Quaternion fromHead, Transform[] eyes, Transform[] lids, Transform jaw)
            {
                _head = head;
                _fromHead = fromHead;
                _eyes = eyes;
                _lids = lids;
                _jaw = jaw;
            }

            /// <summary>Yüz kemikleri yoksa <c>null</c>.</summary>
            public static Face Create(CharacterVisual visual, Transform head, Quaternion facing)
            {
                var eyes = new[] { visual.Bone("Eye.L"), visual.Bone("Eye.R") };
                var lids = new[] { visual.Bone("Lid.L"), visual.Bone("Lid.R") };
                var jaw = visual.Bone("Jaw");
                return eyes[0] == null || eyes[1] == null || lids[0] == null || lids[1] == null || jaw == null
                    ? null
                    : new Face(head, Quaternion.Inverse(head.rotation) * facing, eyes, lids, jaw);
            }

            /// <param name="closed">Kapaklar (0 açık, 1 kapalı).</param>
            /// <param name="look">Gözlerin dönmesi (derece: yana, aşağı).</param>
            /// <param name="open">Çenenin açılması (derece).</param>
            public void Apply(float closed, Vector2 look, float open)
            {
                var face = _head.rotation * _fromHead;
                var right = face * Vector3.right;
                var turn = Quaternion.AngleAxis(Mathf.Clamp(look.x, -22f, 22f), face * Vector3.up) * Quaternion.AngleAxis(Mathf.Clamp(look.y, -12f, 12f), right);
                var lid = Quaternion.AngleAxis(closed * LidDegrees, right);
                for (var i = 0; i < 2; i++)
                {
                    _eyes[i].rotation = turn * _eyes[i].rotation;
                    _lids[i].rotation = lid * _lids[i].rotation;
                }

                _jaw.rotation = Quaternion.AngleAxis(open, right) * _jaw.rotation;
            }
        }

        /// <summary>Bir model kemiği ve (varsa) izlediği greybox parça.</summary>
        private sealed class Link
        {
            public readonly Transform Bone;
            public readonly Transform Proxy;
            public readonly Quaternion FromProxy;
            public readonly Vector3 LocalPosition;
            public readonly Quaternion LocalRotation;
            public Quaternion Held;

            public Link(Transform bone, Transform proxy, Quaternion fromProxy)
            {
                Bone = bone;
                Proxy = proxy;
                FromProxy = fromProxy;
                LocalPosition = bone.localPosition;
                LocalRotation = bone.localRotation;
                Held = bone.rotation;
            }
        }

        /// <summary>Kol ya da bacak. Bu iskelette ayak kemiği baldıra bağlı değildir; yeri baldırdan hesaplanır.</summary>
        private sealed class Limb
        {
            public readonly Transform Upper;
            public readonly Transform Lower;
            public readonly Transform End;
            private readonly bool _detachedEnd;
            private readonly float _relaxedBend;
            private readonly Quaternion _lowerLocal;
            private readonly Vector3 _endOffset;
            private readonly Quaternion _endRotation;

            public Limb(CharacterVisual visual, string upper, string lower, string end, bool detachedEnd, float relaxedBend)
            {
                Upper = visual.Bone(upper);
                Lower = visual.Bone(lower);
                End = visual.Bone(end);
                _detachedEnd = detachedEnd;
                _relaxedBend = relaxedBend;
                _lowerLocal = Quaternion.Inverse(Upper.rotation) * Lower.rotation;
                _endOffset = Quaternion.Inverse(Lower.rotation) * (End.position - Lower.position);
                _endRotation = Quaternion.Inverse(Lower.rotation) * End.rotation;
            }

            public Vector3 EndPosition => _detachedEnd ? Lower.position + Lower.rotation * _endOffset : End.position;

            public float Length => Vector3.Distance(Upper.position, Lower.position) + Vector3.Distance(Lower.position, EndPosition);

            /// <summary>Üst parçayı döndürür, alt parça eski yönünde kalır (diz kırılır).</summary>
            public void Swing(float degrees, Vector3 axis)
            {
                var lower = Lower.rotation;
                Upper.rotation = Quaternion.AngleAxis(degrees, axis) * Upper.rotation;
                Lower.rotation = lower;
                PlaceEnd(1f);
            }

            /// <summary>Gövde kayınca ona bağlı olmayan ayak da birlikte gider.</summary>
            public void Shift(Vector3 offset)
            {
                if (_detachedEnd)
                {
                    End.position += offset;
                }
            }

            /// <summary>Eli / ayağı hedefe uzatır; yetmezse kol en çok <paramref name="longest"/> kat esner.</summary>
            public void Reach(Vector3 target, Vector3 pole, float weight, float longest = 1f)
            {
                var end = EndPosition;
                var upperLength = Vector3.Distance(Upper.position, Lower.position);
                var lowerLength = Vector3.Distance(Lower.position, end);
                target = Vector3.Lerp(end, target, weight);
                var stretch = LimbMath.Stretch(Vector3.Distance(Upper.position, target), upperLength + lowerLength, longest);
                if (stretch > 1f && !_detachedEnd)
                {
                    var forearm = End.position - Lower.position;
                    Lower.position = Upper.position + (Lower.position - Upper.position) * stretch;
                    End.position = Lower.position + forearm * stretch;
                    upperLength *= stretch;
                    lowerLength *= stretch;
                }

                var joint = LimbMath.SolveJoint(Upper.position, target, upperLength, lowerLength, pole, out var reached);
                Upper.rotation = Quaternion.FromToRotation(Lower.position - Upper.position, joint - Upper.position) * Upper.rotation;
                Lower.rotation = Quaternion.FromToRotation(EndPosition - Lower.position, reached - Lower.position) * Lower.rotation;
                PlaceEnd(1f);
            }

            /// <summary>Yerde: alt parça üst parçaya göre hafif bükük durur.</summary>
            public void Relax(float weight)
            {
                var axis = Vector3.Cross(Lower.position - Upper.position, Upper.rotation * Vector3.forward);
                var bend = axis.sqrMagnitude > 0.000001f ? Quaternion.AngleAxis(_relaxedBend, axis.normalized) : Quaternion.identity;
                Lower.rotation = Quaternion.Slerp(Lower.rotation, bend * Upper.rotation * _lowerLocal, weight);
                PlaceEnd(weight);
            }

            private void PlaceEnd(float weight)
            {
                if (!_detachedEnd)
                {
                    return;
                }

                End.SetPositionAndRotation(Vector3.Lerp(End.position, EndPosition, weight),
                    Quaternion.Slerp(End.rotation, Lower.rotation * _endRotation, weight));
            }
        }

        /// <summary>El: bileğin yönü ve parmakların kapanması ya da bir şeye sarılması.</summary>
        private sealed class Hand
        {
            private static readonly string[] Fingers = { "Index", "Middle", "Ring", "Pinky" };

            // Yumrukta boğumların kapanması (derece): dipten uca.
            private static readonly float[] FingerDegrees = { 78f, 88f, 55f };
            private static readonly float[] ThumbDegrees = { 35f, 40f };

            public readonly Transform Wrist;
            public readonly List<Transform> Joints = new List<Transform>();
            private readonly List<Transform[]> _fingers = new List<Transform[]>();
            private readonly Transform[] _thumb;
            private readonly Quaternion _local;
            private readonly float _side;

            private Hand(CharacterVisual visual, Transform wrist, Quaternion local, string side, bool right)
            {
                Wrist = wrist;
                _local = local;
                _side = right ? 1f : -1f; // Başparmak el ekseninde bu yanda (sağ elde +x).
                foreach (var finger in Fingers)
                {
                    _fingers.Add(Chain(visual, finger, side, 3));
                }

                _thumb = Chain(visual, "Thumb", side, 2);
            }

            /// <summary>z parmaklar, y avuç içi.</summary>
            public Quaternion Rotation => Wrist.rotation * _local;

            public static Hand Create(CharacterVisual visual, string side, bool right)
            {
                var wrist = visual.Bone("Wrist." + side);
                var index = visual.Bone("Index2." + side);
                var pinky = visual.Bone("Pinky2." + side);
                var middle = visual.Bone("Middle2." + side);
                if (wrist == null || index == null || pinky == null || middle == null)
                {
                    return null;
                }

                var along = middle.position - wrist.position;
                var palm = Vector3.Cross(along, pinky.position - index.position) * (right ? -1f : 1f);
                return new Hand(visual, wrist, Quaternion.Inverse(wrist.rotation) * Quaternion.LookRotation(along, palm), side, right);
            }

            private Transform[] Chain(CharacterVisual visual, string finger, string side, int count)
            {
                var chain = new List<Transform>();
                for (var i = 2; i < 2 + count; i++)
                {
                    var joint = visual.Bone(finger + i + "." + side);
                    if (joint != null)
                    {
                        chain.Add(joint);
                        Joints.Add(joint);
                    }
                }

                return chain.ToArray();
            }

            public void Apply(Transform root, HandPose pose, float weight)
            {
                if (pose.Fingers.sqrMagnitude < 0.0001f || pose.Palm.sqrMagnitude < 0.0001f)
                {
                    return;
                }

                var want = root.rotation * Quaternion.LookRotation(pose.Fingers, pose.Palm) * Quaternion.Inverse(_local);
                Wrist.rotation = Quaternion.Slerp(Wrist.rotation, want, weight);
                var frame = Rotation;
                var hold = pose.HoldRadius > 0f ? pose.HoldShare * weight : 0f;
                var curl = pose.Curl * weight * (1f - hold);
                // Parmaklar avuç içine doğru kapanır: z'den y'ye dönüş.
                var axis = frame * Vector3.left;
                foreach (var finger in _fingers)
                {
                    for (var i = 0; i < finger.Length; i++)
                    {
                        finger[i].rotation = Quaternion.AngleAxis(FingerDegrees[i] * curl, axis) * finger[i].rotation;
                    }
                }

                for (var i = 0; i < _thumb.Length; i++)
                {
                    _thumb[i].rotation = Quaternion.AngleAxis(ThumbDegrees[i] * curl, axis) * _thumb[i].rotation;
                }

                if (hold > 0f)
                {
                    foreach (var finger in _fingers)
                    {
                        Wrap(finger, frame, pose.HoldRadius, hold, true, 0f);
                    }

                    Wrap(_thumb, frame, pose.HoldRadius, hold, false, 0.3f * _side);
                }
            }

            /// <summary>Her boğumu, ucu silindire değene kadar kapatır: parmak içine girmez, havada da kalmaz.</summary>
            private void Wrap(Transform[] chain, Quaternion frame, float radius, float share, bool outer, float sideways)
            {
                var held = CarryPoses.HeldAxis(radius);
                var center = new Vector2(held.z, held.y);
                var reach = radius + CarryPoses.FingerRadius;
                var inverse = Quaternion.Inverse(frame);
                var length = 0f;
                for (var i = 0; i < chain.Length; i++)
                {
                    var joint = inverse * (chain[i].position - Wrist.position);
                    // Son boğumun ucunda kemik yok; önceki parçanın yönüyle sürer.
                    var next = i + 1 < chain.Length ? inverse * (chain[i + 1].position - Wrist.position) - joint : inverse * (chain[i].position - chain[i - 1].position);
                    length = i + 1 < chain.Length ? next.magnitude : length * 0.8f;
                    var angle = LimbMath.WrapAngle(new Vector2(joint.z, joint.y), center, length, reach, outer) * Mathf.Deg2Rad;
                    var toward = new Vector3(sideways, Mathf.Sin(angle), Mathf.Cos(angle));
                    var turn = Quaternion.FromToRotation(frame * next, frame * toward);
                    chain[i].rotation = Quaternion.Slerp(Quaternion.identity, turn, share) * chain[i].rotation;
                }
            }
        }
    }
}
