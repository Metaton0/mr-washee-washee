using System.Collections.Generic;
using System.Globalization;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace MrWashee.Upgrades
{
    /// <summary>
    /// Geliştirme ekranı (docs/21: hesap defterinden sonra). Host'ta her satırda "Satın al", istemcide "Host seçiyor".
    /// "Bitti" ekranı yalnızca bu oyuncuda kapatır (satış yeni gün başlayana kadar açık kalır). Açıkken fare serbest.
    /// Üstte sıradaki hedef ve mekanın ne kadarının yenilendiği; altta geliştirmeler, duvarlar ve eşya yenileme bir arada
    /// (#191, öneri; duvar ve yenileme build modunda da durur). Rakam değiştirmez; metinler <c>UI</c> tablosundan. Öneri: greybox ekran üstü panel, görsel stil seçilince değişir.
    /// </summary>
    public sealed class UpgradeScreenView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private Transform _content;

        [Tooltip("Satır kalıbı (pasif): içinde Label (TMP_Text) ve BuyButton (Button, altında TMP_Text).")]
        [SerializeField] private GameObject _rowTemplate;

        [SerializeField] private TMP_Text _balance;
        [SerializeField] private TMP_Text _status;
        [SerializeField] private Button _doneButton;
        [SerializeField] private GameObject _waitingForHost;

        [Header("Sıradaki hedef (öneri, #191)")]
        [SerializeField] private TMP_Text _goal;
        [SerializeField] private RectTransform _goalFill;
        [SerializeField] private TMP_Text _renewed;

        private readonly List<BoardItem> _board = new List<BoardItem>();
        private readonly List<System.Action> _rows = new List<System.Action>();
        private readonly List<string> _notes = new List<string>();
        private BuildController _build;
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private UpgradesController _controller;
        private int _dismissedDay;
        private string _lastMessageKey;

        private void Awake()
        {
            if (_root != null)
            {
                _root.SetActive(false);
            }

            if (_doneButton != null)
            {
                _doneButton.onClick.AddListener(Dismiss);
            }
        }

        private void OnEnable() => LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

        private void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        public void Bind(UpgradesController controller)
        {
            if (_controller != null)
            {
                _controller.Changed -= Refresh;
            }

            _controller = controller;
            _dismissedDay = 0;
            _lastMessageKey = null;
            if (_controller != null)
            {
                _controller.Changed += Refresh;
            }

            WatchBuild(_controller != null ? FindFirstObjectByType<BuildController>() : null);

            Refresh();
        }

        public bool IsShown => _root != null && _root.activeSelf;

        private void WatchBuild(BuildController build)
        {
            if (_build != null)
            {
                _build.Changed -= Refresh;
            }

            _build = build;
            if (_build != null)
            {
                _build.Changed += Refresh;
            }
        }

        private void OnDestroy()
        {
            WatchBuild(null);
            if (_controller != null)
            {
                _controller.Changed -= Refresh;
            }
        }

        private void LateUpdate()
        {
            // Oyuncunun girdisi tıklamada fareyi yeniden kilitler; ekran açıkken serbest kalsın.
            if (IsShown && Cursor.lockState != CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void Dismiss()
        {
            if (_controller != null)
            {
                _dismissedDay = _controller.OpenDay;
            }

            Refresh();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnLocaleChanged(UnityEngine.Localization.Locale _) => Refresh();

        private void Refresh()
        {
            if (_root == null)
            {
                return;
            }

            var day = _controller != null ? _controller.OpenDay : 0;
            if (day <= 0)
            {
                _lastMessageKey = null;
            }

            var show = day > 0 && day != _dismissedDay;
            _root.SetActive(show);
            if (!show)
            {
                return;
            }

            EnsureEventSystem();

            Render(day);
        }

        private void Render(int day)
        {
            foreach (var go in _spawned)
            {
                go.SetActive(false);
                Destroy(go);
            }

            _spawned.Clear();
            _board.Clear();
            _rows.Clear();
            _notes.Clear();
            var isHost = _controller.IsHost;
            var clean = _controller.Treasury != null ? _controller.Treasury.CleanBalance : 0;
            _title.text = Format("upgrades.title", day);
            _balance.text = Format("upgrades.balance", clean);

            ShowOffers(clean);
            if (_build != null)
            {
                ShowRooms(day, clean);
                ShowTiers(day, clean);
            }

            foreach (var i in UpgradeBoard.Order(_board))
            {
                _rows[i]();
            }

            if (_spawned.Count == 0)
            {
                SpawnRow(Text("upgrades.empty"), string.Empty, null, false, null);
            }

            ShowGoal(clean);
            _status.text = _lastMessageKey != null ? Loc.Get(LocTables.UI, _lastMessageKey) : string.Empty;
            if (_waitingForHost != null)
            {
                _waitingForHost.SetActive(!isHost);
                var waiting = _waitingForHost.GetComponentInChildren<TMP_Text>(true);
                if (waiting != null)
                {
                    waiting.text = Loc.Get(LocTables.UI, "upgrades.waiting");
                }
            }

            var done = _doneButton != null ? _doneButton.GetComponentInChildren<TMP_Text>(true) : null;
            if (done != null)
            {
                done.text = Loc.Get(LocTables.UI, "upgrades.done");
            }
        }

        // Venue tek başına açılınca (editörde Play, "Mekanı gez") sahnede EventSystem olmayabilir; düğmeler için kurar.
        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            var go = new GameObject("EventSystem (Upgrades)");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }

        // ---- Satırlar ----

        private void ShowOffers(int clean)
        {
            foreach (var offer in _controller.GetVisibleOffers())
            {
                var needsRoom = offer.RequiresRoom.Length > 0 && _build != null && !_build.IsRoomOpen(offer.RequiresRoom);
                var id = offer.Id;
                ShowItem(Text(offer.NameKey), offer.Price, needsRoom ? BoardState.NeedsOther : UpgradeBoard.StateOf(true, offer.Price, clean), clean, string.Empty,
                    needsRoom ? Format("upgrades.needs", RoomName(offer.RequiresRoom)) : null, "upgrades.buy_for", () => OnBuy(id));
            }
        }

        private void ShowRooms(int day, int clean)
        {
            if (_build.Config == null)
            {
                return;
            }

            foreach (var room in _build.Config.RoomEntries)
            {
                if (room == null || _build.IsRoomOpen(room.id))
                {
                    continue;
                }

                var id = room.id;
                var check = _build.CanOpenRoom(id);
                var state = check == RoomResult.PreviousRoomFirst && day >= room.unlockDay ? BoardState.NeedsOther
                    : UpgradeBoard.StateOf(day >= room.unlockDay, room.price, clean);
                ShowItem(RoomName(id), room.price, state, clean, Text("build.room.warning"),
                    day < room.unlockDay ? Format("build.room.locked", room.unlockDay) : Text("build.room.status.previousroomfirst"), "build.room.open", () =>
                    {
                        _lastMessageKey = "build.room.status." + _build.OpenRoom(id).ToString().ToLowerInvariant();
                        Refresh();
                    });
            }
        }

        private void ShowTiers(int day, int clean)
        {
            var config = _build.TierConfig;
            if (config == null)
            {
                return;
            }

            foreach (var entry in config.Entries)
            {
                // Alınmamış makine ve masa burada yer tutmaz; tam yenilenen de listeden çıkar.
                if (entry == null || string.IsNullOrEmpty(entry.id) || !IsOwned(entry))
                {
                    continue;
                }

                var id = entry.id;
                var tier = _build.TierOf(id);
                if (tier >= VenueTiers.MaxTier)
                {
                    continue;
                }

                var price = _build.NextTierPrice(id);
                ShowItem(Text(entry.nameKey), price, UpgradeBoard.StateOf(day >= entry.unlockDay, price, clean), clean,
                    Text("tier.level." + tier) + " → " + Text("tier.level." + (tier + 1)), Format("build.room.locked", entry.unlockDay), "tier.upgrade", () =>
                    {
                        _lastMessageKey = "tier.status." + _build.UpgradeTier(id).ToString().ToLowerInvariant();
                        Refresh();
                    });
            }
        }

        private bool IsOwned(ItemTierConfig.Entry entry) =>
            string.IsNullOrEmpty(entry.requiresUpgrade) || _controller.Owns(entry.requiresUpgrade);

        private void ShowItem(string name, int price, BoardState state, int clean, string info, string lockedInfo, string buttonKey, UnityEngine.Events.UnityAction buy)
        {
            _board.Add(new BoardItem(name, price, state));
            var locked = state == BoardState.Locked || state == BoardState.NeedsOther;
            var second = locked ? lockedInfo
                : state == BoardState.TooExpensive ? Join(info, Format("upgrades.missing", price - clean)) : info;
            var hasButton = _controller.IsHost && !locked;
            _notes.Add(second);
            _rows.Add(() => SpawnRow(hasButton ? name : Format("upgrades.row", name, price), second, hasButton ? Format(buttonKey, price) : null, state == BoardState.CanBuy, buy));
        }

        private void ShowGoal(int clean)
        {
            if (_goal == null || _goalFill == null)
            {
                return;
            }

            var has = UpgradeBoard.TryNextGoal(_board, out var goal);
            if (has)
            {
                _goal.text = Format("upgrades.goal", goal.Name, Mathf.Max(0, clean), goal.Price);
            }
            else if (UpgradeBoard.TryNextLocked(_board, out goal))
            {
                has = true;
                _goal.text = Format("upgrades.goal.locked", goal.Name, goal.Price, _notes[_board.IndexOf(goal)]);
            }
            else
            {
                _goal.text = Text("upgrades.goal.none");
            }

            _goalFill.anchorMax = new Vector2(has ? UpgradeBoard.Progress(clean, goal.Price) : 1f, 1f);
            if (_renewed != null)
            {
                var tiers = new List<int>();
                if (_build != null && _build.TierConfig != null)
                {
                    foreach (var entry in _build.TierConfig.Entries)
                    {
                        if (entry != null && IsOwned(entry))
                        {
                            tiers.Add(_build.TierOf(entry.id));
                        }
                    }
                }

                _renewed.text = tiers.Count > 0 ? Format("upgrades.renewed", UpgradeBoard.RenewedPercent(tiers)) : string.Empty;
            }
        }

        private void SpawnRow(string name, string info, string button, bool canBuy, UnityEngine.Events.UnityAction buy)
        {
            var row = Instantiate(_rowTemplate, _content);
            row.SetActive(true);
            _spawned.Add(row);
            SetText(row.transform.Find("Label"), name);
            SetText(row.transform.Find("Info"), info);

            var buyButton = row.transform.Find("BuyButton");
            if (buyButton == null)
            {
                return;
            }

            buyButton.gameObject.SetActive(button != null);
            if (button == null || !buyButton.TryGetComponent<Button>(out var component))
            {
                return;
            }

            component.interactable = canBuy;
            SetText(buyButton.GetComponentInChildren<TMP_Text>(true).transform, button);
            component.onClick.AddListener(buy);
        }

        private static void SetText(Transform target, string text)
        {
            if (target != null && target.TryGetComponent<TMP_Text>(out var label))
            {
                label.text = text;
            }
        }

        private static string RoomName(string roomId) =>
            Text("build.room." + (roomId.StartsWith("room.", System.StringComparison.Ordinal) ? roomId.Substring("room.".Length) : roomId));

        private static string Join(string a, string b) => string.IsNullOrEmpty(a) ? b : a + " · " + b;

        private static string Text(string key) => Loc.Get(LocTables.UI, key);

        private static string Format(string key, params object[] args) => string.Format(CultureInfo.InvariantCulture, Text(key), args);

        private void OnBuy(string id)
        {
            if (_controller == null)
            {
                return;
            }

            var result = _controller.Buy(id);
            _lastMessageKey = result switch
            {
                UpgradeBuyResult.Bought => "upgrades.status.bought",
                UpgradeBuyResult.NotEnoughCleanMoney => "upgrades.status.no_clean_money",
                UpgradeBuyResult.CannotApply => "upgrades.status.cannot_apply",
                UpgradeBuyResult.RoomRequired => "upgrades.status.room_required",
                _ => null,
            };
            Refresh();
        }
    }
}
