using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;

namespace MrWashee.Upgrades
{
    /// <summary>
    /// Gün sonu build modu ve duvar yıkma (docs/26 §3, #143). Düz C#, yalnızca host. Açıkken (hesap defteri onaylanınca,
    /// yeni gün başlayana kadar) yerleştir / taşı / sat ve oda açma yapılır. Durum: açılan odalar, yerleşimler,
    /// yerleşmemiş eşyalar (<c>state.venue</c>).
    /// </summary>
    public sealed class VenueBuild
    {
        public const string SellCategory = "build_sell";
        public const string RenovationCategory = "renovation";

        private readonly BuildRules _rules;
        private readonly Dictionary<string, BuildItemSpec> _items = new Dictionary<string, BuildItemSpec>(StringComparer.Ordinal);
        private readonly List<RoomSpec> _rooms;
        private readonly List<CellRect> _baseAreas;
        private readonly List<CellRect> _keepClear;
        private readonly EventBus _bus;
        private readonly Treasury _treasury;
        private readonly List<string> _openRooms = new List<string>();
        private readonly List<BuildPlacement> _placements = new List<BuildPlacement>();
        private readonly List<string> _inventory = new List<string>();
        private IBuildObstacles _obstacles;
        private int _nextId = 1;

        public VenueBuild(BuildRules rules, IEnumerable<BuildItemSpec> items, IEnumerable<RoomSpec> rooms,
            IEnumerable<CellRect> baseAreas, IEnumerable<CellRect> keepClear, EventBus bus, Treasury treasury)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            if (items != null)
            {
                foreach (var item in items)
                {
                    if (item != null)
                    {
                        _items[item.Id] = item;
                    }
                }
            }

            _rooms = rooms != null ? new List<RoomSpec>(rooms) : new List<RoomSpec>();
            _baseAreas = baseAreas != null ? new List<CellRect>(baseAreas) : new List<CellRect>();
            _keepClear = keepClear != null ? new List<CellRect>(keepClear) : new List<CellRect>();
        }

        public BuildRules Rules => _rules;

        /// <summary>Açık olduğu (biten) gün; kapalıyken 0.</summary>
        public int OpenDay { get; private set; }

        public bool IsOpen => OpenDay > 0;

        public IReadOnlyList<string> OpenRooms => _openRooms;
        public IReadOnlyList<BuildPlacement> Placements => _placements;
        public IReadOnlyList<string> Inventory => _inventory;
        public IReadOnlyList<RoomSpec> Rooms => _rooms;

        /// <summary>Durum değişti (yerleşim, oda, envanter, açık/kapalı).</summary>
        public event Action Changed;

        /// <summary>Runtime engel denetimi (fizik). Verilmezse yalnızca grid kuralları.</summary>
        public void UseObstacles(IBuildObstacles obstacles) => _obstacles = obstacles;

        public bool TryGetItem(string itemId, out BuildItemSpec item)
        {
            item = null;
            return itemId != null && _items.TryGetValue(itemId, out item);
        }

        public bool IsRoomOpen(string roomId) => roomId != null && _openRooms.Contains(roomId);

        /// <summary><paramref name="day"/>. günün sonunda açılır (hesap defteri onayı).</summary>
        public void Open(int day)
        {
            if (day <= 0 || OpenDay == day)
            {
                return;
            }

            OpenDay = day;
            _bus.Publish(new BuildModeChanged(true));
            Changed?.Invoke();
        }

        /// <summary>Yeni gün başlarken kapanır.</summary>
        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            OpenDay = 0;
            _bus.Publish(new BuildModeChanged(false));
            Changed?.Invoke();
        }

        /// <summary>Satın alınmış, yerleşmemiş eşya (ör. açılan sipariş paketinden tabure). Bilinmeyen eşya eklenmez.</summary>
        public bool AddToInventory(string itemId, int count = 1)
        {
            if (!_items.ContainsKey(itemId ?? string.Empty) || count <= 0)
            {
                return false;
            }

            for (var i = 0; i < count; i++)
            {
                _inventory.Add(itemId);
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Buraya konabilir mi? Host kararı ve istemci hayaletinin rengi için.</summary>
        public BuildResult CanPlace(string itemId, int x, int z, int rotation, int ignorePlacementId = 0)
        {
            if (!TryGetItem(itemId, out var item))
            {
                return BuildResult.UnknownItem;
            }

            return CheckCells(item.Footprint(x, z, rotation), ignorePlacementId);
        }

        /// <summary>Yerleşmemiş eşyayı koyar.</summary>
        public BuildResult TryPlace(string itemId, int x, int z, int rotation)
        {
            if (!IsOpen)
            {
                return BuildResult.Closed;
            }

            if (!_items.ContainsKey(itemId ?? string.Empty))
            {
                return BuildResult.UnknownItem;
            }

            var slot = _inventory.IndexOf(itemId);
            if (slot < 0)
            {
                return BuildResult.NotInInventory;
            }

            var result = CanPlace(itemId, x, z, rotation);
            if (result != BuildResult.Ok)
            {
                return result;
            }

            _inventory.RemoveAt(slot);
            var placement = new BuildPlacement(_nextId++, itemId, x, z, rotation);
            _placements.Add(placement);
            _bus.Publish(new BuildItemChanged(BuildItemChanged.ChangeKind.Placed, itemId, placement.Id, 0));
            Changed?.Invoke();
            return BuildResult.Ok;
        }

        /// <summary>Yerleşmiş eşyayı yeni yere taşır (bedava).</summary>
        public BuildResult TryMove(int placementId, int x, int z, int rotation)
        {
            if (!IsOpen)
            {
                return BuildResult.Closed;
            }

            var index = IndexOf(placementId);
            if (index < 0)
            {
                return BuildResult.UnknownPlacement;
            }

            var current = _placements[index];
            var result = CanPlace(current.ItemId, x, z, rotation, placementId);
            if (result != BuildResult.Ok)
            {
                return result;
            }

            _placements[index] = new BuildPlacement(placementId, current.ItemId, x, z, rotation);
            _bus.Publish(new BuildItemChanged(BuildItemChanged.ChangeKind.Moved, current.ItemId, placementId, 0));
            Changed?.Invoke();
            return BuildResult.Ok;
        }

        /// <summary>Yerleşmiş eşyayı satar: alış fiyatının <see cref="BuildRules.SellRefundRatio"/>'su temiz para olarak gelir.</summary>
        public BuildResult TrySell(int placementId, out int refund)
        {
            refund = 0;
            if (!IsOpen)
            {
                return BuildResult.Closed;
            }

            var index = IndexOf(placementId);
            if (index < 0)
            {
                return BuildResult.UnknownPlacement;
            }

            var placement = _placements[index];
            if (TryGetItem(placement.ItemId, out var item))
            {
                refund = _rules.RefundFor(item.Price);
            }

            _placements.RemoveAt(index);
            if (refund > 0)
            {
                _treasury.Earn(MoneyKind.Clean, refund, SellCategory);
            }

            _bus.Publish(new BuildItemChanged(BuildItemChanged.ChangeKind.Sold, placement.ItemId, placementId, refund));
            Changed?.Invoke();
            return BuildResult.Ok;
        }

        /// <summary>Oda açılabilir mi (para hariç her koşul + para)?</summary>
        public RoomResult CanOpenRoom(string roomId)
        {
            if (!IsOpen)
            {
                return RoomResult.Closed;
            }

            var index = _rooms.FindIndex(r => r.Id == roomId);
            if (index < 0)
            {
                return RoomResult.UnknownRoom;
            }

            if (IsRoomOpen(roomId))
            {
                return RoomResult.AlreadyOpen;
            }

            var room = _rooms[index];
            if (OpenDay < room.UnlockDay)
            {
                return RoomResult.Locked;
            }

            for (var i = 0; i < index; i++)
            {
                if (!IsRoomOpen(_rooms[i].Id))
                {
                    return RoomResult.PreviousRoomFirst;
                }
            }

            return _treasury.CleanBalance >= room.Price ? RoomResult.Ok : RoomResult.NotEnoughMoney;
        }

        /// <summary>
        /// Duvarı yıkar, odayı açar (kalıcı): temiz para düşer (<see cref="RenovationCategory"/>), <see cref="RoomOpened"/> ve
        /// tadilat şüphesi (<see cref="SuspicionIncidentKind.Renovation"/>) yayınlanır.
        /// </summary>
        public RoomResult TryOpenRoom(string roomId)
        {
            var result = CanOpenRoom(roomId);
            if (result != RoomResult.Ok)
            {
                return result;
            }

            var room = _rooms.Find(r => r.Id == roomId);
            if (room.Price > 0 && !_treasury.TrySpendClean(room.Price, RenovationCategory))
            {
                return RoomResult.NotEnoughMoney;
            }

            _openRooms.Add(roomId);
            _bus.Publish(new RoomOpened(roomId));
            _bus.Publish(new SuspicionIncident(SuspicionIncidentKind.Renovation));
            Changed?.Invoke();
            return RoomResult.Ok;
        }

        /// <summary>
        /// Kayıttan geri yükler. Kayıt güvenilir sayılır (çakışma denetlenmez); katalogda olmayan oda ve eşya id'leri korunur
        /// (sonraki sürüm tanıyabilir), görünmezler.
        /// </summary>
        public void Restore(IEnumerable<string> rooms, IEnumerable<BuildPlacement> placements, IEnumerable<string> inventory)
        {
            _openRooms.Clear();
            _placements.Clear();
            _inventory.Clear();
            _nextId = 1;
            if (rooms != null)
            {
                foreach (var room in rooms)
                {
                    if (!string.IsNullOrEmpty(room) && !_openRooms.Contains(room))
                    {
                        _openRooms.Add(room);
                    }
                }
            }

            if (placements != null)
            {
                foreach (var placement in placements)
                {
                    if (string.IsNullOrEmpty(placement.ItemId))
                    {
                        continue;
                    }

                    // Kayıttaki sıra korunur; id'ler yeniden verilir (kayıtta id durmaz).
                    _placements.Add(new BuildPlacement(_nextId++, placement.ItemId, placement.X, placement.Z, placement.Rotation));
                }
            }

            if (inventory != null)
            {
                foreach (var item in inventory)
                {
                    if (!string.IsNullOrEmpty(item))
                    {
                        _inventory.Add(item);
                    }
                }
            }

            Changed?.Invoke();
        }

        private BuildResult CheckCells(CellRect cells, int ignorePlacementId)
        {
            if (!InArea(cells))
            {
                return BuildResult.OutOfArea;
            }

            foreach (var keep in _keepClear)
            {
                if (keep.Overlaps(cells))
                {
                    return BuildResult.KeepClear;
                }
            }

            foreach (var other in _placements)
            {
                if (other.Id == ignorePlacementId || !TryGetItem(other.ItemId, out var otherItem))
                {
                    continue;
                }

                if (otherItem.Footprint(other.X, other.Z, other.Rotation).Overlaps(cells))
                {
                    return BuildResult.Occupied;
                }
            }

            if (_obstacles != null && _obstacles.IsBlocked(cells, ignorePlacementId))
            {
                return BuildResult.Obstructed;
            }

            return BuildResult.Ok;
        }

        private bool InArea(CellRect cells)
        {
            // Eşya tek bir alanın içinde kalmalı (gazino ya da açılmış oda); iki alanın arasındaki duvara taşmaz.
            foreach (var area in _baseAreas)
            {
                if (area.Contains(cells))
                {
                    return true;
                }
            }

            foreach (var room in _rooms)
            {
                if (IsRoomOpen(room.Id) && room.Area.Contains(cells))
                {
                    return true;
                }
            }

            return false;
        }

        private int IndexOf(int placementId) => _placements.FindIndex(p => p.Id == placementId);
    }
}
