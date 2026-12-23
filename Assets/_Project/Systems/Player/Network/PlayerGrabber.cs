using System;
using FishNet.Connection;
using FishNet.Object;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Bakılan fizik eşyasını tutma ve fırlatma (docs/13): E = tut, tutarken E = bırak, tutarken sol tık = fırlat.
    /// > Öneri (ağ, docs/13 "tutulan eşya tutanın elinde, tahminli"): istemci E'de eşyayı hemen eline alır,
    /// host mesafeyi, kütleyi ve başkasının tutmadığını doğrular, sahipliği verir; reddederse istemci bırakır.
    /// Fırlatmada sahip hızı yerelde uygular, host'a bildirir.
    /// </summary>
    public sealed class PlayerGrabber : NetworkBehaviour
    {
        [SerializeField] private PlayerMovement _movement;
        [SerializeField] private PlayerInputReader _input;
        [Tooltip("Işının çıktığı kamera. Boşsa gözden, bakış yönüne atılır.")]
        [SerializeField] private Transform _view;

        private GrabbableBody _held;
        private int _interactFrame = -1;
        private int _punchFrame = -1;

        /// <summary>Yerel oyuncu bir eşya tutuyor mu?</summary>
        public bool IsHolding => _held != null;

        public GrabbableBody Held => _held;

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

            Target = TryFindGrabbable(settings, out var body) ? body : null;
            if (_input.InteractPressedThisFrame && Target != null)
            {
                _interactFrame = Time.frameCount;
                SetHeld(body);
                body.BeginLocalHold(gameObject);
                RequestGrab(body);
            }
        }

        private void UpdateHolding(GrabSettings settings)
        {
            if (!_held.IsSpawned)
            {
                SetHeld(null);
                return;
            }

            var holdPoint = GrabRules.HoldPoint(Eye, Look, settings.HoldDistance);
            if (GrabRules.ShouldDrop(Vector3.Distance(_held.Position, holdPoint), settings.BreakDistance))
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
                    Drop(ThrowMath.ThrowVelocity(Look, _held.Mass, settings), true);
                }
            }
        }

        private void FixedUpdate()
        {
            if (IsOwner && _held != null)
            {
                _held.MoveHeld(GrabRules.HoldPoint(Eye, Look, Config.Grab.HoldDistance));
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
            if (body == null || !body.GrabEnabled)
            {
                return false;
            }

            var localId = LocalConnection != null ? LocalConnection.ClientId : -1;
            return GrabRules.CanGrab(body.Mass, settings.MaxMass, body.IsHeldByOther(localId));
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
