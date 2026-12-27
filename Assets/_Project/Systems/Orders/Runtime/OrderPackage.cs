using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Player;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Orders
{
    /// <summary>
    /// Kargo paketi (docs/26 §4): fiziksel kutu, <see cref="GrabbableBody"/> ile taşınır ve fırlatılır; E'ye basınca açılır, basılı tutunca ele alınır.
    /// Hırsız kaptığında kutu kinematik olur ve her makinede onun iki elinin arasında durur, düşünce yeniden tutulabilir.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class OrderPackage : NetworkBehaviour, IInteractable, ICarryByHold
    {
        [SerializeField] private GrabbableBody _grab;
        [SerializeField] private string _promptKey = "orders.package.open";

        private readonly SyncVar<int> _orderId = new SyncVar<int>(0);
        private readonly SyncVar<NetworkObject> _carrier = new SyncVar<NetworkObject>();
        private readonly SyncVar<bool> _carried = new SyncVar<bool>(false);

        private OrdersController _controller;
        private OrderHands _hands;

        public int OrderId => _orderId.Value;

        public bool IsCarried => _carried.Value;

        /// <summary>Bir oyuncu elinde tutuyor mu?</summary>
        public bool IsHeld => _grab != null && _grab.HolderClientId >= 0;

        public string PromptKey => _promptKey;

        private void Awake()
        {
            _grab = _grab != null ? _grab : GetComponent<GrabbableBody>();
            _carried.OnChange += OnCarriedChanged;
        }

        private void OnDestroy()
        {
            _carried.OnChange -= OnCarriedChanged;
        }

        /// <summary>Host: doğduktan sonra siparişe bağlar.</summary>
        public void Setup(OrdersController controller, int orderId)
        {
            _controller = controller;
            _orderId.Value = orderId;
        }

        public bool CanInteract(PlayerId actor) => !_carried.Value;

        public void Interact(PlayerId actor)
        {
            if (IsServerInitialized && !_carried.Value && _controller != null)
            {
                _controller.OpenPackage(this);
            }
        }

        /// <summary>Host: hırsız kaptı.</summary>
        [Server]
        public void AttachTo(OrderNpc carrier)
        {
            _carrier.Value = carrier.NetworkObject;
            if (_grab != null && _grab.HolderClientId >= 0)
            {
                _grab.ServerReclaim();
            }

            _carried.Value = true;
            Apply(true);
        }

        /// <summary>Host: hırsız düşürdü; kutu yeniden fiziksel ve tutulabilir.</summary>
        [Server]
        public void Detach()
        {
            _carrier.Value = null;
            _carried.Value = false;
            Apply(false);
        }

        private void Update()
        {
            if (!IsServerInitialized || _controller == null)
            {
                return;
            }

            if (_carried.Value)
            {
                if (_carrier.Value == null)
                {
                    Detach();
                }

                return;
            }

            if (IsHeld)
            {
                _controller.PackagePickedUp(this);
            }
        }

        private void LateUpdate()
        {
            if (!_carried.Value || _carrier.Value == null)
            {
                _hands = null;
                return;
            }

            _hands = _hands != null ? _hands : _carrier.Value.GetComponent<OrderHands>();
            if (_hands != null && _hands.Holds)
            {
                transform.SetPositionAndRotation(_hands.Box.position, _hands.Box.rotation);
            }
        }

        private void OnCarriedChanged(bool previous, bool next, bool asServer)
        {
            if (!asServer && IsServerStarted)
            {
                return;
            }

            Apply(next);
        }

        private void Apply(bool carried)
        {
            if (_grab == null)
            {
                return;
            }

            _grab.GrabEnabled = !carried;
            _grab.PhysicsEnabled = !carried;
        }
    }
}
