using System;
using FishNet.Connection;
using FishNet.Object;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Bakılan fizik eşyasını tutma ve fırlatma (docs/13): E = tut, tutarken E = bırak, tutarken sol tık = fırlat.
    /// > Öneri (ağ, docs/13 "tutulan eşya tutanın elinde, tahminli"): istemci E'de eşyayı hemen eline alır,
    /// host mesafeyi, kütleyi ve başkasının tutmadığını doğrular, sahipliği verir; reddederse istemci bırakır.
    /// Fırlatmada sahip hızı yerelde uygular, host'a bildirir.
    /// </summary>
    [DefaultExecutionOrder(-20)] // Eşya önce yerini alır; kollar, görünüşler ve ekrandaki eller ona göre yerleşir.
    public sealed class PlayerGrabber : NetworkBehaviour
    {
        [SerializeField] private PlayerMovement _movement;
        [SerializeField] private PlayerInputReader _input;
        [Tooltip("Işının çıktığı kamera. Boşsa gözden, bakış yönüne atılır.")]
        [SerializeField] private Transform _view;

        private readonly MeleeSwing _swing = new MeleeSwing();
        private GrabbableBody _held;
        private Pose _pulledFrom;
        private float _heldSince;
        private Vector3 _eye;
        private Vector3 _eyeVelocity;
        private float _eyeTime;
        private int _interactFrame = -1;
        private int _punchFrame = -1;

        /// <summary>Yerel oyuncu bir eşya tutuyor mu?</summary>
        public bool IsHolding => _held != null;

        public GrabbableBody Held => _held;

        /// <summary>Elde sopa / şişe sallama (yalnızca görünüş); <c>Combat</c> vuruşu kabul edince başlatır.</summary>
        public MeleeSwing Swing => _swing;

        /// <summary>Yerel oyuncunun baktığı, tutabileceği eşya (HUD ipucu için); yoksa null.</summary>
        public GrabbableBody Target { get; private set; }

        /// <summary>Bu karede E tuşunu tutma/bırakma için kullandı mı? (Etkileşim aynı basışı kullanmasın.)</summary>
        public bool HandledInteractThisFrame => _interactFrame == Time.frameCount;

        /// <summary>Bu karede sol tıkı fırlatma için kullandı mı? (Yumruk aynı basışı kullanmasın.)</summary>
        public bool HandledPunchThisFrame => _punchFrame == Time.frameCount;

        /// <summary>Tutulan eşya değişti (yerel). Null = el boş.</summary>
        public event Action<GrabbableBody> HeldChanged;

        /// <summary>Elde vurulacak eşya varken sol tık (yerel). Vuruşu <c>Combat</c> yapar.</summary>
        public event Action<GrabbableBody> MeleeSwung;

        private PlayerConfig Config => _movement.Config;

        private Vector3 Eye => _view != null ? _view.position : _movement.EyePosition;

        private Vector3 Look => _view != null ? _view.forward : _movement.LookDirection;

        /// <summary>Eller vuruş sarsıntısında kamerayla oynamaz: kameranın taşındığı baş noktası.</summary>
        private Vector3 HandsEye => _view != null && _view.parent != null ? _view.parent.position : _movement.EyePosition;

        private void Update()
        {
            if (!IsOwner || _input == null || !_input.IsReading)
            {
                Target = null;
                return;
            }

            var settings = Config.Grab;

            if (_held != null)
            {
                Target = null;
                UpdateHolding(settings);
                return;
            }

            Target = !Paused && TryFindGrabbable(settings, out var body) ? body : null;
            if (_input.InteractPressedThisFrame && Target != null && !CarriesByHold(Target))
            {
                Take(Target);
            }
        }

        /// <summary>E başka işte (seçenek listesi açık): tutma bekler.</summary>
        public bool Paused { get; set; }

        /// <summary>Kısa basış başka işe yarıyor mu (paket: aç)? Öyleyse tutmayı uzun basışta <see cref="PlayerInteractor"/> ister.</summary>
        public static bool CarriesByHold(GrabbableBody body) => body.GetComponentInParent<ICarryByHold>() != null;

        /// <summary>Yerel oyuncu: uzun basışla ele alma. Tutulamıyorsa <c>false</c>.</summary>
        public bool TryTake(GrabbableBody body)
        {
            if (_held != null || !CanTake(body))
            {
                return false;
            }

            Take(body);
            return true;
        }

        public bool CanTake(GrabbableBody body) => body != null && body.GrabEnabled
            && GrabRules.CanGrab(body.Mass, Config.Grab.MaxMass, body.IsHeldByOther(LocalConnection != null ? LocalConnection.ClientId : -1));

        private void Take(GrabbableBody body)
        {
            _interactFrame = Time.frameCount;
            SetHeld(body);
            body.BeginLocalHold(gameObject);
            RequestGrab(body);
        }

        private void UpdateHolding(GrabSettings settings)
        {
            if (!_held.IsSpawned)
            {
                SetHeld(null);
                return;
            }

            if (GrabRules.ShouldDrop(Vector3.Distance(_held.Position, HeldPose(HandsEye).position), settings.BreakDistance))
            {
                Drop(Vector3.zero, false);
                return;
            }

            if (_input.InteractPressedThisFrame)
            {
                _interactFrame = Time.frameCount;
                Drop(Vector3.zero, false);
            }
            else if (_input.PunchPressedThisFrame && _held.IsMeleeWeapon)
            {
                // Elde vurulacak eşya: sol tık fırlatmaz, vuruşu Combat yapar (MeleeSwung).
                _punchFrame = Time.frameCount;
                MeleeSwung?.Invoke(_held);
            }
            else if (_input.PunchPressedThisFrame)
            {
                _punchFrame = Time.frameCount;

                // Sahiplik henüz gelmediyse fiziği bu makine simüle edemez; fırlatma o ana kadar beklemeye alınmaz, yok sayılır.
                if (_held.IsOwner)
                {
                    var from = _held.Position + _held.transform.rotation * _held.Shape.Bounds.center;
                    Drop(ThrowMath.ThrowVelocity(ThrowMath.Aim(from, Eye, Look, Config.ThrowFocus), _held.WholeMass, settings), true);
                }
            }
        }

        private void FixedUpdate()
        {
            if (IsOwner && _held != null)
            {
                // Göz son çizilen karede kaldı; fizik adımının anına ilerletilir ki yürürken eşya elde titremesin.
                _held.MoveHeld(HeldPose(_eye + _eyeVelocity * Mathf.Max(0f, Time.fixedTime - _eyeTime)));
            }
        }

        private void LateUpdate()
        {
            if (!IsOwner)
            {
                return;
            }

            var eye = HandsEye;
            var elapsed = Time.time - _eyeTime;
            _eyeVelocity = elapsed > 0f && elapsed < 0.1f ? (eye - _eye) / elapsed : Vector3.zero;
            _eye = eye;
            _eyeTime = Time.time;
            _swing.Tick(Time.deltaTime, Config.Swing);
            if (_held != null)
            {
                _held.ShowHeld(HeldPose(eye));
            }
        }

        /// <summary>Tutulan eşyanın eldeki yeri: eller nerede tutuyorsa orada, oyuncuyla birlikte döner.</summary>
        private Pose HeldPose(Vector3 eye)
        {
            var hold = Config.Hold;
            var swing = _swing.IsSwinging ? _swing.Offset(Config.Swing) : (Pose?)null;
            var pose = HoldRules.ItemPose(_held.Shape, eye, _movement.Yaw, _movement.Pitch, hold, swing);
            return HoldRules.Pull(_pulledFrom, pose, Time.time - _heldSince, hold.PullSeconds);
        }

        /// <summary>Yerel oyuncu yere serilince elindeki öne savrulur.</summary>
        public void DropHeld()
        {
            if (_held != null)
            {
                Drop(Quaternion.Euler(0f, _movement.Yaw, 0f) * Vector3.forward * Config.KnockedDropSpeed, true);
            }
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            if (_held != null)
            {
                _held.EndLocalHold(Vector3.zero);
                SetHeld(null);
            }
        }

        private bool TryFindGrabbable(GrabSettings settings, out GrabbableBody body)
        {
            body = null;
            if (!PlayerRaycast.TryHit(Eye, Look, settings.GrabRange, Config.InteractLayers, QueryTriggerInteraction.Ignore, transform, out var hit))
            {
                return false;
            }

            // Gövde NetworkObject'in kökünde ya da bir alt nesnesinde (ör. NPC pelvisi) olabilir.
            body = hit.collider.GetComponentInParent<GrabbableBody>();
            return CanTake(body);
        }

        private void Drop(Vector3 velocity, bool isThrow)
        {
            var body = _held;
            SetHeld(null);
            if (body == null)
            {
                return;
            }

            body.EndLocalHold(velocity);
            if (isThrow)
            {
                RequestThrow(body, velocity);
            }
            else
            {
                RequestRelease(body);
            }
        }

        private void SetHeld(GrabbableBody body)
        {
            if (_held == body)
            {
                return;
            }

            _held = body;
            if (body != null)
            {
                _pulledFrom = new Pose(body.transform.position, body.transform.rotation);
                _heldSince = Time.time;
                _eye = HandsEye;
                _eyeTime = Time.time;
                _eyeVelocity = Vector3.zero;
            }

            HeldChanged?.Invoke(body);
        }

        // ---- Host doğrulaması ----

        [ServerRpc]
        private void RequestGrab(GrabbableBody body)
        {
            if (body == null || !body.IsSpawned)
            {
                return;
            }

            var settings = Config.Grab;
            var eye = _movement.EyePosition;
            var collider = body.GetComponentInChildren<Collider>();
            var closest = collider != null ? collider.ClosestPoint(eye) : body.transform.position;

            var ok = body.GrabEnabled
                && InteractionReach.IsWithinReach(eye, closest, settings.GrabRange, Config.HostReachTolerance)
                && GrabRules.CanGrab(body.Mass, settings.MaxMass, body.IsHeldByOther(Owner.ClientId))
                && body.TryServerGrab(Owner);

            if (!ok)
            {
                RejectGrab(Owner, body);
            }
        }

        [TargetRpc]
        private void RejectGrab(NetworkConnection connection, GrabbableBody body)
        {
            if (body != null && _held == body)
            {
                SetHeld(null);
                body.EndLocalHold(Vector3.zero);
            }
        }

        [ServerRpc]
        private void RequestRelease(GrabbableBody body)
        {
            if (body != null && body.IsSpawned)
            {
                body.ServerRelease(Owner.ClientId);
            }
        }

        [ServerRpc]
        private void RequestThrow(GrabbableBody body, Vector3 velocity)
        {
            if (body == null || !body.IsSpawned || body.HolderClientId != Owner.ClientId)
            {
                return;
            }

            if (ThrowMath.IsPlausible(velocity, Config.Grab))
            {
                body.ServerRelease(Owner.ClientId);
            }
            else
            {
                body.ServerReclaim();
            }
        }
    }
}
