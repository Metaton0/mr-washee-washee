using System;
using FishNet.Managing;
using FishNet.Transporting;
using MrWashee.Shared;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace MrWashee.Networking
{
    /// <summary>
    /// Lobi akışını bağlar: Steam lobisi, FishNet bağlantısı ve oturum (<see cref="SessionCoordinator"/>).
    /// Mantık düz C# sınıflarında; burası yalnızca birbirine bağlar. Oyun durumunu yalnızca host değiştirir.
    /// </summary>
    public sealed class LobbyController : MonoBehaviour
    {
        [SerializeField] private SteamConfig _config;
        [SerializeField] private NetworkManager _networkManager;
        [SerializeField] private LobbyView _view;
        [SerializeField] private string _mainMenuScene = "MainMenu";

        /// <summary>Oturum olaylarının (<c>PlayerJoined</c>, <c>PlayerLeft</c>, <c>HostDisconnected</c>) yayınlandığı yol.</summary>
        public EventBus Bus { get; } = new EventBus();

        private SteamLobbyService _lobby;
        private SessionCoordinator _session;
        private FishNetBackend _backend;
        private SessionRules _rules;
        private bool _isHost;
        private IDisposable _hostLostSubscription;
        private FishNetSaveChannel _saveChannel;

        private void Start()
        {
            _view.ShowMenu();
            _view.BackToMenuClicked += BackToMainMenu;
            if (!SteamManager.Initialized)
            {
                _view.SetSteamAvailable(false);
                _view.ShowError(LobbyError.SteamUnavailable);
                return;
            }

            _rules = _config.CreateRules();
            _lobby = new SteamLobbyService(_rules, _config.CreateFilter());
            _lobby.Entered += OnLobbyEntered;
            _lobby.Failed += OnLobbyFailed;
            _lobby.JoinRequested += JoinLobby;
            _lobby.ListReceived += _view.SetList;
            _lobby.MembersChanged += OnMembersChanged;

            _view.HostClicked += OnHostClicked;
            _view.RefreshClicked += OnRefreshClicked;
            _view.InviteClicked += _lobby.InviteFriends;
            _view.LeaveClicked += Leave;
            _view.JoinClicked += JoinLobby;

            _hostLostSubscription = Bus.Subscribe<HostDisconnected>(_ => OnHostLost());
            Bus.Subscribe<PlayerJoined>(_ => OnMembersChanged());
            Bus.Subscribe<PlayerLeft>(_ => OnMembersChanged());

            if (LobbyBrowser.TryGetConnectLobby(Environment.GetCommandLineArgs(), out var lobbyId))
            {
                JoinLobby(lobbyId);
            }
        }

        private void Update()
        {
            var keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            var inLobby = _lobby != null && _lobby.CurrentLobbyId != 0;
            if (LobbyEscape.Resolve(inLobby) == LobbyEscapeAction.LeaveLobby)
            {
                Leave();
            }
            else
            {
                BackToMainMenu();
            }
        }

        private void OnDestroy()
        {
            _hostLostSubscription?.Dispose();
            SaveTransfer?.Dispose();
            _saveChannel?.Dispose();
            _session?.Dispose();
            _backend?.Dispose();
            _lobby?.Dispose();
        }

        private void OnHostClicked()
        {
            _view.SetStatus("lobby.status.connecting");
            _lobby.Create();
        }

        private void OnRefreshClicked()
        {
            _view.SetStatus("lobby.status.connecting");
            _lobby.RequestList();
        }

        private void JoinLobby(ulong lobbyId)
        {
            _view.SetStatus("lobby.status.connecting");
            _lobby.Join(lobbyId);
        }

        private void OnLobbyEntered(ulong lobbyId, ulong hostSteamId)
        {
            _isHost = _lobby.IsOwner;
            _backend = new FishNetBackend(_networkManager);
            _session = new SessionCoordinator(_rules, Bus, _backend, _lobby.IsMember);

            var transport = _networkManager.TransportManager.Transport;
            transport.SetClientAddress(hostSteamId.ToString());

            if (_isHost)
            {
                _session.StartHosting(hostSteamId);
                Directory = SessionDirectory.For(_session, _backend);
                transport.SetMaximumClients(_rules.MaxPlayers);
                _networkManager.ServerManager.StartConnection();
            }
            else
            {
                _session.StartAsClient();
            }

            _networkManager.ClientManager.StartConnection();
            _view.ShowLobby(_isHost, _lobby.MemberCount, _rules.MaxPlayers);
        }

        /// <summary>
        /// Oturum açıkken kayıt taşımayı bağlar: host <c>Save</c>'in baytlarını verir, istemci gelen baytları saklar.
        /// <c>Save</c> sistemi (#25) oturum başladıktan sonra çağırır.
        /// </summary>
        public SaveBlobTransfer AttachSave(ISaveBlobSource source, ISaveBlobStore store)
        {
            if (_session == null)
            {
                throw new InvalidOperationException("Önce bir oturum başlamalı.");
            }

            SaveTransfer?.Dispose();
            _saveChannel ??= new FishNetSaveChannel(_networkManager);
            SaveTransfer = new SaveBlobTransfer(source, store, _saveChannel, _isHost, _config.MaxSaveBytes);
            return SaveTransfer;
        }

        /// <summary>
        /// Host: bağlantı numarası → oturum oyuncusu (<see cref="ISessionDirectory"/>). Oturum yokken ya da istemcide null.
        /// Player ve Roles bunu istemci isteklerini doğru oyuncuya bağlamak için kullanır.
        /// </summary>
        public ISessionDirectory Directory { get; private set; }

        /// <summary>Kayıt taşıma; <see cref="AttachSave"/> çağrılana kadar null.</summary>
        public SaveBlobTransfer SaveTransfer { get; private set; }

        private void OnLobbyFailed(LobbyError error)
        {
            _view.ShowMenu();
            _view.ShowError(error);
        }

        private void OnMembersChanged()
        {
            if (_lobby.CurrentLobbyId != 0)
            {
                _view.UpdateMembers(_lobby.MemberCount, _rules.MaxPlayers);
            }
        }

        private void Leave()
        {
            Shutdown();
            _view.ShowMenu();
        }

        private void OnHostLost()
        {
            Shutdown();
            _view.ShowHostLost();
        }

        private void Shutdown()
        {
            _backend?.MarkLeaving();
            if (_networkManager.IsClientStarted)
            {
                _networkManager.ClientManager.StopConnection();
            }

            if (_networkManager.IsServerStarted)
            {
                _networkManager.ServerManager.StopConnection(true);
            }

            SaveTransfer?.Dispose();
            _saveChannel?.Dispose();
            SaveTransfer = null;
            _saveChannel = null;
            _session?.Dispose();
            _backend?.Dispose();
            _session = null;
            _backend = null;
            Directory = null;
            _lobby.Leave();
        }

        private void BackToMainMenu() => SceneManager.LoadScene(_mainMenuScene);
    }
}
