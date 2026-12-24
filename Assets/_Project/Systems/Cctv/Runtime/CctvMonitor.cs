using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Customers;
using MrWashee.Player;
using MrWashee.Shared;
using MrWashee.Tables;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MrWashee.Cctv
{
    /// <summary>
    /// CCTV monitörü (docs/21 "CCTV monitörü", docs/11 "CCTV", #23). CCTV alındıysa hile tespitçisi (rol boşsa herkes)
    /// E ile oturur; ekran o oyuncuda kameranın görüntüsüne geçer. <b>1/2/3</b> ya da <b>A/D</b> kamera değiştirir,
    /// <b>sol tık</b> kişiyi işaretler, <b>E/Esc</b> kalkar. Host, açık kameranın gördüğü işaretleri
    /// <see cref="CheatingController.ScanCamera"/> ile kaydeder; işaretleme <see cref="CheatingController.Mark"/>.
    /// </summary>
    /// <remarks>
    /// Oturan ve açık kamera <see cref="SyncVar{T}"/> ile herkese gider; görüntü yalnızca oturanın ekranına çizilir
    /// (kamera yüksek derinlikle oyuncu kamerasının üstüne). Oyuncunun bedeni yerinde kalır (docs/21).
    /// Öneri: kamerada bulanıklık ve masa altı telefonun daha net görünmesi (docs/11) görsel stil seçilince.
    /// </remarks>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class CctvMonitor : NetworkBehaviour, IInteractable
    {
        private const int NoOccupant = int.MinValue;

        [SerializeField] private CctvConfig _config;
        [SerializeField] private CheatingController _cheating;

        [Tooltip("Kameralar, sırasıyla 1/2/3 (kapalı durur; oturanın ekranında açılır).")]
        [SerializeField] private Camera[] _cameras = new Camera[0];

        [Tooltip("Kamera adlarının metin anahtarları (UI tablosu), kamera sırasıyla.")]
        [SerializeField] private string[] _cameraNameKeys = new string[0];

        [Tooltip("CCTV alınınca yanan monitör ekranı (greybox).")]
        [SerializeField] private GameObject _screenOn;

        [SerializeField] private CctvScreenView _view;

        [SerializeField] private string _promptKey = "cctv.prompt.sit";

        [Tooltip("Sol tıkta kameradan ışın uzunluğu (m).")]
        [Min(1f)] [SerializeField] private float _pickDistance = 30f;

        private readonly SyncVar<int> _occupant = new SyncVar<int>(NoOccupant);
        private readonly SyncVar<int> _cameraIndex = new SyncVar<int>(0);

        private CctvDesk _desk;
        private IUpgradeState _upgrades;
        private MrWashee.Venue.PowerController _power;
        private float _scanTimer;
        private readonly MrWashee.Networking.DeskSeat _seat = new MrWashee.Networking.DeskSeat();
        private bool _viewing;
        private int _shownCamera = -1;
        private int _relockFrames;
        private PlayerAvatar _localAvatar;

        public string PromptKey => _promptKey;

        public bool IsOccupied => _occupant.Value != NoOccupant;

        public int CameraIndex => _cameraIndex.Value;

        public int CameraCount => _cameras.Length;

        private void Awake()
        {
            _desk = new CctvDesk(Mathf.Max(1, _cameras.Length));
            foreach (var cam in _cameras)
            {
                if (cam != null)
                {
                    cam.enabled = false;
                }
            }

            if (_screenOn != null)
            {
                _screenOn.SetActive(false);
            }
        }

        public bool CanInteract(PlayerId actor) => !IsOccupied && Owned() && Allowed(actor);

        public void Interact(PlayerId actor)
        {
            if (!IsServerInitialized)
            {
                return;
            }

            if (_desk.TrySit(actor, Owned(), Allowed(actor)))
            {
                Push();
            }
        }

        private void Update()
        {
            var owned = Owned();
            if (_screenOn != null && _screenOn.activeSelf != owned)
            {
                _screenOn.SetActive(owned);
            }

            if (IsServerInitialized)
            {
                HostTick(owned);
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
                ShowCamera(_cameraIndex.Value);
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

        private void HostTick(bool owned)
        {
            if (!_desk.IsOccupied)
            {
                return;
            }

            _scanTimer += Time.deltaTime;
            if (_config == null || _scanTimer < _config.SightCheckSeconds)
            {
                return;
            }

            _scanTimer = 0f;
            if (!owned || !PlayerPresent(_desk.Occupant))
            {
                _desk.Clear();
                Push();
                return;
            }

            if (_cheating == null)
            {
                return;
            }

            var cam = CameraAt(_desk.CameraIndex);
            if (cam != null)
            {
                _cheating.ScanCamera(cam.transform.position, cam.transform.forward, _config.SightRange, _config.SightHalfAngle);
            }
        }

        private void ReadInput()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            if (keyboard != null)
            {
                if (keyboard.eKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame)
                {
                    _seat.Leave();
                    RpcLeave();
                    SetViewing(false); // yerelde hemen; host onaylayınca SyncVar da boşalır
                    return;
                }

                if (keyboard.digit1Key.wasPressedThisFrame) RpcSelect(0);
                else if (keyboard.digit2Key.wasPressedThisFrame) RpcSelect(1);
                else if (keyboard.digit3Key.wasPressedThisFrame) RpcSelect(2);
                else if (keyboard.aKey.wasPressedThisFrame) RpcStep(-1);
                else if (keyboard.dKey.wasPressedThisFrame) RpcStep(1);
            }

            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                TryPick(mouse.position.ReadValue());
            }
        }

        private void TryPick(Vector2 screenPoint)
        {
            var cam = CameraAt(_cameraIndex.Value);
            if (cam == null)
            {
                return;
            }

            var ray = cam.ScreenPointToRay(screenPoint);
            if (!Physics.Raycast(ray, out var hit, _pickDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                _view?.ShowStatus("cctv.status.nothing");
                return;
            }

            var agent = hit.collider.GetComponentInParent<CustomerAgent>();
            if (agent == null || agent.NetworkObject == null)
            {
                _view?.ShowStatus("cctv.status.nothing");
                return;
            }

            RpcMark(agent.NetworkObject);
        }

        [ServerRpc(RequireOwnership = false)]
        private void RpcLeave(NetworkConnection caller = null)
        {
            if (_desk.Leave(Resolve(caller)))
            {
                Push();
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void RpcSelect(int index, NetworkConnection caller = null)
        {
            if (_desk.SelectCamera(Resolve(caller), index))
            {
                Push();
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void RpcStep(int delta, NetworkConnection caller = null)
        {
            if (_desk.StepCamera(Resolve(caller), delta))
            {
                Push();
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void RpcMark(NetworkObject target, NetworkConnection caller = null)
        {
            if (!_desk.IsWatching(Resolve(caller)) || _config == null || _cheating == null || target == null
                || !target.TryGetComponent<CustomerAgent>(out var agent))
            {
                return;
            }

            var marked = _cheating.Mark(agent.CustomerId, _config.MarkWindowSeconds, _config.MarkSeconds);
            if (caller != null)
            {
                TargetMarkResult(caller, marked);
            }
        }

        [TargetRpc]
        private void TargetMarkResult(NetworkConnection _, bool marked) =>
            _view?.ShowStatus(marked ? "cctv.status.marked" : "cctv.status.not_seen");

        private void Push()
        {
            _occupant.Value = _desk.IsOccupied ? _desk.Occupant.Value : NoOccupant;
            _cameraIndex.Value = _desk.CameraIndex;
        }

        private void SetViewing(bool viewing)
        {
            _viewing = viewing;
            if (!viewing)
            {
                ShowCamera(-1);
                _view?.Hide();
                _relockFrames = 2;
                return;
            }

            _view?.Show();
        }

        private void ShowCamera(int index)
        {
            if (index == _shownCamera)
            {
                return;
            }

            _shownCamera = index;
            for (var i = 0; i < _cameras.Length; i++)
            {
                if (_cameras[i] != null)
                {
                    _cameras[i].enabled = i == index;
                }
            }

            if (index >= 0)
            {
                var key = index < _cameraNameKeys.Length ? _cameraNameKeys[index] : null;
                _view?.ShowCamera(index, _cameras.Length, key);
            }
        }

        private Camera CameraAt(int index) => index >= 0 && index < _cameras.Length ? _cameras[index] : null;

        private bool Owned()
        {
            if (_upgrades == null && Time.frameCount % 30 == 0) // sahne taraması; bulunana kadar seyrek
            {
                foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
                {
                    if (behaviour is IUpgradeState state)
                    {
                        _upgrades = state;
                        break;
                    }
                }
            }

            if (_power == null && Time.frameCount % 30 == 0)
            {
                _power = FindAnyObjectByType<MrWashee.Venue.PowerController>();
            }

            // Elektrik kesikken ekran kapalıdır, oturan kalkar (docs/30, öneri).
            return _upgrades != null && _upgrades.Owns(UpgradeIds.Cctv) && (_power == null || _power.IsOn);
        }

        private bool Allowed(PlayerId actor)
        {
            return true; // Rol kilidi yok (docs/02, karar Ferhat 2026-12-19): herkes yapabilir.
        }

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
