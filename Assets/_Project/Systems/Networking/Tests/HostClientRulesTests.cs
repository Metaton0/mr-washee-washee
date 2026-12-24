using System;
using System.Reflection;
using NUnit.Framework;

namespace MrWashee.Networking.Tests
{
    /// <summary>Host kendi istemcisini yabancı sanıp oturumdan atmasın (siyah ekran, basılmayan rol düğmeleri).</summary>
    public sealed class HostClientRulesTests
    {
        [Test]
        public void SteamHostClient_IsOwn_BeforeFishNetKnowsIt() =>
            Assert.IsTrue(HostClientRules.IsHostOwn(HostClientRules.SteamHostClientId, false, false));

        [TestCase(0, false, false, ExpectedResult = false)]
        [TestCase(0, true, false, ExpectedResult = true)]
        [TestCase(HostClientRules.SteamHostClientId, false, true, ExpectedResult = false)]
        public bool OtherConnections_FollowFishNet(int connectionId, bool isLocalClient, bool keyByConnectionId) =>
            HostClientRules.IsHostOwn(connectionId, isLocalClient, keyByConnectionId);

        /// <summary>Eklenti yükseltilince numara değişirse burada görülür.</summary>
        [Test]
        public void SteamHostClientId_MatchesThePlugin()
        {
            var transport = Type.GetType("FishySteamworks.FishySteamworks, FishySteamworks", true);
            var field = transport.GetField("CLIENT_HOST_ID", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(field);
            Assert.AreEqual(HostClientRules.SteamHostClientId, field.GetRawConstantValue());
        }
    }
}
