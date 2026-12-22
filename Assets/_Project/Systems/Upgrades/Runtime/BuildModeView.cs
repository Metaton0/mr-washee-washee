using System.Collections.Generic;
using MrWashee.Shared;
using MrWashee.Venue;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Localization.Settings;
using UnityEngine.UI;

namespace MrWashee.Upgrades
{
    /// <summary>
    /// Build modu ekranı (greybox, #143). Gün sonu açıkken host B ile paneli açar: tadilat (duvar yık), yerleşmemiş eşyalar
    /// (Yerleştir), yerleşenler (Taşı / Sat). Yerleştirirken panel kapanır, hayalet bakılan yere 0,5 m gridle oturur:
    /// R döndürür, E koyar, Esc vazgeçer; konamayacak yerde hayalet kırmızıdır. İstemcide "Host yerleştiriyor…" yazar.
    /// </summary>
    public sealed class BuildModeView : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _balance;
        [SerializeField] private RectTransform _rowsParent;
        [SerializeField] private BuildModeRow _rowTemplate;
        [SerializeField] private TextMeshProUGUI _status;
        [SerializeField] private Button _closeButton;
        [SerializeField] private TextMeshProUGUI _closeLabel;

        [Tooltip("Panel kapalıyken ekranın altındaki ipucu.")]
        [SerializeField] private TextMeshProUGUI _hint;

        private readonly List<BuildModeRow> _rows = new List<BuildModeRow>();
        private BuildController _controller;
        private string _statusKey;
        private string _ghostItem;
        private int _ghostPlacement;
        private int _ghostRotation;
        private int _ghostX = int.MinValue;
        private int _ghostZ = int.MinValue;
        private bool _ghostValid;

        private bool IsGhosting => _ghostItem != null;

        public bool IsShown => _root != null && _root.activeSelf;

        public void Bind(BuildController controller)
        {
            if (_controller != null)
            {
                _controller.Changed -= Refresh;
            }

            _controller = controller;
            if (_controller != null)
            {
                _controller.Changed += Refresh;
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveAllListeners();
                _closeButton.onClick.AddListener(() => SetPanel(false));
            }

            if (_root != null)
            {
                _root.SetActive(false);
            }

            Refresh();
        }

        private void OnEnable() => LocalizationSettings.SelectedLocaleChanged += OnLocaleChanged;

        private void OnDisable() => LocalizationSettings.SelectedLocaleChanged -= OnLocaleChanged;

        private void OnDestroy()
        {
            if (_controller != null)
            {
                _controller.Changed -= Refresh;
            }
        }

        private void OnLocaleChanged(UnityEngine.Localization.Locale _) => Refresh();

        private void Update()
        {
            if (_controller == null)
            {
                return;
            }

            if (!_controller.IsOpen || !_controller.IsHost)
            {
                if (IsGhosting)
                {
                    StopGhost();
                }

                if (IsShown)
                {
                    SetPanel(false);
                }

                UpdateHint();
                return;
            }

            var keyboard = Keyboard.current;
            if (IsGhosting)
            {
                TickGhost(keyboard);
            }
            else if (keyboard != null && keyboard.bKey.wasPressedThisFrame)
            {
                SetPanel(!IsShown);
            }

            UpdateHint();
        }

        private void LateUpdate()
        {
            // Oyuncunun girdisi tıklamada fareyi yeniden kilitler; panel açıkken serbest kalsın.
            if (IsShown && Cursor.lockState != CursorLockMode.None)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        // ---- Hayalet ----

        private void StartGhost(string itemId, int placementId, int rotation)
        {
            _ghostItem = itemId;
            _ghostPlacement = placementId;
            _ghostRotation = rotation;
            _ghostX = _ghostZ = int.MinValue;
            SetPanel(false);
        }

        private void StopGhost()
        {
            _ghostItem = null;
            _ghostPlacement = 0;
            _controller.HideGhost();
        }

        private void TickGhost(Keyboard keyboard)
        {
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                StopGhost();
                SetPanel(true);
                return;
            }

            if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
            {
                _ghostRotation = (_ghostRotation + 1) % 4;
                _ghostX = int.MinValue;
            }

            var config = _controller.Config;
            var camera = Camera.main;
            if (config == null || camera == null || !TryGetItem(_ghostItem, out var item))
            {
                return;
            }

            if (!TryAim(camera, config.GhostReach, out var point))
            {
                return;
            }

            var turned = (_ghostRotation & 1) == 1;
            var width = turned ? item.Depth : item.Width;
            var depth = turned ? item.Width : item.Depth;
            var x = Mathf.RoundToInt(point.x / config.CellSize - width * 0.5f);
            var z = Mathf.RoundToInt(point.z / config.CellSize - depth * 0.5f);
            if (x != _ghostX || z != _ghostZ)
            {
                _ghostX = x;
                _ghostZ = z;
                var result = _controller.CanPlace(_ghostItem, x, z, _ghostRotation, _ghostPlacement);
                _ghostValid = result == BuildResult.Ok;
                _statusKey = _ghostValid ? null : StatusKey(result);
                _controller.ShowGhost(_ghostItem, x, z, _ghostRotation, _ghostValid);
            }

            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                var result = _ghostPlacement > 0
                    ? _controller.Move(_ghostPlacement, x, z, _ghostRotation)
                    : _controller.Place(_ghostItem, x, z, _ghostRotation);
                _statusKey = StatusKey(result);
                if (result == BuildResult.Ok)
                {
                    StopGhost();
                    SetPanel(true);
                }
            }
        }

        /// <summary>Bakılan zemin noktası (y = 0 düzlemi), en fazla <paramref name="reach"/> uzakta.</summary>
        private static bool TryAim(Camera camera, float reach, out Vector3 point)
        {
            var ray = new Ray(camera.transform.position, camera.transform.forward);
            var floor = new Plane(Vector3.up, Vector3.zero);
            if (floor.Raycast(ray, out var distance) && distance <= reach)
            {
                point = ray.GetPoint(distance);
                return true;
            }

            // Ufka bakıyor: göz önünde, menzilin ucunun altındaki zemin.
            var flat = Vector3.ProjectOnPlane(camera.transform.forward, Vector3.up);
            if (flat.sqrMagnitude < 0.0001f)
            {
                point = default;
                return false;
            }

            point = camera.transform.position + flat.normalized * Mathf.Min(reach, 3f);
            point.y = 0f;
            return true;
        }

        private bool TryGetItem(string itemId, out BuildItemSpec item)
        {
            item = null;
            var entry = _controller.Config != null ? _controller.Config.FindItem(itemId) : null;
            if (entry == null)
            {
                return false;
            }

            item = new BuildItemSpec(entry.id, entry.price, entry.widthCells, entry.depthCells);
            return true;
        }

        // ---- Panel ----

        private void SetPanel(bool show)
        {
            if (_root == null)
            {
                return;
            }

            _root.SetActive(show);
            if (show)
            {
                EnsureEventSystem();
                Refresh();
            }
            else
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
        }

        private void Refresh()
        {
            UpdateHint();
            if (!IsShown || _controller == null)
            {
                return;
            }

            SetText(_title, Format("build.title", _controller.OpenDay));
            SetText(_balance, Format("build.balance", _controller.Treasury != null ? _controller.Treasury.CleanBalance : 0));
            SetText(_closeLabel, Text("build.close"));
            SetText(_status, string.IsNullOrEmpty(_statusKey) ? string.Empty : Text(_statusKey));

            var used = 0;
            var config = _controller.Config;

            Header(ref used, "build.section.rooms");
            if (config != null)
            {
                foreach (var room in config.RoomEntries)
                {
                    if (room == null)
                    {
                        continue;
                    }

                    var id = room.id;
                    var row = Row(ref used);
                    var check = _controller.CanOpenRoom(id);
                    row.Show(Text("build.room." + ShortId(id)), RoomInfo(room, check));
                    if (!_controller.IsRoomOpen(id))
                    {
                        row.First(Format("build.room.open", room.price), check == RoomResult.Ok, () =>
                        {
                            _statusKey = StatusKey(_controller.OpenRoom(id));
                            Refresh();
                        });
                    }
                }
            }

            var tiers = _controller.TierConfig;
            if (tiers != null && tiers.Entries.Count > 0)
            {
                Header(ref used, "build.section.tiers");
                foreach (var entry in tiers.Entries)
                {
                    if (entry == null || string.IsNullOrEmpty(entry.id))
                    {
                        continue;
                    }

                    var id = entry.id;
                    var tier = _controller.TierOf(id);
                    var check = _controller.CanUpgradeTier(id);
                    var row = Row(ref used);
                    var level = Text("tier.level." + tier);
                    var info = tier >= VenueTierState.MaxTier ? level + " · " + Text("tier.max")
                        : check == TierResult.NotOwned ? Text("tier.status.notowned")
                        : check == TierResult.Locked ? level + " · " + Format("build.room.locked", entry.unlockDay)
                        : level + " → " + Text("tier.level." + (tier + 1));
                    row.Show(Text(entry.nameKey), info);
                    if (tier < VenueTierState.MaxTier)
                    {
                        row.First(Format("tier.upgrade", _controller.NextTierPrice(id)), check == TierResult.Ok, () =>
                        {
                            _statusKey = "tier.status." + _controller.UpgradeTier(id).ToString().ToLowerInvariant();
                            Refresh();
                        });
                    }
                }
            }

            Header(ref used, "build.section.inventory");
            var counts = new Dictionary<string, int>();
            var order = new List<string>();
            foreach (var item in _controller.Inventory)
            {
                if (!counts.ContainsKey(item))
                {
                    counts[item] = 0;
                    order.Add(item);
                }

                counts[item]++;
            }

            if (order.Count == 0)
            {
                Row(ref used).Show(Text("build.empty"), string.Empty);
            }

            foreach (var item in order)
            {
                var id = item;
                var row = Row(ref used);
                row.Show(Text("build.item." + id), Format("build.count", counts[id]));
                row.First(Text("build.place"), config != null && config.FindItem(id) != null, () => StartGhost(id, 0, 0));
            }

            Header(ref used, "build.section.placed");
            if (_controller.Placements.Count == 0)
            {
                Row(ref used).Show(Text("build.empty"), string.Empty);
            }

            foreach (var placement in _controller.Placements)
            {
                var p = placement;
                var entry = config != null ? config.FindItem(p.ItemId) : null;
                var refund = entry != null && _controller.Build != null ? _controller.Build.Rules.RefundFor(entry.price) : 0;
                var row = Row(ref used);
                row.Show(Text("build.item." + p.ItemId), string.Empty);
                row.First(Text("build.move"), entry != null, () => StartGhost(p.ItemId, p.Id, p.Rotation));
                row.Second(Format("build.sell", refund), true, () =>
                {
                    _statusKey = StatusKey(_controller.Sell(p.Id));
                    Refresh();
                });
            }

            for (var i = used; i < _rows.Count; i++)
            {
                _rows[i].gameObject.SetActive(false);
            }
        }

        private string RoomInfo(BuildConfig.RoomEntry room, RoomResult check)
        {
            if (_controller.IsRoomOpen(room.id))
            {
                return Text("build.room.done");
            }

            return check == RoomResult.Locked ? Format("build.room.locked", room.unlockDay) : Text("build.room.warning");
        }

        private void Header(ref int used, string key) => Row(ref used).Show("<b>" + Text(key) + "</b>", string.Empty);

        private BuildModeRow Row(ref int used)
        {
            if (used >= _rows.Count)
            {
                var row = Instantiate(_rowTemplate, _rowsParent);
                _rows.Add(row);
            }

            var current = _rows[used++];
            current.gameObject.SetActive(true);
            return current;
        }

        private void UpdateHint()
        {
            if (_hint == null)
            {
                return;
            }

            string text = null;
            if (_controller != null && _controller.IsOpen)
            {
                if (!_controller.IsHost)
                {
                    text = Text("build.waiting");
                }
                else if (IsGhosting)
                {
                    text = Text("build.ghost.hint") + (_ghostValid || string.IsNullOrEmpty(_statusKey) ? string.Empty : "\n" + Text(_statusKey));
                }
                else if (!IsShown)
                {
                    text = Text("build.hint");
                }
            }

            _hint.gameObject.SetActive(text != null);
            if (text != null)
            {
                _hint.text = text;
            }
        }

        private static string StatusKey(BuildResult result) => "build.status." + result.ToString().ToLowerInvariant();

        private static string StatusKey(RoomResult result) => "build.room.status." + result.ToString().ToLowerInvariant();

        private static string ShortId(string roomId) =>
            roomId != null && roomId.StartsWith("room.") ? roomId.Substring("room.".Length) : roomId;

        private static string Text(string key) => Loc.Get(LocTables.UI, key);

        private static string Format(string key, object arg)
        {
            var pattern = Loc.Get(LocTables.UI, key);
            try
            {
                return string.Format(pattern, arg);
            }
            catch (System.FormatException)
            {
                return pattern;
            }
        }

        private static void SetText(TextMeshProUGUI target, string text)
        {
            if (target != null)
            {
                target.text = text;
            }
        }

        private static void EnsureEventSystem()
        {
            if (EventSystem.current != null || FindFirstObjectByType<EventSystem>() != null)
            {
                return;
            }

            var go = new GameObject("EventSystem (Build)");
            go.AddComponent<EventSystem>();
            go.AddComponent<InputSystemUIInputModule>();
        }
    }
}
