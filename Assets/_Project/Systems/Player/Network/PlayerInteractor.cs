using System;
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
                return;
            }

            UpdateFocus();

            var grabberUsesInteract = _grabber != null && (_grabber.IsHolding || _grabber.HandledInteractThisFrame);
            if (_input.InteractPressedThisFrame && _focusedObject != null && !grabberUsesInteract)
            {
                ShowTouch(_focusPoint);
                RequestInteract(_focusedObject, _focusPoint);
            }
        }

        private void UpdateFocus()
        {
            var origin = _view != null ? _view.position : _movement.EyePosition;
            var direction = _view != null ? _view.forward : _movement.LookDirection;

            if (PlayerRaycast.TryHit(origin, direction, Config.InteractRange, Config.InteractLayers, QueryTriggerInteraction.Collide, transform, out var hit)
                && TryGetInteractable(hit.collider, out var nob, out var interactable)
                && interactable.CanInteract(_avatar.Id))
            {
                _focusPoint = hit.point;
                SetFocus(nob, interactable);
                return;
            }

            SetFocus(null, null);
        }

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

        /// <summary>Çarpılan collider'ın ağ nesnesinde etkileşimli bileşen var mı?</summary>
        private static bool TryGetInteractable(Collider collider, out NetworkObject nob, out IInteractable interactable)
        {
            nob = collider.GetComponentInParent<NetworkObject>();
            interactable = null;
            return nob != null && nob.TryGetComponent(out interactable);
        }

        /// <param name="lookPoint">Bakılan nokta: yalnızca karakterin elinin gideceği yer, kurala karışmaz.</param>
        [ServerRpc]
        private void RequestInteract(NetworkObject target, Vector3 lookPoint)
        {
            if (target == null || !target.IsSpawned || !target.TryGetComponent<IInteractable>(out var interactable))
            {
                return;
            }

            var closest = ClosestPoint(target, _movement.EyePosition);
            if (!InteractionReach.IsWithinReach(_movement.EyePosition, closest, Config.InteractRange, Config.HostReachTolerance))
            {
                return;
            }

            var actor = _avatar.Id;
            if (interactable.CanInteract(actor))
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
