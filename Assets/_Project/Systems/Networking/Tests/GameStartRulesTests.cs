using NUnit.Framework;

namespace MrWashee.Networking.Tests
{
    public sealed class GameStartRulesTests
    {
        [TestCase(true, true, false, ExpectedResult = true)]
        [TestCase(false, true, false, ExpectedResult = false)]
        [TestCase(true, false, false, ExpectedResult = false)]
        [TestCase(true, true, true, ExpectedResult = false)]
        public bool CanStart_OnlyHostWithOpenSessionOnce(bool isHost, bool sessionOpen, bool started) =>
            GameStartRules.CanStart(isHost, sessionOpen, started);

        [TestCase(true, true, ExpectedResult = true)]
        [TestCase(true, false, ExpectedResult = false)]
        [TestCase(false, true, ExpectedResult = false)]
        public bool Escape_LeavesOnlyWhenCursorAlreadyFree(bool inGame, bool cursorWasFree) =>
            GameStartRules.ShouldLeaveOnEscape(inGame, cursorWasFree);

        [Test]
        public void Escape_ClosingWindowConsumesOnlyItsFrame()
        {
            GameStartRules.ClaimEscape(10);
            Assert.IsFalse(GameStartRules.ShouldLeaveOnEscape(true, true, 10));
            Assert.IsTrue(GameStartRules.ShouldLeaveOnEscape(true, true, 11));
        }
    }
}
