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
    /// Rakam değiştirmez; metinler <c>UI</c> tablosundan. Öneri: greybox ekran üstü panel, görsel stil seçilince değişir.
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

            Refresh();
        }

        public bool IsShown => _root != null && _root.activeSelf;

        private void OnDestroy()
        {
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
                Destroy(go);
            }

            _spawned.Clear();
            var isHost = _controller.IsHost;
            var clean = _controller.Treasury != null ? _controller.Treasury.CleanBalance : 0;
            _title.text = string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, "upgrades.title"), day);
            _balance.text = string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, "upgrades.balance"), clean);

            var offers = _controller.GetVisibleOffers();
            if (offers.Count == 0)
            {
                SpawnRow(Loc.Get(LocTables.UI, "upgrades.empty"), null, false);
            }

            foreach (var offer in offers)
            {
                var text = string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, "upgrades.row"),
                    Loc.Get(LocTables.UI, offer.NameKey), offer.Price);
                SpawnRow(text, isHost ? offer : null, isHost && clean >= offer.Price);
            }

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

        private void SpawnRow(string text, UpgradeOffer buyable, bool canAfford)
        {
            var row = Instantiate(_rowTemplate, _content);
            row.SetActive(true);
            _spawned.Add(row);
            var label = row.transform.Find("Label");
            if (label != null && label.TryGetComponent<TMP_Text>(out var labelText))
            {
                labelText.text = text;
            }

            var buy = row.transform.Find("BuyButton");
            if (buy == null)
            {
                return;
            }

            buy.gameObject.SetActive(buyable != null);
            if (buyable == null || !buy.TryGetComponent<Button>(out var button))
            {
                return;
            }

            button.interactable = canAfford;
            var buttonText = buy.GetComponentInChildren<TMP_Text>(true);
            if (buttonText != null)
            {
                buttonText.text = Loc.Get(LocTables.UI, "upgrades.buy");
            }

            var id = buyable.Id;
            button.onClick.AddListener(() => OnBuy(id));
        }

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
