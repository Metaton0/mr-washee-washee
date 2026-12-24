using NUnit.Framework;

namespace MrWashee.Player.Tests
{
    /// <summary>Hızlı basılan tuşlar kaybolmaz (yumruk ve E).</summary>
    public sealed class InputBufferTests
    {
        private static readonly FistSettings Settings = new FistSettings(0.4f, 0.2f, 0.8f, 0.1f, 2f);

        private static void Tap(PunchBuffer buffer, FistMotion fists)
        {
            buffer.Press(fists);
            buffer.Release(fists);
        }

        [Test]
        public void Tap_PunchesAtOnce()
        {
            var fists = new FistMotion();
            var buffer = new PunchBuffer();
            Tap(buffer, fists);

            Assert.IsTrue(buffer.Tick(fists, true));
            Assert.IsFalse(buffer.Tick(fists, true), "Bir basış bir yumruk");
        }

        [Test]
        public void TapDuringLunge_PunchesWhenTheFistIsBack()
        {
            var fists = new FistMotion();
            var buffer = new PunchBuffer();
            Tap(buffer, fists);
            Assert.IsTrue(buffer.Tick(fists, true));
            fists.Release(Settings);
            fists.Tick(Settings, 0.05f);

            Tap(buffer, fists);
            Assert.IsFalse(buffer.Tick(fists, true), "Önceki yumruk havada");
            fists.Tick(Settings, 0.2f);
            Assert.IsTrue(buffer.Tick(fists, true));
        }

        [Test]
        public void TapDuringCooldown_WaitsForIt()
        {
            var fists = new FistMotion();
            var buffer = new PunchBuffer();
            Tap(buffer, fists);

            Assert.IsFalse(buffer.Tick(fists, false));
            Assert.IsTrue(buffer.Tick(fists, true));
        }

        [Test]
        public void ManyTaps_KeepOnlyOnePunchWaiting()
        {
            var fists = new FistMotion();
            var buffer = new PunchBuffer();
            Tap(buffer, fists);
            Tap(buffer, fists);
            Tap(buffer, fists);

            Assert.IsTrue(buffer.Tick(fists, true));
            fists.Release(Settings);
            fists.Tick(Settings, 0.3f);
            Assert.IsFalse(buffer.Tick(fists, true));
        }

        [Test]
        public void HoldStartedDuringLunge_Charges()
        {
            var fists = new FistMotion();
            var buffer = new PunchBuffer();
            Tap(buffer, fists);
            buffer.Tick(fists, true);
            fists.Release(Settings);
            fists.Tick(Settings, 0.05f);

            buffer.Press(fists);
            fists.Tick(Settings, 0.2f);
            Assert.IsFalse(buffer.Tick(fists, true));
            Assert.IsTrue(fists.IsCharging);
            fists.Tick(Settings, 0.4f);
            Assert.AreEqual(0.5f, fists.Charge01, 1e-4f);
        }

        [Test]
        public void PressBuffer_RemembersForAShortWhile_AndOnlyOnce()
        {
            var press = new PressBuffer();
            Assert.IsFalse(press.TryUse(0f));

            press.Press(1f, 0.2f);
            Assert.IsTrue(press.TryUse(1.15f));
            Assert.IsFalse(press.TryUse(1.16f));

            press.Press(2f, 0.2f);
            Assert.IsFalse(press.TryUse(2.3f));
        }
    }
}
