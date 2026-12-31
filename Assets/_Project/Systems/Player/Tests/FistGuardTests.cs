using NUnit.Framework;

namespace MrWashee.Player.Tests
{
    /// <summary>Eller boşta iner, vururken kalkar; E'de sağ el uzanıp döner (#159).</summary>
    public sealed class FistGuardTests
    {
        private static void Run(FistGuard guard, float seconds)
        {
            for (var t = 0f; t < seconds; t += 0.02f)
            {
                guard.Tick(0.02f, 0.1f, 0.4f, 0.3f);
            }
        }

        [Test]
        public void Guard_StartsLow_RaisesOnPunch_ThenLowers()
        {
            var guard = new FistGuard();
            Run(guard, 0.5f);
            Assert.AreEqual(0f, guard.Weight);
            guard.Raise(1f);
            Run(guard, 0.3f);
            Assert.AreEqual(1f, guard.Weight, 1e-4f);
            Run(guard, 2f);
            Assert.AreEqual(0f, guard.Weight, 1e-4f);
        }

        [Test]
        public void Lowered_OnlyWhenHandHasNothingToDo()
        {
            Assert.AreEqual(1f, FistGuard.Lowered(0f, 0f, 0f));
            Assert.AreEqual(0f, FistGuard.Lowered(1f, 0f, 0f));
            Assert.AreEqual(0f, FistGuard.Lowered(0f, 1f, 0f));
            Assert.AreEqual(0f, FistGuard.Lowered(0f, 0f, 1f));
        }

        [Test]
        public void Reach_GoesOutAndComesBack()
        {
            var guard = new FistGuard();
            guard.BeginReach();
            Run(guard, 0.14f);
            Assert.Greater(guard.Reach, 0.8f);
            Run(guard, 0.4f);
            Assert.AreEqual(0f, guard.Reach);
            Assert.IsFalse(guard.IsReaching);
        }
    }
}
