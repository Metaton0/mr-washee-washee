using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public class RoleIdsTests
    {
        [Test]
        public void All_HasFivePlayableRolesInDocsOrder()
        {
            CollectionAssert.AreEqual(
                new[] { RoleId.Laundromat, RoleId.Brawler, RoleId.CheatSpotter, RoleId.Cashier, RoleId.Bartender },
                RoleIds.All);
        }

        [Test]
        public void NumericValues_AreFixed()
        {
            // Ağda sayı gider: değerler değişirse eski sürümle oynayan istemci yanlış rolü görür.
            Assert.AreEqual(0, (int)RoleId.None);
            Assert.AreEqual(1, (int)RoleId.Laundromat);
            Assert.AreEqual(2, (int)RoleId.Brawler);
            Assert.AreEqual(3, (int)RoleId.CheatSpotter);
            Assert.AreEqual(4, (int)RoleId.Cashier);
            Assert.AreEqual(5, (int)RoleId.Bartender);
        }

        [Test]
        public void Keys_AreFixedTextIds()
        {
            Assert.AreEqual("laundromat", RoleIds.ToKey(RoleId.Laundromat));
            Assert.AreEqual("brawler", RoleIds.ToKey(RoleId.Brawler));
            Assert.AreEqual("cheat_spotter", RoleIds.ToKey(RoleId.CheatSpotter));
            Assert.AreEqual("cashier", RoleIds.ToKey(RoleId.Cashier));
            Assert.AreEqual("bartender", RoleIds.ToKey(RoleId.Bartender));
            Assert.IsNull(RoleIds.ToKey(RoleId.None));
        }

        [Test]
        public void FromKey_RoundTripsEveryRole()
        {
            foreach (var role in RoleIds.All)
            {
                Assert.AreEqual(role, RoleIds.FromKey(RoleIds.ToKey(role)));
            }
        }

        [Test]
        public void FromKey_UnknownOrEmpty_IsNone()
        {
            Assert.AreEqual(RoleId.None, RoleIds.FromKey("dj"));
            Assert.AreEqual(RoleId.None, RoleIds.FromKey(null));
            Assert.AreEqual(RoleId.None, RoleIds.FromKey(""));
        }

        [Test]
        public void IsPlayable_OnlyTheFiveRoles()
        {
            Assert.IsFalse(RoleIds.IsPlayable(RoleId.None));
            Assert.IsFalse(RoleIds.IsPlayable((RoleId)6));
            foreach (var role in RoleIds.All)
            {
                Assert.IsTrue(RoleIds.IsPlayable(role));
            }
        }

        [Test]
        public void RoleChanged_PublishedOnBus_CarriesData()
        {
            var bus = new EventBus();
            RoleChanged? received = null;
            bus.Subscribe<RoleChanged>(e => received = e);

            bus.Publish(new RoleChanged(new PlayerId(2), RoleId.None, RoleId.Cashier));

            Assert.AreEqual(new PlayerId(2), received.Value.Player);
            Assert.AreEqual(RoleId.None, received.Value.PreviousRole);
            Assert.AreEqual(RoleId.Cashier, received.Value.NewRole);
        }
    }
}
