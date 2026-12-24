using NUnit.Framework;

namespace MrWashee.Networking.Tests
{
    public sealed class GameStartRulesTests
    {
        [TestCase(true, true, true, false, ExpectedResult = true)]
        [TestCase(false, true, true, false, ExpectedResult = false)]
        [TestCase(true, false, true, false, ExpectedResult = false)]
        [TestCase(true, true, false, false, ExpectedResult = false)]
        [TestCase(true, true, true, true, ExpectedResult = false)]
        public bool CanStart_OnlyConnectedHostWithOpenSessionOnce(bool isHost, bool sessionOpen, bool ownClientReady, bool started) =>
            GameStartRules.CanStart(isHost, sessionOpen, ownClientReady, started);

        [TestCase(true, true, true, ExpectedResult = true)]
        [TestCase(true, true, false, ExpectedResult = false)]
        [TestCase(true, false, true, ExpectedResult = false)]
        [TestCase(false, true, true, ExpectedResult = false)]
        public bool OwnClientLost_OnlyWhileHosting(bool isHost, bool sessionOpen, bool clientStopped) =>
            GameStartRules.IsOwnClientLost(isHost, sessionOpen, clientStopped);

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
