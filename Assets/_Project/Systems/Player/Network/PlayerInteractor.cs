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

        private NetworkObject _focusedObject;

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

            if (_input.InteractPressedThisFrame && _focusedObject != null)
            {
                RequestInteract(_focusedObject);
            }
        }

        private void UpdateFocus()
        {
            var origin = _view != null ? _view.position : _movement.EyePosition;
            var direction = _view != null ? _view.forward : _movement.LookDirection;

            if (Physics.Raycast(origin, direction, out var hit, Config.InteractRange, Config.InteractLayers, QueryTriggerInteraction.Collide)
                && TryGetInteractable(hit.collider, out var nob, out var interactable)
                && interactable.CanInteract(_avatar.Id))
            {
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

        [ServerRpc]
        private void RequestInteract(NetworkObject target)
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
                interactable.Interact(actor);
            }
        }

        private static Vector3 ClosestPoint(NetworkObject target, Vector3 from)
        {
            var collider = target.GetComponentInChildren<Collider>();
            return collider != null ? collider.ClosestPoint(from) : target.transform.position;
        }
    }
}
