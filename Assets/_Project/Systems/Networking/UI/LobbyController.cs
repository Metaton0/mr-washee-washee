using System;
using System.Collections;
using FishNet.Managing;
using FishNet.Managing.Scened;
using FishNet.Transporting;
using MrWashee.Shared;
using UnityEngine;
using UnityEngine.InputSystem;
using UnitySceneManager = UnityEngine.SceneManagement.SceneManager;

namespace MrWashee.Networking
{
    /// <summary>
    /// Lobi akışını bağlar: Steam lobisi, FishNet bağlantısı ve oturum (<see cref="SessionCoordinator"/>).
    /// Mantık düz C# sınıflarında; burası yalnızca birbirine bağlar. Oyun durumunu yalnızca host değiştirir.
    /// </summary>
    public sealed class LobbyController : MonoBehaviour, ISessionDirectoryProvider
    {
        [SerializeField] private SteamConfig _config;
        [SerializeField] private NetworkManager _networkManager;
        [SerializeField] private LobbyView _view;
        [SerializeField] private string _mainMenuScene = "MainMenu";
        [Tooltip("\"Oyunu başlat\" ile tüm oyunculara additive yüklenen mekan sahnesi.")]
        [SerializeField] private string _venueScene = "Venue";
        [Tooltip("Host oturumu açınca global doğan ağ servisleri (rol servisi vb.).")]
        [SerializeField] private SessionServicesConfig _services;
        [Tooltip("Mekana geçince kapanan lobi kamerası.")]
        [SerializeField] private Camera _lobbyCamera;
        [Tooltip("Yalnızca Editor: Steam'siz yerel çok oyunculu deneme (Multiplayer Play Mode). Build'de etkisiz.")]
        [SerializeField] private LocalMultiplayerTestConfig _localTest;

        /// <summary>Oturum olaylarının (<c>PlayerJoined</c>, <c>PlayerLeft</c>, <c>HostDisconnected</c>) yayınlandığı yol.</summary>
        public EventBus Bus { get; } = new EventBus();

        private SteamLobbyService _lobby;
        private SessionCoordinator _session;
        private FishNetBackend _backend;
        private SessionRules _rules;
        private bool _isHost;
        private IDisposable _hostLostSubscription;
        private FishNetSaveChannel _saveChannel;
        private bool _inGame;
        private bool _ownClientLost;
        private LocalTestRole _localRole;
        private bool _cursorWasFree = true;

        private void Start()
        {
            _view.ShowMenu();
            _view.BackToMenuClicked += BackToMainMenu;
            _view.StartGameClicked += StartGame;
            _localRole = LocalMultiplayerTest.CurrentRole(_localTest, SteamManager.Initialized);
            if (_localRole != LocalTestRole.None)
            {
                Debug.Log($"[LobbyController] Yerel çok oyunculu deneme: {_localRole} ({_localTest.Address}:{_localTest.Port}, Tugboat).", this);
                StartCoroutine(StartLocalSession());
                return;
            }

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

        private void LateUpdate()
        {
            if (_ownClientLost)
            {
                _ownClientLost = false;
                OnOwnClientLost();
                return;
            }

            var keyboard = Keyboard.current;
            var cursorWasFree = _cursorWasFree;
            _cursorWasFree = Cursor.lockState != CursorLockMode.Locked;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            if (_inGame)
            {
                // Pencereler Update içinde kapanırken bu kareyi işaretler.
                if (!GameMenu.Present && GameStartRules.ShouldLeaveOnEscape(_inGame, cursorWasFree, Time.frameCount))
                {
                    Shutdown();
                    BackToMainMenu();
                }

                return;
            }

            var inLobby = (_lobby != null && _lobby.CurrentLobbyId != 0) || (_localRole != LocalTestRole.None && _session != null);
            if (LobbyEscape.Resolve(inLobby) == LobbyEscapeAction.LeaveLobby)
            {
                Leave();
            }
            else
            {
                BackToMainMenu();
            }
        }

        private void OnMenuLeave()
        {
            if (_inGame)
            {
                Shutdown();
                BackToMainMenu();
            }
        }

        private void OnDestroy()
        {
            GameMenu.LeaveRequested -= OnMenuLeave;
            UnsubscribeNetwork();
            _hostLostSubscription?.Dispose();
            SaveTransfer?.Dispose();
            _saveChannel?.Dispose();
            _session?.Dispose();
            _backend?.Dispose();
            _lobby?.Dispose();
            NetworkLoadedScenes.Clear();
            if (_networkManager != null)
            {
                // Yönetici sahneler arası yaşar; kalırsa FishNet bir sonraki lobinin yöneticisini siler, lobi kurulamaz.
                Destroy(_networkManager.gameObject);
            }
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
            _networkManager.SceneManager.OnLoadEnd += OnSceneLoadEnd;
            SubscribeOwnClient();

            if (_isHost)
            {
                _session.StartHosting(hostSteamId);
                Directory = SessionDirectory.For(_session, _backend);
                transport.SetMaximumClients(_rules.MaxPlayers);
                _networkManager.ServerManager.OnServerConnectionState += OnServerConnectionState;
                _networkManager.ServerManager.StartConnection();
            }
            else
            {
                _session.StartAsClient();
            }

            _networkManager.ClientManager.StartConnection();
            _view.ShowLobby(_isHost, _lobby.MemberCount, _rules.MaxPlayers);
            _view.SetStartAvailable(_isHost, OwnClientReady);
        }

        /// <summary>
        /// Editor'de yerel deneme: Lobby'deki Steam'li yöneticinin yerine Tugboat'lu olanı koyar; host oturumu açar ya da
        /// istemci olarak 127.0.0.1'e (host açılana kadar yeniden deneyerek) katılır. Sonrası Steam akışıyla aynı.
        /// </summary>
        private IEnumerator StartLocalSession()
        {
            _view.SetStatus("lobby.status.connecting");
            if (_localTest.LocalNetworkRoot != null)
            {
                // FishNet aynı anda iki yöneticiye izin vermez: eskisini hemen kaldır, Tugboat'lu olanı koy.
                DestroyImmediate(_networkManager.gameObject);
                _networkManager = Instantiate(_localTest.LocalNetworkRoot).GetComponent<NetworkManager>();
            }

            _rules = _config.CreateRules();
            _isHost = _localRole == LocalTestRole.Host;
            var transport = _networkManager.TransportManager.Transport;
            transport.SetClientAddress(_localTest.Address);
            transport.SetPort(_localTest.Port);
            _networkManager.SceneManager.OnLoadEnd += OnSceneLoadEnd;
            SubscribeOwnClient();

            if (_isHost)
            {
                _backend = new FishNetBackend(_networkManager, keyByConnectionId: true);
                _session = new SessionCoordinator(_rules, Bus, _backend);
                _session.StartHosting(LocalTestRules.HostKey);
                Directory = SessionDirectory.For(_session, _backend);
                transport.SetMaximumClients(_rules.MaxPlayers);
                _networkManager.ServerManager.OnServerConnectionState += OnServerConnectionState;
                _networkManager.ServerManager.StartConnection();
                _networkManager.ClientManager.StartConnection();
            }
            else
            {
                // Host henüz dinlemiyorsa Tugboat denemesi kendiliğinden durur; o zaman yeniden denenir.
                // Süren bir denemeyi kesmemek için yalnızca istemci "Stopped" olduğunda yeniden başlatılır.
                var attempts = 1;
                _networkManager.ClientManager.StartConnection();
                while (!_networkManager.IsClientStarted)
                {
                    yield return new WaitForSecondsRealtime(1f);
                    if (_networkManager.IsClientStarted || transport.GetConnectionState(false) != LocalConnectionState.Stopped)
                    {
                        continue;
                    }

                    if (!LocalTestRules.ShouldRetry(attempts++, _localTest.ConnectAttempts))
                    {
                        _view.ShowError(LobbyError.Failed);
                        yield break;
                    }

                    _networkManager.ClientManager.StartConnection();
                }

                _backend = new FishNetBackend(_networkManager, keyByConnectionId: true);
                _session = new SessionCoordinator(_rules, Bus, _backend);
                _session.StartAsClient();
            }

            _hostLostSubscription = Bus.Subscribe<HostDisconnected>(_ => OnHostLost());
            Bus.Subscribe<PlayerJoined>(_ => OnMembersChanged());
            Bus.Subscribe<PlayerLeft>(_ => OnMembersChanged());
            _view.ShowLobby(_isHost, _isHost ? _session.PlayerCount : 1, _rules.MaxPlayers);
            _view.SetStartAvailable(_isHost, OwnClientReady);
        }

        /// <summary>Bu makinenin istemcisi bağlandı ve doğrulandı mı? Rol seçmek ve mekana girmek buna bağlı.</summary>
        private bool OwnClientReady => _networkManager.ClientManager.Started && _networkManager.ClientManager.Connection.IsAuthenticated;

        private void SubscribeOwnClient()
        {
            _networkManager.ClientManager.OnAuthenticated += OnOwnClientReady;
            _networkManager.ClientManager.OnClientConnectionState += OnOwnClientState;
        }

        private void OnOwnClientReady()
        {
            if (!_inGame)
            {
                _view.SetStartAvailable(_isHost);
            }
        }

        private void OnOwnClientState(ClientConnectionStateArgs args)
        {
            // Taşıma katmanının olayı içinde kapatılmaz; LateUpdate'e bırakılır.
            if (GameStartRules.IsOwnClientLost(_isHost, _session != null, args.ConnectionState == LocalConnectionState.Stopped))
            {
                _ownClientLost = true;
            }
        }

        /// <summary>Host kendi oyunundan koptu: siyah ekranda bırakma, lobiye dön ve söyle.</summary>
        private void OnOwnClientLost()
        {
            if (_session == null || !_networkManager.IsServerStarted)
            {
                return; // Oturum zaten kapatılıyor (ör. baskın ya da mafya ekranından ana menüye dönüş).
            }

            Debug.LogWarning("[LobbyController] Host'un kendi istemcisi koptu; oturum kapatılıyor.", this);
            if (_inGame)
            {
                OnHostLost();
                return;
            }

            Leave();
            _view.ShowError(LobbyError.Failed);
        }

        /// <summary>
        /// Host: lobiden mekana geçiş. <c>Venue</c> FishNet ile global ve additive yüklenir (lobi sahnesi, oturum ve
        /// <see cref="LobbyController"/> yaşamaya devam eder); sonradan katılan istemciye de FishNet yükler.
        /// &gt; Öneri: tasarımda yok; ekip kararı bekleniyor.
        /// </summary>
        public void StartGame()
        {
            if (!GameStartRules.CanStart(_isHost, _session != null && _networkManager.IsServerStarted, OwnClientReady, _inGame))
            {
                return;
            }

            _view.SetStartAvailable(false);
            // Mekan ağdan yüklenir: içindeki sahne nesneleri istemciye sahneyi yükleyince gösterilir (NetworkLoadedSceneCondition).
            NetworkLoadedScenes.Mark(_venueScene);
            var load = new SceneLoadData(_venueScene) { ReplaceScenes = ReplaceOption.None };
            _networkManager.SceneManager.LoadGlobalScenes(load);
        }

        /// <summary>Oyun mekanda mı (lobi ekranı kapalı)?</summary>
        public bool InGame => _inGame;

        private void OnServerConnectionState(ServerConnectionStateArgs args)
        {
            if (args.ConnectionState == LocalConnectionState.Started)
            {
                SessionServices.SpawnAll(_networkManager, _services);
            }
        }

        private void OnSceneLoadEnd(SceneLoadEndEventArgs args)
        {
            foreach (var scene in args.LoadedScenes)
            {
                if (scene.name == _venueScene)
                {
                    EnterGame(scene);
                    return;
                }
            }
        }

        private void EnterGame(UnityEngine.SceneManagement.Scene venue)
        {
            if (_inGame)
            {
                return;
            }

            _inGame = true;
            GameMenu.LeaveRequested += OnMenuLeave;
            UnitySceneManager.SetActiveScene(venue);
            _view.SetVisible(false);
            if (_lobbyCamera != null)
            {
                _lobbyCamera.gameObject.SetActive(false);
            }
        }

        private void ExitGameView()
        {
            _inGame = false;
            GameMenu.LeaveRequested -= OnMenuLeave;
            _view.SetVisible(true);
            if (_lobbyCamera != null)
            {
                _lobbyCamera.gameObject.SetActive(true);
            }
        }

        private void UnsubscribeNetwork()
        {
            if (_networkManager == null)
            {
                return;
            }

            if (_networkManager.SceneManager != null)
            {
                _networkManager.SceneManager.OnLoadEnd -= OnSceneLoadEnd;
            }

            if (_networkManager.ClientManager != null)
            {
                _networkManager.ClientManager.OnAuthenticated -= OnOwnClientReady;
                _networkManager.ClientManager.OnClientConnectionState -= OnOwnClientState;
            }

            if (_networkManager.ServerManager != null)
            {
                _networkManager.ServerManager.OnServerConnectionState -= OnServerConnectionState;
            }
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
            if (_lobby == null)
            {
                if (_session != null && _isHost)
                {
                    _view.UpdateMembers(_session.PlayerCount, _rules.MaxPlayers);
                }

                return;
            }

            if (_lobby.CurrentLobbyId != 0)
            {
                _view.UpdateMembers(_lobby.MemberCount, _rules.MaxPlayers);
            }
        }

        private void Leave()
        {
            Shutdown();
            ExitGameView();
            _view.ShowMenu();
        }

        private void OnHostLost()
        {
            Shutdown();
            ExitGameView();
            _view.ShowHostLost();
        }

        private void Shutdown()
        {
            UnsubscribeNetwork();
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
            _lobby?.Leave();
        }

        private void BackToMainMenu() => UnitySceneManager.LoadScene(_mainMenuScene);
    }
}
