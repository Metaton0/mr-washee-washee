using NUnit.Framework;

namespace MrWashee.Networking.Tests
{
    public sealed class LocalTestRulesTests
    {
        [Test]
        public void Disabled_OrBuild_IsNone()
        {
            Assert.AreEqual(LocalTestRole.None, LocalTestRules.Decide(false, true, true, null));
            Assert.AreEqual(LocalTestRole.None, LocalTestRules.Decide(true, false, true, null));
        }

        [Test]
        public void WithoutTags_MainEditorHosts_VirtualPlayersJoin()
        {
            Assert.AreEqual(LocalTestRole.Host, LocalTestRules.Decide(true, true, true, null));
            Assert.AreEqual(LocalTestRole.Client, LocalTestRules.Decide(true, true, false, new string[0]));
        }

        [Test]
        public void MainEditorWithSteam_KeepsSteamFlow_UnlessTaggedHost()
        {
            Assert.AreEqual(LocalTestRole.None, LocalTestRules.Decide(true, true, true, null, steamAvailable: true));
            Assert.AreEqual(LocalTestRole.Host, LocalTestRules.Decide(true, true, true, new[] { "Host" }, steamAvailable: true));
            Assert.AreEqual(LocalTestRole.Client, LocalTestRules.Decide(true, true, false, null, steamAvailable: true));
        }

        [Test]
        public void Tags_OverrideMainEditor()
        {
            Assert.AreEqual(LocalTestRole.Client, LocalTestRules.Decide(true, true, true, new[] { "client" }));
            Assert.AreEqual(LocalTestRole.Host, LocalTestRules.Decide(true, true, false, new[] { "Other", "Host" }));
        }

        [Test]
        public void Keys_AreNonZeroAndNeverTheHostKey()
        {
            Assert.AreEqual(1UL, LocalTestRules.KeyFor(0));
            Assert.AreNotEqual(LocalTestRules.HostKey, LocalTestRules.KeyFor(int.MaxValue));
        }

        [Test]
        public void Retry_StopsAtLimit()
        {
            Assert.IsTrue(LocalTestRules.ShouldRetry(0, 3));
            Assert.IsFalse(LocalTestRules.ShouldRetry(3, 3));
        }
    }
}
