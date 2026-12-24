using NUnit.Framework;

namespace MrWashee.Upgrades.Tests
{
    public sealed class UpgradeBoardTests
    {
        [TestCase(false, 100, 500, BoardState.Locked)]
        [TestCase(true, 100, 100, BoardState.CanBuy)]
        [TestCase(true, 100, 99, BoardState.TooExpensive)]
        public void State_FollowsLockAndMoney(bool unlocked, int price, int clean, BoardState expected) =>
            Assert.AreEqual(expected, UpgradeBoard.StateOf(unlocked, price, clean));

        [Test]
        public void NextGoal_IsTheCheapestThingOutOfReach()
        {
            var items = new[]
            {
                new BoardItem("ucuz", 50, BoardState.CanBuy), new BoardItem("pahalı", 900, BoardState.TooExpensive),
                new BoardItem("kilitli", 60, BoardState.Locked), new BoardItem("hedef", 250, BoardState.TooExpensive)
            };

            Assert.IsTrue(UpgradeBoard.TryNextGoal(items, out var goal));
            Assert.AreEqual("hedef", goal.Name);
            Assert.IsFalse(UpgradeBoard.TryNextGoal(new[] { items[0], items[2] }, out _));
        }

        [Test]
        public void NextLocked_IsTheCheapestThingWaitingForItsDay()
        {
            var items = new[]
            {
                new BoardItem("masa", 400, BoardState.NeedsOther), new BoardItem("kamera", 900, BoardState.Locked),
                new BoardItem("bölüm", 600, BoardState.Locked), new BoardItem("lamba", 50, BoardState.CanBuy)
            };

            Assert.IsTrue(UpgradeBoard.TryNextLocked(items, out var next));
            Assert.AreEqual("bölüm", next.Name);
            CollectionAssert.AreEqual(new[] { 3, 1, 2, 0 }, UpgradeBoard.Order(items));
        }

        [TestCase(0, 200, 0f)]
        [TestCase(50, 200, 0.25f)]
        [TestCase(900, 200, 1f)]
        [TestCase(-20, 200, 0f)]
        public void Progress_StaysBetweenZeroAndOne(int clean, int price, float expected) =>
            Assert.AreEqual(expected, UpgradeBoard.Progress(clean, price), 1e-4f);

        [Test]
        public void Renewed_CountsSteps()
        {
            Assert.AreEqual(0, UpgradeBoard.RenewedPercent(new[] { 1, 1, 1, 1 }));
            Assert.AreEqual(12, UpgradeBoard.RenewedPercent(new[] { 2, 1, 1, 1 }));
            Assert.AreEqual(100, UpgradeBoard.RenewedPercent(new[] { 3, 3 }));
            Assert.AreEqual(0, UpgradeBoard.RenewedPercent(new int[0]));
        }
    }
}
