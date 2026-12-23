using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public sealed class PlayerTouchTests
    {
        [Test]
        public void TryGet_InsideAndOutsideWindow_OnlyInsideReturnsPlayer()
        {
            var touch = new PlayerTouch();
            touch.Record(new PlayerId(4), 10f);

            Assert.IsTrue(touch.TryGet(12f, 3f, out var player));
            Assert.AreEqual(4, player.Value);
            Assert.IsFalse(touch.TryGet(14f, 3f, out _));
        }

        [Test]
        public void TryGet_NoRecord_ReturnsFalse()
        {
            Assert.IsFalse(new PlayerTouch().TryGet(0f, 10f, out _));
        }
    }
}
