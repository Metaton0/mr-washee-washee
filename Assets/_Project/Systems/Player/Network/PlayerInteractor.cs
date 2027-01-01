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
    /// Seçenekli nesnede (<see cref="IChoiceInteractable"/>) E önce listeyi açar (<see cref="Menu"/>), host'a seçim gider.
    /// Hem açılan hem taşınan eşyada (<see cref="ICarryByHold"/>) kısa basış açar, uzun basış ele alır.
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
        private readonly TapOrHold _tap = new TapOrHold();
        private readonly List<InteractionChoice> _choices = new List<InteractionChoice>();
        private IChoiceInteractable _asked;
        private NetworkObject _askedObject;
        private float _askedSeenAt;
        private NetworkObject _focusedObject;
        private Vector3 _focusPoint;

        /// <summary>Yerel oyuncunun baktığı etkileşimli nesne; yoksa null.</summary>
        public IInteractable Focused { get; private set; }

        /// <summary>Açık seçenek listesi (yerel); arayüz çizer.</summary>
        public ChoiceMenu Menu { get; } = new ChoiceMenu();

        /// <summary>Açık listenin sahibi; liste kapalıysa null.</summary>
        public Transform Asked => Menu.IsOpen && _askedObject != null ? _askedObject.transform : null;

        /// <summary>Bakılan etkileşimli ağ nesnesi; yoksa null.</summary>
        public Transform FocusedObject => Focused != null && _focusedObject != null ? _focusedObject.transform : null;

        /// <summary>Bakılan nesnede E'yi basılı tutunca ele alınacak eşya; yoksa null.</summary>
        public GrabbableBody CarryTarget { get; private set; }

        /// <summary>Elinde içki var ve baktığı yerde E'nin başka işi yok: E içkiyi bırakır.</summary>
        public bool CanPutDown => Focused == null && _avatar != null && HandItems.Of(_avatar.Id.Value).Length > 0
            && (_grabber == null || (!_grabber.IsHolding && _grabber.Target == null));

        /// <summary>Bakılan nesne değişti (yerel). UI ipucunu buna göre gösterir; null = ipucu yok.</summary>
        public event Action<IInteractable> FocusChanged;

        private PlayerConfig Config => _movement.Config;

        private void Update()
        {
            if (!IsOwner || _input == null || !_input.IsReading)
            {
                SetFocus(null, null);
                CloseMenu();
                _press.Clear();
                _tap.Cancel();
                return;
            }

            UpdateFocus();
            if (Menu.IsOpen)
            {
                UpdateMenu();
                return;
            }

            if (_grabber != null && (_grabber.IsHolding || _grabber.HandledInteractThisFrame))
            {
                _press.Clear();
                _tap.Cancel();
                return;
            }

            // Hedef nişangâha girmeden hemen önce basılan E kaybolmaz.
            if (_input.InteractPressedThisFrame)
            {
                if (CanPutDown)
                {
                    HandItems.AskPutDown();
                    return;
                }

                _press.Press(Time.time, Config.InteractBufferSeconds);
            }

            if (_tap.IsPending)
            {
                FinishPress(_tap.Tick(_input.InteractHeld, Time.time, Config.HoldToCarrySeconds));
            }
            else if (Focused != null && _press.TryUse(Time.time))
            {
                if (CarryTarget != null)
                {
                    _tap.Press(Time.time);
                }
                else if (!TryOpenMenu())
                {
                    Use();
                }
            }
        }

        private void FinishPress(PressKind kind)
        {
            if (Focused == null || CarryTarget == null)
            {
                _tap.Cancel(); // Basarken bakışını çevirdi.
            }
            else if (kind == PressKind.Tap)
            {
                Use();
            }
            else if (kind == PressKind.Hold)
            {
                _grabber.TryTake(CarryTarget);
            }
        }

        private bool TryOpenMenu()
        {
            if (!(Focused is IChoiceInteractable asked) || _focusedObject == null)
            {
                return false;
            }

            asked.GetChoices(_avatar.Id, _choices);
            var seconds = asked is ITimedChoices timed ? timed.ChoiceSeconds(_avatar.Id) : 0f;
            if (!Menu.Open(_choices, Time.time, seconds))
            {
                return false;
            }

            _asked = asked;
            _askedObject = _focusedObject;
            _askedSeenAt = Time.time;
            _input.EnableSlots(true);
            if (_grabber != null)
            {
                _grabber.Paused = true;
            }

            return true;
        }

        private void UpdateMenu()
        {
            if (ReferenceEquals(Focused, _asked))
            {
                _askedSeenAt = Time.time;
            }

            if (_askedObject == null || !_askedObject.IsSpawned || !_asked.CanInteract(_avatar.Id)
                || Time.time - _askedSeenAt > Config.ChoiceKeepSeconds)
            {
                CloseMenu();
                return;
            }

            _asked.GetChoices(_avatar.Id, _choices);
            Menu.Refresh(_choices);
            Menu.Move(-_input.ScrollStep);
            if (Menu.TryPick(_input.SlotPressedThisFrame, out var choice)
                || (_input.InteractPressedThisFrame && Menu.TryPickHighlighted(Time.time, Config.ChoiceGuardSeconds, out choice)))
            {
                Choose(_askedObject, choice);
                CloseMenu();
            }
            else if (Menu.TryExpire(Time.time))
            {
                Expire(_askedObject);
            }
        }

        private void Expire(NetworkObject target)
        {
            if (IsServerInitialized)
            {
                ServerExpire(target);
            }
            else
            {
                RequestExpire(target);
            }
        }

        private void Choose(NetworkObject target, int choice)
        {
            if (IsServerInitialized)
            {
                ServerChoose(target, choice);
            }
            else
            {
                RequestChoose(target, choice);
            }
        }

        private void CloseMenu()
        {
            if (!Menu.IsOpen && _asked == null)
            {
                return;
            }

            Menu.Close();
            _asked = null;
            _askedObject = null;
            _input.EnableSlots(false);
            if (_grabber != null)
            {
                _grabber.Paused = false;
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
            var carried = interactable is ICarryByHold ? interactable as Component : null;
            CarryTarget = carried != null && _grabber != null ? carried.GetComponent<GrabbableBody>() : null;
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

        [ServerRpc]
        private void RequestChoose(NetworkObject target, int choice) => ServerChoose(target, choice);

        [ServerRpc]
        private void RequestExpire(NetworkObject target) => ServerExpire(target);

        private void ServerExpire(NetworkObject target)
        {
            if (CanReach(target, out _) && Usable(target, _avatar.Id) is ITimedChoices asked)
            {
                asked.ChoicesExpired(_avatar.Id);
            }
        }

        private void ServerChoose(NetworkObject target, int choice)
        {
            if (CanReach(target, out _) && Usable(target, _avatar.Id) is IChoiceInteractable asked)
            {
                asked.Choose(_avatar.Id, choice);
            }
        }

        private bool CanReach(NetworkObject target, out Vector3 closest)
        {
            closest = default;
            if (target == null || !target.IsSpawned)
            {
                return false;
            }

            closest = ClosestPoint(target, _movement.EyePosition);
            return InteractionReach.IsWithinReach(_movement.EyePosition, closest, Config.InteractRange, Config.HostReachTolerance);
        }

        private void ServerInteract(NetworkObject target, Vector3 lookPoint)
        {
            if (!CanReach(target, out var closest))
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
