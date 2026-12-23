using NUnit.Framework;

namespace MrWashee.Venue.Tests
{
    /// <summary>Hangi odaların duvarı yıkıldı (#155).</summary>
    public sealed class VenueRoomStateTests
    {
        [TearDown]
        public void Close() => VenueRoomState.Reset();

        [Test]
        public void WithoutAGame_EveryRoomIsClosed()
        {
            VenueRoomState.Reset();

            Assert.IsFalse(VenueRoomState.IsOpen(VenueRooms.LaundromatLeft));
            Assert.IsFalse(VenueRoomState.IsOpen(null));
        }

        [Test]
        public void Set_ReplacesTheWholeList()
        {
            VenueRoomState.Set(new[] { VenueRooms.CasinoBack, null, "" });
            VenueRoomState.Set(new[] { VenueRooms.LaundromatLeft });

            Assert.IsTrue(VenueRoomState.IsOpen(VenueRooms.LaundromatLeft));
            Assert.IsFalse(VenueRoomState.IsOpen(VenueRooms.CasinoBack));

            VenueRoomState.Set(null);

            Assert.IsFalse(VenueRoomState.IsOpen(VenueRooms.LaundromatLeft));
        }
    }
}
