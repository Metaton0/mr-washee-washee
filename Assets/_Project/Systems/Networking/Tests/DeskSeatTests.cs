using NUnit.Framework;

namespace MrWashee.Networking.Tests
{
    public class DeskSeatTests
    {
        [Test]
        public void Leaving_KeepsTheScreenClosed_UntilTheHostFreesTheSeat()
        {
            var seat = new DeskSeat();
            Assert.IsTrue(seat.ShouldView(true));

            seat.Leave();
            Assert.IsFalse(seat.ShouldView(true), "Host henüz onaylamadı; ekran geri açılmamalı.");
            Assert.IsFalse(seat.ShouldView(false));
            Assert.IsTrue(seat.ShouldView(true), "Yeniden oturunca ekran açılmalı.");
        }

        [Test]
        public void SomeoneElsesSeat_IsNotViewed()
        {
            Assert.IsFalse(new DeskSeat().ShouldView(false));
        }
    }
}
