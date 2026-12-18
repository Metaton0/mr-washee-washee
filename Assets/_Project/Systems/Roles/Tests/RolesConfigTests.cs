using MrWashee.Shared;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Roles.Tests
{
    public sealed class RolesConfigTests
    {
        private PlayerScalingConfig _scaling;

        [SetUp]
        public void SetUp() => _scaling = ScriptableObject.CreateInstance<PlayerScalingConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_scaling);

        [Test]
        public void Scaling_HasARowForEachPlayerCount()
        {
            Assert.AreEqual(PlayerScalingConfig.MaxPlayers, _scaling.RowCount);
        }

        [Test]
        public void Scaling_FivePlayers_IsBaseline()
        {
            var s = _scaling.For(5);
            Assert.AreEqual(1f, s.CustomerFlow);
            Assert.AreEqual(1f, s.IncidentFrequency);
            Assert.AreEqual(1f, s.ExtortionBase);
            Assert.AreEqual(3, s.GangMembers);
        }

        [Test]
        public void Scaling_MatchesDocs10Table()
        {
            var two = _scaling.For(2);
            Assert.AreEqual(0.75f, two.CustomerFlow, 1e-5f);
            Assert.AreEqual(0.45f, two.IncidentFrequency, 1e-5f);
            Assert.AreEqual(0.65f, two.ExtortionBase, 1e-5f);
            Assert.AreEqual(2, two.GangMembers);

            Assert.AreEqual(1, _scaling.For(1).GangMembers);
        }

        [Test]
        public void Scaling_FewerPlayers_NeverHarder()
        {
            for (var n = 2; n <= PlayerScalingConfig.MaxPlayers; n++)
            {
                var fewer = _scaling.For(n - 1);
                var more = _scaling.For(n);
                Assert.LessOrEqual(fewer.CustomerFlow, more.CustomerFlow);
                Assert.LessOrEqual(fewer.IncidentFrequency, more.IncidentFrequency);
                Assert.LessOrEqual(fewer.ExtortionBase, more.ExtortionBase);
                Assert.LessOrEqual(fewer.GangMembers, more.GangMembers);
            }
        }

        [Test]
        public void Scaling_OutOfRangeCounts_AreClamped()
        {
            Assert.AreEqual(_scaling.For(1).CustomerFlow, _scaling.For(0).CustomerFlow);
            Assert.AreEqual(_scaling.For(5).CustomerFlow, _scaling.For(9).CustomerFlow);
        }

        [Test]
        public void BartenderStandIn_IsSlower()
        {
            Assert.AreEqual(1.5f, _scaling.BartenderStandInTimeMultiplier, 1e-5f);
        }

        [Test]
        public void RoleDefinition_DefaultKeys_AreValidTextKeys()
        {
            foreach (var role in RoleIds.All)
            {
                Assert.IsTrue(TextKey.IsValid(RoleDefinition.DefaultNameKey(role)), role.ToString());
                Assert.IsTrue(TextKey.IsValid(RoleDefinition.DefaultDescriptionKey(role)), role.ToString());
            }
        }
    }
}
