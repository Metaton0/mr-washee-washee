using System.Linq;
using MrWashee.Economy;
using MrWashee.Shared;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace MrWashee.Upgrades.Tests
{
    /// <summary>Eşya ve oda seviyeleri (#156, docs/26 §6): köhne başlar, gün sonunda temiz parayla birer seviye yenilenir.</summary>
    public class VenueTiersTests
    {
        private const string Machine = "item.machine_1";
        private const string Wall = "room.casino.surface";
        private const int To2 = 250;
        private const int To3 = 600;

        private EventBus _bus;
        private Treasury _treasury;
        private int _openDay;
        private VenueTiers _tiers;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(1000, _bus, true);
            _openDay = 1;
            _tiers = new VenueTiers(new[] { new TierSpec(Machine, "tier.item.machine_1", To2, To3, 1), new TierSpec(Wall, "w", 400, 900, 3) },
                () => _openDay, _treasury);
        }

        [Test]
        public void NewGame_StartsShabby()
        {
            Assert.AreEqual(1, _tiers.Get(Machine));
            Assert.AreEqual(1, _tiers.Get("item.unknown"), "listede olmayan da başlangıç seviyesinde");
            Assert.AreEqual(To2, _tiers.NextPrice(Machine));
        }

        [Test]
        public void Upgrade_StepsOneTierAndSpendsRenovation()
        {
            Assert.AreEqual(TierResult.Ok, _tiers.TryUpgrade(Machine));

            Assert.AreEqual(2, _tiers.Get(Machine));
            Assert.AreEqual(1000 - To2, _treasury.CleanBalance);
            Assert.IsTrue(_treasury.GetLedger().Any(l => l.Category == VenueBuild.RenovationCategory && l.Expense == To2));
            Assert.AreEqual(To3, _tiers.NextPrice(Machine));
        }

        [Test]
        public void Upgrade_AtMax_Refused()
        {
            _tiers.TryUpgrade(Machine);
            Assert.AreEqual(TierResult.Ok, _tiers.TryUpgrade(Machine));

            Assert.AreEqual(TierResult.MaxTier, _tiers.TryUpgrade(Machine));
            Assert.AreEqual(3, _tiers.Get(Machine));
            Assert.AreEqual(0, _tiers.NextPrice(Machine));
        }

        [Test]
        public void Upgrade_BuildModeClosed_Refused()
        {
            _openDay = 0;

            Assert.AreEqual(TierResult.Closed, _tiers.TryUpgrade(Machine));
            Assert.AreEqual(1, _tiers.Get(Machine));
        }

        [Test]
        public void Upgrade_BeforeUnlockDay_Locked()
        {
            Assert.AreEqual(TierResult.Locked, _tiers.TryUpgrade(Wall));

            _openDay = 3;
            Assert.AreEqual(TierResult.Ok, _tiers.TryUpgrade(Wall));
        }

        [Test]
        public void Upgrade_NotEnoughMoney_NothingChanges()
        {
            var poor = new Treasury(100, _bus, true);
            var tiers = new VenueTiers(_tiers.Specs, () => 1, poor);

            Assert.AreEqual(TierResult.NotEnoughMoney, tiers.TryUpgrade(Machine));
            Assert.AreEqual(1, tiers.Get(Machine));
            Assert.AreEqual(100, poor.CleanBalance);
        }

        [Test]
        public void Upgrade_ItemNotBoughtYet_RefusedUntilOwned()
        {
            var owned = false;
            var tiers = new VenueTiers(new[] { new TierSpec("item.table_3", "t", 300, 800, 1, "table_3") }, () => 1, _treasury,
                ownsUpgrade: id => owned && id == "table_3");

            Assert.AreEqual(TierResult.NotOwned, tiers.TryUpgrade("item.table_3"));
            Assert.AreEqual(1000, _treasury.CleanBalance);

            owned = true;
            Assert.AreEqual(TierResult.Ok, tiers.TryUpgrade("item.table_3"));
        }

        [Test]
        public void Upgrade_Unknown_Refused()
        {
            Assert.AreEqual(TierResult.Unknown, _tiers.TryUpgrade("item.nope"));
        }

        [Test]
        public void Restore_OldSaveDefault_IsCozy()
        {
            _tiers.Restore(null, 3);

            Assert.AreEqual(3, _tiers.Get(Machine));
            Assert.AreEqual(TierResult.MaxTier, _tiers.CanUpgrade(Machine));
        }

        [Test]
        public void Saveable_RoundTripsTiersAndDefault()
        {
            var build = new VenueBuild(new BuildRules(0.5f, 0.5f), null, null, null, null, _bus, _treasury);
            _tiers.TryUpgrade(Machine);
            var json = JToken.FromObject(new VenueSaveable(build, _tiers).Capture());

            var restored = new VenueTiers(_tiers.Specs, () => 1, _treasury);
            restored.Restore(null, 3);
            new VenueSaveable(build, restored).Restore(JToken.Parse(json.ToString()));

            Assert.AreEqual(2, restored.Get(Machine));
            Assert.AreEqual(1, restored.Get(Wall), "yazılı varsayılan (köhne) geri gelir");
            Assert.AreEqual(1, (int)json["tierDefault"]);
            Assert.AreEqual(2, (int)json["tiers"][Machine]);
        }

        [Test]
        public void Saveable_RestoreWithoutTierFields_UsesStartTier()
        {
            var build = new VenueBuild(new BuildRules(0.5f, 0.5f), null, null, null, null, _bus, _treasury);
            _tiers.Restore(null, 3);

            new VenueSaveable(build, _tiers, 1).Restore(new JObject { ["rooms"] = new JArray() });

            Assert.AreEqual(1, _tiers.Get(Machine));
        }
    }
}
