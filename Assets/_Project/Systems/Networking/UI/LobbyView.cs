using System;
using System.Collections.Generic;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace MrWashee.Networking
{
    /// <summary>
    /// Lobi ekranı (greybox). Yalnızca bağlar: düğmeleri olaya çevirir, metni tablodan (<see cref="Loc"/>) getirir.
    /// <para>
    /// &gt; <b>Öneri:</b> Bu düzen geçicidir; görsel stil seçilince (docs/12) değişir.
    /// </para>
    /// </summary>
    public sealed class LobbyView : MonoBehaviour
    {
        [SerializeField] private GameObject _menuPanel;
        [SerializeField] private GameObject _lobbyPanel;
        [SerializeField] private GameObject _hostLostPanel;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Button _hostButton;
        [SerializeField] private Button _refreshButton;
        [SerializeField] private Button _inviteButton;
        [SerializeField] private Button _leaveButton;
        [SerializeField] private Button _backToMenuButton;
        [Tooltip("Lobi menüsünden (lobiye girmeden) ana menüye dönüş. Steam yokken de çalışır.")]
        [SerializeField] private Button _menuBackButton;
        [Tooltip("Lobi panelinde, yalnızca host'ta görünür: mekana geçer.")]
        [SerializeField] private Button _startButton;
        [SerializeField] private RectTransform _listRoot;
        [SerializeField] private Button _entryTemplate;

        private readonly List<GameObject> _entries = new List<GameObject>();
        private Action _renderStatus;

        public event Action HostClicked;
        public event Action RefreshClicked;
        public event Action InviteClicked;
        public event Action LeaveClicked;
        public event Action BackToMenuClicked;
        public event Action StartGameClicked;
        public event Action<ulong> JoinClicked;

        private void Awake()
        {
            _hostButton.onClick.AddListener(() => HostClicked?.Invoke());
            _refreshButton.onClick.AddListener(() => RefreshClicked?.Invoke());
            _inviteButton.onClick.AddListener(() => InviteClicked?.Invoke());
            _leaveButton.onClick.AddListener(() => LeaveClicked?.Invoke());
            _backToMenuButton.onClick.AddListener(() => BackToMenuClicked?.Invoke());
            _menuBackButton.onClick.AddListener(() => BackToMenuClicked?.Invoke());
            if (_startButton != null)
            {
                _startButton.onClick.AddListener(() => StartGameClicked?.Invoke());
                _startButton.gameObject.SetActive(false);
            }
            _entryTemplate.gameObject.SetActive(false);
        }

        private void OnEnable() => LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

        private void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        private void OnLocaleChanged(UnityEngine.Localization.Locale _) => _renderStatus?.Invoke();

        public void ShowMenu()
        {
            _menuPanel.SetActive(true);
            _lobbyPanel.SetActive(false);
            _hostLostPanel.SetActive(false);
            SetStatus("lobby.status.idle");
        }

        /// <summary>Steam yoksa lobi kurma/arama düğmeleri kapanır; geri düğmesi açık kalır.</summary>
        public void SetSteamAvailable(bool available)
        {
            _hostButton.interactable = available;
            _refreshButton.interactable = available;
        }

        public void ShowLobby(bool isHost, int members, int max)
        {
            _menuPanel.SetActive(false);
            _lobbyPanel.SetActive(true);
            _hostLostPanel.SetActive(false);
            _inviteButton.gameObject.SetActive(isHost);
            SetStatus("lobby.status.players", members, max);
        }

        /// <summary>"Oyunu başlat" düğmesi: yalnızca host'ta görünür, host'un kendi bağlantısı hazır olunca basılır.</summary>
        public void SetStartAvailable(bool visible, bool ready = true)
        {
            if (_startButton != null)
            {
                _startButton.gameObject.SetActive(visible);
                _startButton.interactable = ready;
            }
        }

        /// <summary>Mekana geçince lobi ekranı gizlenir; oturum bitince geri gelir.</summary>
        public void SetVisible(bool visible)
        {
            var canvas = GetComponent<Canvas>();
            if (canvas != null)
            {
                canvas.enabled = visible;
            }
        }

        public void UpdateMembers(int members, int max) => SetStatus("lobby.status.players", members, max);

        public void ShowHostLost()
        {
            _menuPanel.SetActive(false);
            _lobbyPanel.SetActive(false);
            _hostLostPanel.SetActive(true);
        }

        public void ShowError(LobbyError error)
        {
            switch (error)
            {
                case LobbyError.Full:
                    SetStatus("lobby.error.full");
                    break;
                case LobbyError.VersionMismatch:
                    SetStatus("lobby.error.version");
                    break;
                case LobbyError.SteamUnavailable:
                    SetStatus("lobby.error.steam");
                    break;
                default:
                    SetStatus("lobby.error.failed");
                    break;
            }
        }

        public void SetStatus(string key, params object[] args)
        {
            _renderStatus = () => _status.text = string.Format(Loc.Get(LocTables.UI, key), args);
            _renderStatus();
        }

        public void SetList(IReadOnlyList<LobbyInfo> lobbies)
        {
            foreach (var entry in _entries)
            {
                Destroy(entry);
            }

            _entries.Clear();
            if (lobbies.Count == 0)
            {
                SetStatus("lobby.status.none_found");
                return;
            }

            SetStatus("lobby.status.idle");
            foreach (var lobby in lobbies)
            {
                var button = Instantiate(_entryTemplate, _listRoot);
                button.gameObject.SetActive(true);
                var label = button.GetComponentInChildren<TMP_Text>();
                // Steam takma adı dışarıdan gelir: zengin metin etiketleriyle arayüz taklit edilemesin.
                label.richText = false;
                label.text = string.Format(
                    Loc.Get(LocTables.UI, "lobby.list.entry"), lobby.HostName, lobby.Members, lobby.MaxMembers);
                var id = lobby.LobbyId;
                button.onClick.AddListener(() => JoinClicked?.Invoke(id));
                _entries.Add(button.gameObject);
            }
        }
    }
}
