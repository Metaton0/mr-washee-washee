using System.Collections.Generic;
using System.Linq;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;
using Newtonsoft.Json.Linq;

namespace MrWashee.Upgrades.Tests
{
    public class VenueBuildTests
    {
        private const string Stool = "stool";
        private const string Bench = "bench";
        private const string Extension = "room.casino_ext";
        private const string Vip = "room.vip";
        private const int StartingClean = 2000;

        // Gazino: x -6..6, z 14..25 → hücre (-12, 28) - (12, 50). Genişletme: x 6,5..12 → (13, 28) - (24, 50).
        private static readonly CellRect Casino = new CellRect(-12, 28, 12, 50);
        private static readonly CellRect ExtensionArea = new CellRect(13, 28, 24, 50);
        private static readonly CellRect Doorway = new CellRect(4, 28, 8, 32);

        private EventBus _bus;
        private Treasury _treasury;
        private VenueBuild _build;
        private List<RoomOpened> _roomsOpened;
        private List<SuspicionIncident> _incidents;
        private List<BuildModeChanged> _modeChanges;
        private List<BuildItemChanged> _itemChanges;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(StartingClean, _bus, true);
            _build = Create(new[] { new RoomSpec(Extension, 1500, 6, ExtensionArea) });
            _roomsOpened = new List<RoomOpened>();
            _incidents = new List<SuspicionIncident>();
            _modeChanges = new List<BuildModeChanged>();
            _itemChanges = new List<BuildItemChanged>();
            _bus.Subscribe<RoomOpened>(_roomsOpened.Add);
            _bus.Subscribe<SuspicionIncident>(_incidents.Add);
            _bus.Subscribe<BuildModeChanged>(_modeChanges.Add);
            _bus.Subscribe<BuildItemChanged>(_itemChanges.Add);
        }

        private VenueBuild Create(IEnumerable<RoomSpec> rooms) =>
            new VenueBuild(new BuildRules(0.5f, 0.5f),
                new[] { new BuildItemSpec(Stool, 80, 1, 1), new BuildItemSpec(Bench, 120, 3, 1) },
                rooms, new[] { Casino }, new[] { Doorway }, _bus, _treasury);

        // ---- Grid ----

        [Test]
        public void CellRectInside_WallOffset_RoundsInward()
        {
            var rect = CellRect.Inside(6.2f, 14f, 12.2f, 25f, 0.5f);

            Assert.AreEqual(new CellRect(13, 28, 24, 50), rect);
        }

        [Test]
        public void CellRectTouching_PartialCells_RoundsOutward()
        {
            var rect = CellRect.Touching(2.1f, 14f, 3.9f, 15.6f, 0.5f);

            Assert.AreEqual(new CellRect(4, 28, 8, 32), rect);
        }

        [Test]
        public void Footprint_Rotated90_SwapsWidthAndDepth()
        {
            var bench = new BuildItemSpec(Bench, 120, 3, 1);

            Assert.AreEqual(new CellRect(0, 30, 3, 31), bench.Footprint(0, 30, 0));
            Assert.AreEqual(new CellRect(0, 30, 1, 33), bench.Footprint(0, 30, 1));
            Assert.AreEqual(new CellRect(0, 30, 3, 31), bench.Footprint(0, 30, 2));
        }

        // ---- Açık / kapalı ----

        [Test]
        public void OpenAndClose_PublishBuildModeChanged()
        {
            _build.Open(3);
            _build.Close();

            Assert.AreEqual(new[] { true, false }, _modeChanges.Select(e => e.IsOpen).ToArray());
            Assert.IsFalse(_build.IsOpen);
        }

        [Test]
        public void TryPlace_WhenClosed_ReturnsClosedAndKeepsInventory()
        {
            _build.AddToInventory(Stool);

            var result = _build.TryPlace(Stool, 0, 36, 0);

            Assert.AreEqual(BuildResult.Closed, result);
            Assert.AreEqual(1, _build.Inventory.Count);
        }

        // ---- Yerleştir ----

        [Test]
        public void TryPlace_FromInventory_MovesItemToPlacements()
        {
            _build.Open(3);
            _build.AddToInventory(Stool);

            var result = _build.TryPlace(Stool, 0, 36, 1);

            Assert.AreEqual(BuildResult.Ok, result);
            Assert.AreEqual(0, _build.Inventory.Count);
            Assert.AreEqual(1, _build.Placements.Count);
            Assert.AreEqual(Stool, _build.Placements[0].ItemId);
            Assert.AreEqual(1, _build.Placements[0].Rotation);
            Assert.AreEqual(BuildItemChanged.ChangeKind.Placed, _itemChanges.Single().Kind);
        }

        [Test]
        public void TryPlace_WithoutInventory_ReturnsNotInInventory()
        {
            _build.Open(3);

            Assert.AreEqual(BuildResult.NotInInventory, _build.TryPlace(Stool, 0, 36, 0));
        }

        [Test]
        public void AddToInventory_UnknownItem_IsIgnored()
        {
            Assert.IsFalse(_build.AddToInventory("drinks_crate"));
            Assert.AreEqual(0, _build.Inventory.Count);
        }

        [Test]
        public void TryPlace_OnOccupiedCell_ReturnsOccupied()
        {
            _build.Open(3);
            _build.AddToInventory(Bench);
            _build.AddToInventory(Stool);
            _build.TryPlace(Bench, 0, 36, 0);

            var result = _build.TryPlace(Stool, 2, 36, 0);

            Assert.AreEqual(BuildResult.Occupied, result);
            Assert.AreEqual(1, _build.Inventory.Count);
        }

        [Test]
        public void TryPlace_InDoorway_ReturnsKeepClear()
        {
            _build.Open(3);
            _build.AddToInventory(Stool);

            Assert.AreEqual(BuildResult.KeepClear, _build.TryPlace(Stool, 5, 29, 0));
        }

        [Test]
        public void TryPlace_CrossingCasinoEdge_ReturnsOutOfArea()
        {
            _build.Open(3);
            _build.AddToInventory(Bench);

            // 3 hücrelik bank x=10..13: gazino 12'de biter.
            Assert.AreEqual(BuildResult.OutOfArea, _build.TryPlace(Bench, 10, 40, 0));
            // Döndürünce 1 hücre genişlik: sığar.
            Assert.AreEqual(BuildResult.Ok, _build.TryPlace(Bench, 11, 40, 1));
        }

        [Test]
        public void TryPlace_PhysicalObstacle_ReturnsObstructed()
        {
            _build.UseObstacles(new FakeObstacles(new CellRect(0, 40, 2, 42)));
            _build.Open(3);
            _build.AddToInventory(Stool);

            Assert.AreEqual(BuildResult.Obstructed, _build.TryPlace(Stool, 1, 41, 0));
            Assert.AreEqual(BuildResult.Ok, _build.TryPlace(Stool, 3, 41, 0));
        }

        // ---- Taşı ----

        [Test]
        public void TryMove_OverlappingItsOwnCells_IsAllowed()
        {
            _build.Open(3);
            _build.AddToInventory(Bench);
            _build.TryPlace(Bench, 0, 36, 0);
            var id = _build.Placements[0].Id;

            var result = _build.TryMove(id, 1, 36, 0);

            Assert.AreEqual(BuildResult.Ok, result);
            Assert.AreEqual(1, _build.Placements[0].X);
            Assert.AreEqual(StartingClean, _treasury.CleanBalance, "taşımak bedava");
        }

        [Test]
        public void TryMove_OntoAnotherItem_ReturnsOccupiedAndStays()
        {
            _build.Open(3);
            _build.AddToInventory(Stool, 2);
            _build.TryPlace(Stool, 0, 36, 0);
            _build.TryPlace(Stool, 4, 36, 0);
            var second = _build.Placements[1].Id;

            Assert.AreEqual(BuildResult.Occupied, _build.TryMove(second, 0, 36, 0));
            Assert.AreEqual(4, _build.Placements[1].X);
        }

        // ---- Sat ----

        [Test]
        public void TrySell_RefundsHalfPriceAsCleanAndRemoves()
        {
            _build.Open(3);
            _build.AddToInventory(Stool);
            _build.TryPlace(Stool, 0, 36, 0);
            var id = _build.Placements[0].Id;

            var result = _build.TrySell(id, out var refund);

            Assert.AreEqual(BuildResult.Ok, result);
            Assert.AreEqual(40, refund);
            Assert.AreEqual(StartingClean + 40, _treasury.CleanBalance);
            Assert.AreEqual(0, _build.Placements.Count);
            Assert.IsTrue(_treasury.GetLedger().Any(l => l.Category == VenueBuild.SellCategory && l.Income == 40));
        }

        [Test]
        public void TrySell_UnknownPlacement_ReturnsUnknownPlacement()
        {
            _build.Open(3);

            Assert.AreEqual(BuildResult.UnknownPlacement, _build.TrySell(99, out _));
        }

        // ---- Duvar yıkma ----

        [Test]
        public void TryOpenRoom_BeforeUnlockDay_ReturnsLocked()
        {
            _build.Open(5);

            Assert.AreEqual(RoomResult.Locked, _build.TryOpenRoom(Extension));
            Assert.AreEqual(StartingClean, _treasury.CleanBalance);
        }

        [Test]
        public void TryOpenRoom_OnUnlockDay_PaysCleanAndPublishesRoomAndRenovation()
        {
            _build.Open(6);

            var result = _build.TryOpenRoom(Extension);

            Assert.AreEqual(RoomResult.Ok, result);
            Assert.AreEqual(StartingClean - 1500, _treasury.CleanBalance);
            Assert.IsTrue(_build.IsRoomOpen(Extension));
            Assert.AreEqual(Extension, _roomsOpened.Single().RoomId);
            Assert.AreEqual(SuspicionIncidentKind.Renovation, _incidents.Single().Kind);
            Assert.IsTrue(_treasury.GetLedger().Any(l => l.Category == VenueBuild.RenovationCategory && l.Expense == 1500));
        }

        [Test]
        public void TryOpenRoom_NotEnoughClean_ChangesNothing()
        {
            _treasury.TrySpendClean(1000, "test");
            _build.Open(6);

            Assert.AreEqual(RoomResult.NotEnoughMoney, _build.TryOpenRoom(Extension));
            Assert.IsFalse(_build.IsRoomOpen(Extension));
            Assert.AreEqual(0, _incidents.Count);
        }

        [Test]
        public void TryOpenRoom_Twice_ReturnsAlreadyOpenAndChargesOnce()
        {
            _build.Open(6);
            _build.TryOpenRoom(Extension);

            Assert.AreEqual(RoomResult.AlreadyOpen, _build.TryOpenRoom(Extension));
            Assert.AreEqual(StartingClean - 1500, _treasury.CleanBalance);
        }

        [Test]
        public void TryOpenRoom_SecondRoomFirst_ReturnsPreviousRoomFirst()
        {
            _build = Create(new[] { new RoomSpec(Extension, 100, 1, ExtensionArea), new RoomSpec(Vip, 100, 1, default) });
            _build.Open(9);

            Assert.AreEqual(RoomResult.PreviousRoomFirst, _build.TryOpenRoom(Vip));
            Assert.AreEqual(RoomResult.Ok, _build.TryOpenRoom(Extension));
            Assert.AreEqual(RoomResult.Ok, _build.TryOpenRoom(Vip));
        }

        [Test]
        public void TryPlace_InExtension_OnlyAfterRoomOpened()
        {
            _build.Open(6);
            _build.AddToInventory(Stool);

            Assert.AreEqual(BuildResult.OutOfArea, _build.TryPlace(Stool, 15, 40, 0));
            _build.TryOpenRoom(Extension);
            Assert.AreEqual(BuildResult.Ok, _build.TryPlace(Stool, 15, 40, 0));
        }

        // ---- Kayıt ----

        [Test]
        public void Saveable_CaptureRestore_RoundTripsRoomsPlacementsInventory()
        {
            _build.Open(6);
            _build.TryOpenRoom(Extension);
            _build.AddToInventory(Stool, 2);
            _build.TryPlace(Stool, 15, 40, 3);
            var json = JToken.FromObject(new VenueSaveable(_build).Capture());

            var restored = Create(new[] { new RoomSpec(Extension, 1500, 6, ExtensionArea) });
            new VenueSaveable(restored).Restore(JToken.Parse(json.ToString()));

            CollectionAssert.AreEqual(new[] { Extension }, restored.OpenRooms);
            CollectionAssert.AreEqual(new[] { Stool }, restored.Inventory);
            Assert.AreEqual(1, restored.Placements.Count);
            Assert.AreEqual(15, restored.Placements[0].X);
            Assert.AreEqual(40, restored.Placements[0].Z);
            Assert.AreEqual(3, restored.Placements[0].Rotation);
        }

        [Test]
        public void Saveable_Capture_WritesIdsNotPositions()
        {
            _build.Open(6);
            _build.TryOpenRoom(Extension);

            var json = JObject.FromObject(new VenueSaveable(_build).Capture());

            Assert.AreEqual(Extension, (string)json["rooms"][0]);
            Assert.IsNotNull(json["placements"]);
            Assert.IsNotNull(json["inventory"]);
        }

        [Test]
        public void Saveable_RestoreMissingState_ClearsToEmptyVenue()
        {
            _build.AddToInventory(Stool);

            new VenueSaveable(_build).Restore(null);

            Assert.AreEqual(0, _build.Inventory.Count);
            Assert.AreEqual(0, _build.OpenRooms.Count);
            Assert.AreEqual(0, _build.Placements.Count);
        }

        [Test]
        public void Saveable_RestoreUnknownIds_KeepsThem()
        {
            var state = JObject.Parse("{\"rooms\":[\"room.future\"],\"placements\":[{\"item\":\"sofa\",\"x\":1,\"z\":30,\"rot\":0}],\"inventory\":[\"lamp_x\"]}");

            new VenueSaveable(_build).Restore(state);

            CollectionAssert.AreEqual(new[] { "room.future" }, _build.OpenRooms);
            Assert.AreEqual("sofa", _build.Placements[0].ItemId);
            CollectionAssert.AreEqual(new[] { "lamp_x" }, _build.Inventory);
        }

        private sealed class FakeObstacles : IBuildObstacles
        {
            private readonly CellRect _blocked;

            public FakeObstacles(CellRect blocked)
            {
                _blocked = blocked;
            }

            public bool IsBlocked(CellRect cells, int ignorePlacementId) => _blocked.Overlaps(cells);
        }
    }
}
