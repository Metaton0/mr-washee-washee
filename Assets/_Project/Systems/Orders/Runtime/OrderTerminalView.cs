using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MrWashee.Orders
{
    /// <summary>
    /// Tezgah bilgisayarının ekranı (greybox, docs/26 §4): katalog satırları (ad, fiyat, teslimat süresi, "Sipariş ver"),
    /// sigorta düğmesi, açık siparişler, depodaki stok. Metinler <c>UI</c> tablosundan (<c>orders.*</c>). Hesap yapmaz: özet host'tan.
    /// </summary>
    public sealed class OrderTerminalView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _title;
        [SerializeField] private TMP_Text _hint;
        [SerializeField] private Transform _rowsParent;

        [Tooltip("Bir katalog satırı (kapalı durur, açılınca kopyalanır): ad, bilgi, düğme.")]
        [SerializeField] private OrderTerminalRow _rowTemplate;

        [SerializeField] private Button _insuranceButton;
        [SerializeField] private TMP_Text _insuranceLabel;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TMP_Text _closeLabel;
        [SerializeField] private TMP_Text _orders;
        [SerializeField] private TMP_Text _stock;
        [SerializeField] private TMP_Text _status;

        [Tooltip("Sonuç yazısı bu kadar sn görünür.")]
        [Min(0.1f)][SerializeField] private float _statusSeconds = 2.5f;

        private readonly List<OrderTerminalRow> _rows = new List<OrderTerminalRow>();
        private OrdersController _controller;
        private Action<string, bool> _onOrder;
        private Action _onClose;
        private bool _insured;
        private float _statusUntil;
        private float _refreshLeft;

        public bool IsOpen => _root != null && _root.activeSelf;

        private void Awake()
        {
            if (_root != null)
            {
                _root.SetActive(false);
            }

            if (_rowTemplate != null)
            {
                _rowTemplate.gameObject.SetActive(false);
            }

            _insuranceButton?.onClick.AddListener(ToggleInsurance);
            _closeButton?.onClick.AddListener(() => _onClose?.Invoke());
        }

        public void Show(OrdersController controller, Action<string, bool> onOrder, Action onClose)
        {
            if (_controller != null)
            {
                _controller.SnapshotChanged -= Render;
            }

            _controller = controller;
            _onOrder = onOrder;
            _onClose = onClose;
            if (_controller != null)
            {
                _controller.SnapshotChanged += Render;
            }

            if (_root != null)
            {
                _root.SetActive(true);
            }

            SetText(_title, Title());
            SetText(_hint, Loc.Get(LocTables.UI, "orders.terminal.hint"));
            SetText(_closeLabel, Loc.Get(LocTables.UI, "orders.terminal.close"));
            SetText(_status, string.Empty);
            BuildRows();
            RefreshInsurance();
            Render();
        }

        public void Hide()
        {
            if (_controller != null)
            {
                _controller.SnapshotChanged -= Render;
            }

            if (_root != null)
            {
                _root.SetActive(false);
            }
        }

        public void ShowResult(OrderPlaceResult result)
        {
            var key = result switch
            {
                OrderPlaceResult.Ok => "orders.result.ok",
                OrderPlaceResult.NotEnoughMoney => "orders.result.money",
                OrderPlaceResult.TooManyActive => "orders.result.full",
                _ => "orders.result.unknown"
            };
            SetText(_status, Loc.Get(LocTables.UI, key));
            _statusUntil = Time.time + _statusSeconds;
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            if (_status != null && _statusUntil > 0f && Time.time > _statusUntil)
            {
                _status.text = string.Empty;
                _statusUntil = 0f;
            }

            // Yoldaki siparişin geri sayımı: özet yalnızca değişince gelir, ekran saniyede bir yenilenir.
            _refreshLeft -= Time.deltaTime;
            if (_refreshLeft <= 0f)
            {
                _refreshLeft = 1f;
                RenderOrders();
            }
        }

        private void BuildRows()
        {
            foreach (var row in _rows)
            {
                if (row != null)
                {
                    Destroy(row.gameObject);
                }
            }

            _rows.Clear();
            var config = _controller != null ? _controller.Config : null;
            if (config == null || _rowTemplate == null || _rowsParent == null)
            {
                return;
            }

            foreach (var item in config.CreateCatalog())
            {
                var row = Instantiate(_rowTemplate, _rowsParent);
                row.gameObject.SetActive(true);
                var id = item.Id;
                row.Set(ItemName(id),
                    Format("orders.terminal.row", item.Price, Format("orders.gives." + id, item.Quantity * item.Uses)),
                    Loc.Get(LocTables.UI, "orders.terminal.order"),
                    () => _onOrder?.Invoke(id, _insured));
                _rows.Add(row);
            }
        }

        private string Title()
        {
            var rules = _controller != null && _controller.Config != null ? _controller.Config.CreateRules() : null;
            return rules == null ? string.Empty : Format("orders.terminal.title",
                Mathf.RoundToInt(rules.DeliveryMinSeconds / 60f), Mathf.RoundToInt(rules.DeliveryMaxSeconds / 60f));
        }

        private void ToggleInsurance()
        {
            _insured = !_insured;
            RefreshInsurance();
        }

        private void RefreshInsurance()
        {
            var config = _controller != null ? _controller.Config : null;
            var percent = config != null ? Mathf.RoundToInt(config.CreateRules().InsuranceRatio * 100f) : 0;
            SetText(_insuranceLabel, _insured ? Format("orders.terminal.insurance_on", percent) : Loc.Get(LocTables.UI, "orders.terminal.insurance_off"));
        }

        private void Render()
        {
            RenderOrders();
            if (_stock == null || _controller == null)
            {
                return;
            }

            var snapshot = _controller.Snapshot;
            var parts = new List<string>();
            foreach (var pair in snapshot.Stock)
            {
                parts.Add(Format("orders.left." + pair.Key, pair.Value));
            }

            var text = new StringBuilder();
            if (parts.Count > 0)
            {
                text.Append(Format("orders.terminal.stock", string.Join(", ", parts)));
            }

            if (snapshot.PendingPlacements > 0)
            {
                if (text.Length > 0)
                {
                    text.Append('\n');
                }

                text.Append(Format("orders.terminal.pending", snapshot.PendingPlacements));
            }

            _stock.text = text.ToString();
        }

        private void RenderOrders()
        {
            if (_orders == null || _controller == null)
            {
                return;
            }

            var snapshot = _controller.Snapshot;
            var elapsed = Time.time - _controller.SnapshotTime;
            var text = new StringBuilder(Loc.Get(LocTables.UI, "orders.terminal.orders"));
            if (snapshot.Lines.Count == 0)
            {
                text.Append('\n').Append(Loc.Get(LocTables.UI, "orders.terminal.none"));
            }

            foreach (var line in snapshot.Lines)
            {
                text.Append('\n').Append('#').Append(line.Id.ToString(CultureInfo.InvariantCulture)).Append(' ')
                    .Append(ItemName(line.ItemId)).Append(" · ").Append(StateText(line, elapsed));
                if (line.Insured)
                {
                    text.Append(" · ").Append(Loc.Get(LocTables.UI, "orders.terminal.insured"));
                }
            }

            _orders.text = text.ToString();
        }

        private static string StateText(OrdersSnapshot.Line line, float elapsed)
        {
            switch (line.State)
            {
                case OrderState.InTransit:
                    return Format("orders.state.in_transit", Mathf.Max(0, Mathf.CeilToInt(line.SecondsLeft - elapsed)));
                case OrderState.Courier:
                    return Loc.Get(LocTables.UI, "orders.state.courier");
                case OrderState.Waiting:
                case OrderState.ThiefComing:
                    return Loc.Get(LocTables.UI, "orders.state.waiting");
                case OrderState.Secured:
                    return Loc.Get(LocTables.UI, "orders.state.secured");
                case OrderState.Stolen:
                    return Loc.Get(LocTables.UI, "orders.state.stolen");
                case OrderState.Opened:
                    return Loc.Get(LocTables.UI, "orders.state.opened");
                default:
                    return Loc.Get(LocTables.UI, "orders.state.lost");
            }
        }

        /// <summary>Ürün adı: <c>orders.item.&lt;id&gt;</c>.</summary>
        public static string ItemName(string id) => Loc.Get(LocTables.UI, "orders.item." + id);

        private static string Format(string key, params object[] args)
        {
            var pattern = Loc.Get(LocTables.UI, key);
            try
            {
                return string.Format(CultureInfo.InvariantCulture, pattern, args);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null)
            {
                text.text = value;
            }
        }
    }
}
