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
        private float _ragdollWeight;
        private float _drop;
        private float _lean;
        private float _sit;
        private float _reach;

        public CharacterSet Set => _set;

        public string LookId => _look != null ? _look.Id : string.Empty;

        /// <summary>Bu görünüş masada yemek yer mi (obur misafir).</summary>
        public bool Eats => _look != null && _look.Eats;

        public CharacterVisual Visual => _visual;

        /// <summary>Modelin izlediği yatay hız (m/sn).</summary>
        public float Speed => _speed;

        /// <summary>Oturuyor mu (0-1, yumuşatılmış).</summary>
        public float SitWeight => _sit;

        /// <summary>Kurulum scripti bağlar.</summary>
        public void Configure(CharacterSet set, string lookId, Transform anchor, Renderer[] greybox)
        {
            _set = set;
            _lookId = lookId ?? string.Empty;
            _anchor = anchor;
            _greybox = greybox ?? new Renderer[0];
        }

        private void Awake()
        {
            _phase = Mathf.Repeat(GetInstanceID() * 0.137f, 10f);
            FindProxies();
            if (!string.IsNullOrEmpty(_lookId))
            {
                SetLook(_lookId);
            }
        }

        /// <summary>Görünüşü değiştirir. Bilinmeyen id'de greybox kalır.</summary>
        public void SetLook(string id)
        {
            if (_set == null || (_look != null && _look.Id == id))
            {
                return;
            }

            var look = _set.Find(id);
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
            if (_body == null || _pelvis == null)
            {
                return;
            }

            var ragdoll = _limbBody != null && !_limbBody.isKinematic;
            _ragdollWeight = Mathf.MoveTowards(_ragdollWeight, ragdoll ? 1f : 0f, dt / (ragdoll ? RagdollBlendIn : _set.GetUpSeconds));
            TrackPose(ragdoll, dt);
            ApplyPose(dt);
            ApplyRagdoll(ragdoll);
        }

        private void TrackSpeed(float dt)
        {
            var step = transform.position - _lastPosition;
            _lastPosition = transform.position;
            step.y = 0f;
            var speed = step.magnitude / dt;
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
                drop = Mathf.Max(0f, _pelvisRest.y - _pelvis.localPosition.y);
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

            if (_sit > 0.01f)
            {
                _legL.Swing(-85f * _sit, right);
                _legR.Swing(-85f * _sit, right);
                // Boy ne olursa olsun ayak tabanı yerde: kalça, dizin altındaki boy kadar yüksekte durur.
                var gap = Mathf.Min(_legL.EndPosition.y - footL.y, _legR.EndPosition.y - footR.y) - _set.SeatLift;
                var settle = Vector3.down * (gap * _sit);
                _body.position += settle;
                _legL.Shift(settle);
                _legR.Shift(settle);
            }
            else
            {
                _legL.Reach(footL, forward, 1f);
                _legR.Reach(footR, forward, 1f);
            }

            if (_reach < 0.01f)
            {
                return;
            }

            var time = Time.time + _phase;
            var hand = _set.TableHand;
            var drift = _set.TableHandDrift;
            var down = -transform.up;
            var rightTarget = transform.TransformPoint(new Vector3(hand.x + Mathf.Sin(time * 0.9f) * drift, hand.y, hand.z + Mathf.Sin(time * 1.3f) * drift));
            var leftTarget = transform.TransformPoint(new Vector3(-hand.x + Mathf.Sin(time * 0.7f + 2f) * drift, hand.y, hand.z + Mathf.Cos(time * 1.1f) * drift));
            if (_look.Eats)
            {
                var bite = LimbMath.Bite(time, _set.BitePeriod, _set.BiteShare);
                var mouth = _set.BiteHand;
                leftTarget = Vector3.Lerp(leftTarget, _head.position + transform.TransformVector(new Vector3(-mouth.x, mouth.y, mouth.z)), bite);
                var chew = Mathf.Sin(time * _set.ChewSpeed) * _set.ChewDegrees * (1f - bite);
                _head.rotation = Quaternion.AngleAxis(chew + bite * 8f, right) * _head.rotation;
            }

            _armL.Reach(leftTarget, down - right * 0.6f - forward * 0.3f, _reach);
            _armR.Reach(rightTarget, down + right * 0.6f - forward * 0.3f, _reach);
        }

        /// <summary>Yere serilince kemikler fizik parçalarını izler; kalkınca son pozdan animasyona yumuşak döner.</summary>
        private void ApplyRagdoll(bool ragdoll)
        {
            if (_ragdollWeight <= 0f)
            {
                return;
            }

            if (ragdoll)
            {
                _bodyHeld = _pelvis.position + _pelvis.rotation * _bodyFromPelvis;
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
                    link.Held = link.Proxy.rotation * link.FromProxy;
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
            if (_pelvis == null || _body == null)
            {
                return;
            }

            // Karşılaştırma pozu: ayakta duruşun ilk karesi (greybox parçalar da ayakta dururken böyle).
            if (_visual.Animator != null)
            {
                _visual.Animator.Rebind();
                _visual.Animator.Update(0f);
            }

            _abdomen = _visual.Bone("Abdomen");
            _head = _visual.Bone("Head");
            _armL = new Limb(_visual, "UpperArm.L", "LowerArm.L", "Wrist.L", false, 12f);
            _armR = new Limb(_visual, "UpperArm.R", "LowerArm.R", "Wrist.R", false, 12f);
            _legL = new Limb(_visual, "UpperLeg.L", "LowerLeg.L", "Foot.L", true, -14f);
            _legR = new Limb(_visual, "UpperLeg.R", "LowerLeg.R", "Foot.R", true, -14f);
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

            public Vector3 EndPosition => Lower.position + Lower.rotation * _endOffset;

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

            /// <summary>Eli / ayağı hedefe uzatır.</summary>
            public void Reach(Vector3 target, Vector3 pole, float weight)
            {
                var end = EndPosition;
                var upperLength = Vector3.Distance(Upper.position, Lower.position);
                var lowerLength = Vector3.Distance(Lower.position, end);
                target = Vector3.Lerp(end, target, weight);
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
    }
}
