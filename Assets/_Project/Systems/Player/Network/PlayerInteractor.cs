using System;
using System.Collections.Generic;
using FishNet.Object;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Bakılan nesneyle etkileşim (E). Yerel oyuncu her karede kameradan ışın atar, bakılan
    /// <see cref="IInteractable"/>'ı bulur (ekrandaki ipucu için <see cref="FocusChanged"/>).
    /// E'ye basınca istek host'a gider; host mesafeyi doğrular ve nesneye uygular (docs/08: host otoritedir).
    /// </summary>
    public sealed class PlayerInteractor : NetworkBehaviour
    {
        [SerializeField] private PlayerMovement _movement;
        [SerializeField] private PlayerAvatar _avatar;
        [SerializeField] private PlayerInputReader _input;
        [Tooltip("Işının çıktığı kamera. Boşsa gözden, bakış yönüne atılır.")]
        [SerializeField] private Transform _view;
        [Tooltip("Varsa: eşya tutulurken ya da E tutma/bırakma için kullanıldıysa etkileşim yapılmaz.")]
        [SerializeField] private PlayerGrabber _grabber;

        private static readonly RaycastHit[] Near = new RaycastHit[32];
        private static readonly List<IInteractable> Options = new List<IInteractable>();

        private readonly PressBuffer _press = new PressBuffer();
        private NetworkObject _focusedObject;
        private Vector3 _focusPoint;

        /// <summary>Yerel oyuncunun baktığı etkileşimli nesne; yoksa null.</summary>
        public IInteractable Focused { get; private set; }

        /// <summary>Bakılan nesne değişti (yerel). UI ipucunu buna göre gösterir; null = ipucu yok.</summary>
        public event Action<IInteractable> FocusChanged;

        private PlayerConfig Config => _movement.Config;

        private void Update()
        {
            if (!IsOwner || _input == null || !_input.IsReading)
            {
                SetFocus(null, null);
                _press.Clear();
                return;
            }

            UpdateFocus();

            if (_grabber != null && (_grabber.IsHolding || _grabber.HandledInteractThisFrame))
            {
                _press.Clear();
                return;
            }

            // Hedef nişangâha girmeden hemen önce basılan E kaybolmaz.
            if (_input.InteractPressedThisFrame)
            {
                _press.Press(Time.time, Config.InteractBufferSeconds);
            }

            if (Focused != null && _press.TryUse(Time.time))
            {
                Use();
            }
        }

        private void Use()
        {
            ShowTouch(_focusPoint);
            if (_focusedObject == null)
            {
                Focused.Interact(_avatar.Id); // Yalnızca bu makinede yaşayan nesne (ör. sokaktaki yaya).
            }
            else if (IsServerInitialized)
            {
                ServerInteract(_focusedObject, _focusPoint); // Host'un kendi basışı ağ sırasını beklemez.
            }
            else
            {
                RequestInteract(_focusedObject, _focusPoint);
            }
        }

        private void UpdateFocus()
        {
            var origin = _view != null ? _view.position : _movement.EyePosition;
            var direction = _view != null ? _view.forward : _movement.LookDirection;

            var blocked = PlayerRaycast.TryHit(origin, direction, Config.InteractRange, Config.InteractLayers, QueryTriggerInteraction.Collide, transform, out var hit);
            if (blocked && TryGetInteractable(hit.collider, out var nob, out var interactable))
            {
                _focusPoint = hit.point;
                SetFocus(nob, interactable);
                return;
            }

            if (LocalInteractables.TryFind(origin, direction, blocked ? hit.distance : Config.InteractRange, out interactable, out var point))
            {
                _focusPoint = point;
                SetFocus(null, interactable);
                return;
            }

            if (TryFindNear(origin, direction, out nob, out interactable, out point))
            {
                _focusPoint = point;
                SetFocus(nob, interactable);
                return;
            }

            SetFocus(null, null);
        }

        /// <summary>Nişangâh hedefi az farkla kaçırdıysa: bakılan çizgiye en yakın, önü açık etkileşimli nesne.</summary>
        private bool TryFindNear(Vector3 origin, Vector3 direction, out NetworkObject nob, out IInteractable interactable, out Vector3 point)
        {
            nob = null;
            interactable = null;
            point = default;
            var best = float.MaxValue;
            var count = Physics.SphereCastNonAlloc(origin, Config.InteractAimRadius, direction, Near, Config.InteractRange, Config.InteractLayers, QueryTriggerInteraction.Collide);
            for (var i = 0; i < count; i++)
            {
                var hit = Near[i];
                if (hit.distance <= 0f || hit.collider.transform.IsChildOf(transform) || !TryGetInteractable(hit.collider, out var candidate, out var option))
                {
                    continue;
                }

                var way = hit.point - origin;
                var miss = Vector3.Cross(direction, way).sqrMagnitude;
                if (miss >= best || !IsVisible(origin, way, candidate))
                {
                    continue;
                }

                best = miss;
                nob = candidate;
                interactable = option;
                point = hit.point;
            }

            return interactable != null;
        }

        private bool IsVisible(Vector3 origin, Vector3 way, NetworkObject target) =>
            !PlayerRaycast.TryHit(origin, way.normalized, way.magnitude - 0.01f, Config.InteractLayers, QueryTriggerInteraction.Ignore, transform, out var hit)
            || hit.collider.GetComponentInParent<NetworkObject>() == target;

        private void SetFocus(NetworkObject nob, IInteractable interactable)
        {
            if (ReferenceEquals(interactable, Focused))
            {
                return;
            }

            _focusedObject = nob;
            Focused = interactable;
            FocusChanged?.Invoke(interactable);
        }

        /// <summary>Çarpılan collider'ın ağ nesnesinde şu an kullanılabilen etkileşimli bileşen var mı?</summary>
        private bool TryGetInteractable(Collider collider, out NetworkObject nob, out IInteractable interactable)
        {
            nob = collider.GetComponentInParent<NetworkObject>();
            interactable = nob != null ? Usable(nob, _avatar.Id) : null;
            return interactable != null;
        }

        /// <summary>
        /// Bir nesnede birden çok etkileşim olabilir (müşteri: masadayken suçla, ayaktayken konuş); şu an yapılabilen ilki seçilir.
        /// </summary>
        private static IInteractable Usable(NetworkObject target, PlayerId actor)
        {
            target.GetComponents(Options);
            foreach (var option in Options)
            {
                if (option.CanInteract(actor))
                {
                    return option;
                }
            }

            return null;
        }

        /// <param name="lookPoint">Bakılan nokta: yalnızca karakterin elinin gideceği yer, kurala karışmaz.</param>
        [ServerRpc]
        private void RequestInteract(NetworkObject target, Vector3 lookPoint) => ServerInteract(target, lookPoint);

        private void ServerInteract(NetworkObject target, Vector3 lookPoint)
        {
            if (target == null || !target.IsSpawned)
            {
                return;
            }

            var closest = ClosestPoint(target, _movement.EyePosition);
            if (!InteractionReach.IsWithinReach(_movement.EyePosition, closest, Config.InteractRange, Config.HostReachTolerance))
            {
                return;
            }

            var actor = _avatar.Id;
            var interactable = Usable(target, actor);
            if (interactable != null)
            {
                RpcTouch(InteractionReach.IsWithinReach(_movement.EyePosition, lookPoint, Config.InteractRange, Config.HostReachTolerance) ? lookPoint : closest);
                interactable.Interact(actor);
            }
        }

        /// <summary>Öteki oyuncular karakterin elini kullanılan nesneye uzattığını görür (yalnızca görünüş).</summary>
        [ObserversRpc(ExcludeOwner = true)]
        private void RpcTouch(Vector3 point) => ShowTouch(point);

        private void ShowTouch(Vector3 point)
        {
            if (_avatar.Character != null)
            {
                _avatar.Character.Touch(point);
            }
        }

        private static Vector3 ClosestPoint(NetworkObject target, Vector3 from)
        {
            var collider = target.GetComponentInChildren<Collider>();
            return collider != null ? collider.ClosestPoint(from) : target.transform.position;
        }
    }
}
