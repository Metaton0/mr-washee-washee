using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Player;
using MrWashee.Shared;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MrWashee.Orders
{
    /// <summary>
    /// Tezgahtaki eski bilgisayar (docs/26 §4, docs/21 diegetic). E ile oturulur; oturanın ekranında katalog açılır,
    /// tıklayınca sipariş host'a gider (<see cref="OrdersController.Place"/>). <b>E/Esc</b> kalkar. Bir anda bir kişi oturur
    /// (<see cref="SyncVar{T}"/>); oyuncunun bedeni yerinde kalır.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class OrderTerminal : NetworkBehaviour, IInteractable
    {
        private const int NoOccupant = int.MinValue;

        [SerializeField] private OrdersController _controller;
        [SerializeField] private OrderTerminalView _view;
        [SerializeField] private string _promptKey = "orders.terminal.prompt";

        [Tooltip("Oturan oyuncu sahnede yoksa bu kadar sn sonra kalkmış sayılır.")]
        [Min(0.1f)][SerializeField] private float _presenceCheckSeconds = 1f;

        private readonly SyncVar<int> _occupant = new SyncVar<int>(NoOccupant);

        private readonly MrWashee.Networking.DeskSeat _seat = new MrWashee.Networking.DeskSeat();
        private bool _viewing;
        private int _relockFrames;
        private float _presenceTimer;
        private PlayerAvatar _localAvatar;

        public string PromptKey => _promptKey;

        public bool IsOccupied => _occupant.Value != NoOccupant;

        public bool CanInteract(PlayerId actor) => !IsOccupied && _controller != null;

        public void Interact(PlayerId actor)
        {
            if (IsServerInitialized && !IsOccupied && _controller != null)
            {
                _occupant.Value = actor.Value;
            }
        }

        private void Update()
        {
            if (IsServerInitialized && IsOccupied)
            {
                _presenceTimer += Time.deltaTime;
                if (_presenceTimer >= _presenceCheckSeconds)
                {
                    _presenceTimer = 0f;
                    if (!PlayerPresent(new PlayerId(_occupant.Value)))
                    {
                        _occupant.Value = NoOccupant;
                    }
                }
            }

            if (_relockFrames > 0 && --_relockFrames == 0 && !_viewing)
            {
                // Kalkarken basılan E aynı karede oyuncunun etkileşimine gitmesin: fare bir kare sonra kilitlenir.
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            var mine = _seat.ShouldView(IsOccupied && TryGetLocalPlayer(out var local) && local.Value == _occupant.Value);
            if (mine != _viewing)
            {
                SetViewing(mine);
            }

            if (_viewing)
            {
                MrWashee.Networking.GameStartRules.ClaimEscape(Time.frameCount);
                ReadInput();
            }
        }

        private void LateUpdate()
        {
            if (_viewing && Cursor.lockState != CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void ReadInput()
        {
            var keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
            {
                Leave();
            }
        }

        private void Leave()
        {
            _seat.Leave();
            RpcLeave();
            SetViewing(false); // yerelde hemen; host onaylayınca SyncVar da boşalır
        }

        private void SetViewing(bool viewing)
        {
            _viewing = viewing;
            if (_view == null)
            {
                return;
            }

            if (!viewing)
            {
                _view.Hide();
                _relockFrames = 2;
                return;
            }

            _view.Show(_controller, OnOrderClicked, Leave);
        }

        private void OnOrderClicked(string itemId, bool insured) => RpcOrder(itemId, insured);

        [ServerRpc(RequireOwnership = false)]
        private void RpcLeave(NetworkConnection caller = null)
        {
            if (IsOccupied && Resolve(caller).Value == _occupant.Value)
            {
                _occupant.Value = NoOccupant;
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void RpcOrder(string itemId, bool insured, NetworkConnection caller = null)
        {
            if (_controller == null || !IsOccupied || Resolve(caller).Value != _occupant.Value)
            {
                return;
            }

            var result = _controller.Place(itemId, insured);
            if (caller != null)
            {
                TargetResult(caller, (int)result);
            }
        }

        [TargetRpc]
        private void TargetResult(NetworkConnection _, int result) => _view?.ShowResult((OrderPlaceResult)result);

        private static PlayerId Resolve(NetworkConnection caller) =>
            caller != null ? SessionDirectoryLookup.Resolve(SessionDirectoryLookup.FindDirectory(), caller.ClientId) : default;

        private static bool PlayerPresent(PlayerId player)
        {
            foreach (var avatar in FindObjectsByType<PlayerAvatar>(FindObjectsSortMode.None))
            {
                if (avatar.Id.Equals(player))
                {
                    return true;
                }
            }

            return false;
        }

        private bool TryGetLocalPlayer(out PlayerId id)
        {
            if (_localAvatar == null || !_localAvatar.IsOwner)
            {
                _localAvatar = null;
                foreach (var avatar in FindObjectsByType<PlayerAvatar>(FindObjectsSortMode.None))
                {
                    if (avatar.IsOwner)
                    {
                        _localAvatar = avatar;
                        break;
                    }
                }
            }

            id = _localAvatar != null ? _localAvatar.Id : default;
            return _localAvatar != null;
        }
    }
}
