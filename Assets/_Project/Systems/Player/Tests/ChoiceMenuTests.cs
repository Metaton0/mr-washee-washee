using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Player.Tests
{
    /// <summary>E ile açılan seçenek listesi ve kısa/uzun basış (docs/21).</summary>
    public sealed class ChoiceMenuTests
    {
        private static InteractionChoice[] Desk(bool machine = true) => new[]
        {
            new InteractionChoice(1, "a", machine), new InteractionChoice(2, "b"), new InteractionChoice(3, "c")
        };

        [Test]
        public void Open_HighlightsTheFirstRowThatCanBePicked()
        {
            var menu = new ChoiceMenu();
            Assert.IsFalse(menu.Open(new InteractionChoice[0], 0f));
            Assert.IsTrue(menu.Open(Desk(machine: false), 0f));
            Assert.AreEqual(1, menu.Highlighted);
        }

        [Test]
        public void Move_SkipsDisabledRows_AndWraps()
        {
            var menu = new ChoiceMenu();
            menu.Open(Desk(machine: false), 0f);
            menu.Move(1);
            Assert.AreEqual(2, menu.Highlighted);
            menu.Move(1);
            Assert.AreEqual(1, menu.Highlighted);
            menu.Move(-1);
            Assert.AreEqual(2, menu.Highlighted);
        }

        [Test]
        public void NumberKey_PicksThatRow_UnlessDisabled()
        {
            var menu = new ChoiceMenu();
            menu.Open(Desk(machine: false), 0f);
            Assert.IsFalse(menu.TryPick(0, out _));
            Assert.IsTrue(menu.TryPick(2, out var id));
            Assert.AreEqual(3, id);
            Assert.IsFalse(menu.TryPick(-1, out _));
            Assert.IsFalse(menu.TryPick(3, out _));
        }

        [Test]
        public void SecondPress_RightAfterOpening_DoesNotPick()
        {
            var menu = new ChoiceMenu();
            menu.Open(Desk(), 10f);
            Assert.IsFalse(menu.TryPickHighlighted(10.1f, 0.25f, out _));
            Assert.IsTrue(menu.TryPickHighlighted(10.3f, 0.25f, out var id));
            Assert.AreEqual(1, id);
        }

        [Test]
        public void Refresh_KeepsTheHighlightedChoice_AndClosesWhenEmpty()
        {
            var menu = new ChoiceMenu();
            var changes = 0;
            menu.Open(Desk(), 0f);
            menu.Move(1);
            menu.Changed += () => changes++;

            menu.Refresh(Desk());
            Assert.AreEqual(0, changes);
            menu.Refresh(Desk(machine: false));
            Assert.AreEqual(1, menu.Highlighted);
            Assert.AreEqual(1, changes);
            menu.Refresh(new InteractionChoice[0]);
            Assert.IsFalse(menu.IsOpen);
        }

        [Test]
        public void ShortPress_IsTap_LongPress_IsHold()
        {
            var press = new TapOrHold();
            Assert.AreEqual(PressKind.None, press.Tick(true, 0f, 0.3f));

            press.Press(1f);
            Assert.AreEqual(PressKind.None, press.Tick(true, 1.1f, 0.3f));
            Assert.AreEqual(PressKind.Tap, press.Tick(false, 1.2f, 0.3f));
            Assert.AreEqual(PressKind.None, press.Tick(false, 1.3f, 0.3f), "Bir basış bir sonuç");

            press.Press(2f);
            Assert.AreEqual(PressKind.Hold, press.Tick(true, 2.31f, 0.3f));
            Assert.AreEqual(PressKind.None, press.Tick(false, 2.4f, 0.3f), "Bırakınca bir de açmaz.");
        }

        [Test]
        public void TimeRunsOut_StartsANewRound_AndStaysOpen()
        {
            var menu = new ChoiceMenu();
            menu.Open(Desk(), 10f, 8f);
            Assert.AreEqual(0.5f, menu.TimeLeft(14f), 0.001f);
            Assert.IsFalse(menu.TryExpire(17f));
            Assert.IsTrue(menu.TryExpire(18f));
            Assert.IsTrue(menu.IsOpen);
            Assert.AreEqual(1, menu.Round);
            Assert.AreEqual(1f, menu.TimeLeft(18f), 0.001f);

            menu.Open(Desk(), 0f);
            Assert.IsFalse(menu.TryExpire(1000f), "Süresi olmayan liste bitmez.");
            Assert.AreEqual(1f, menu.TimeLeft(1000f));
        }
    }
}
