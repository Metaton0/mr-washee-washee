using System.Collections.Generic;
using System.Linq;
using MrWashee.Economy;
using MrWashee.Shared;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Suspicion.Tests
{
    public class PoliceBribeTests
    {
        private const int BribeBase = 250;
        private const int BribePerExcess = 5;
        private const float EndsBelow = 80f;

        private EventBus _bus;
        private SuspicionMeter _meter;
        private Treasury _treasury;
        private PoliceBribe _bribe;
        private readonly List<PoliceBribeDue> _due = new List<PoliceBribeDue>();
        private readonly List<PoliceBribePaid> _paid = new List<PoliceBribePaid>();
        private readonly List<VenueRaided> _raids = new List<VenueRaided>();

        private static BribeRules Rules(float multiplier = 1f) =>
            new BribeRules(BribeBase, BribePerExcess, EndsBelow, TestRules.RevealDay, multiplier);

        [SetUp]
        public void SetUp()
        {
            _due.Clear();
            _paid.Clear();
            _raids.Clear();
            _bus = new EventBus();
            _meter = new SuspicionMeter(TestRules.Docs(), _bus, isAuthority: true);
            _treasury = new Treasury(1000, _bus, isAuthority: true);
            _bribe = new PoliceBribe(Rules(), _meter, _treasury, _bus);
            _bus.Subscribe<PoliceBribeDue>(_due.Add);
            _bus.Subscribe<PoliceBribePaid>(_paid.Add);
            _bus.Subscribe<VenueRaided>(_raids.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _bribe.Dispose();
            _meter.Dispose();
        }

        private void Brawls(int count)
        {
            for (var i = 0; i < count; i++)
            {
                _bus.Publish(new BrawlHappened(BrawlScale.Major, "casino"));
            }
        }

        private void CopsServed(int count)
        {
            for (var i = 0; i < count; i++)
            {
                _bus.Publish(new SuspicionIncident(SuspicionIncidentKind.CopServedAsCustomer));
            }
        }

        [Test]
        public void Amount_IsBasePlusPerExcess_ScaledBase()
        {
            Assert.AreEqual(250, Rules().Amount(0f));
            Assert.AreEqual(300, Rules().Amount(10f));
            Assert.AreEqual(125 + 50, Rules(0.5f).Amount(10f), "Çarpan yalnızca tabana uygulanır.");
            Assert.AreEqual(250, Rules().Amount(-3f));
        }

        [Test]
        public void BelowFull_NoBribe()
        {
            _bus.Publish(new DayStarted(4));
            Brawls(3); // 75
            _bus.Publish(new DayEnded(4));

            Assert.IsFalse(_bribe.IsBribing);
            Assert.AreEqual(0, _due.Single().Amount);
            _bus.Publish(new DayStarted(5));
            Assert.AreEqual(1000, _treasury.CleanBalance);
            Assert.IsEmpty(_paid);
        }

        [Test]
        public void Full_BribeAnnouncedAtDayEnd_PaidAtNextDayStart()
        {
            _bus.Publish(new DayStarted(4));
            Brawls(5); // 100 + 25 fazla
            _bus.Publish(new DayEnded(4));

            Assert.IsTrue(_bribe.IsBribing);
            var due = _due.Single();
            Assert.AreEqual(5, due.DayNumber);
            Assert.AreEqual(250 + 5 * 25, due.Amount);

            _bus.Publish(new DayStarted(5)); // gece düşüşü tutarı değiştirmez: gün sonunda duyurulan alınır
            Assert.AreEqual(375, _paid.Single().Amount);
            Assert.AreEqual(1000 - 375, _treasury.CleanBalance);
            Assert.IsTrue(_treasury.GetLedger().Any(l => l.Category == MoneyCategories.PoliceBribe && l.Expense == 375));
            Assert.IsEmpty(_raids);
        }

        [Test]
        public void CannotPay_Raid_NoMoneyTaken_ThenNothingMore()
        {
            _treasury.Extract(900, MoneyCategories.Repair); // 100 kaldı
            _bus.Publish(new DayStarted(4));
            Brawls(4);
            _bus.Publish(new DayEnded(4));
            _bus.Publish(new DayStarted(5));

            var raid = _raids.Single();
            Assert.AreEqual(5, raid.DayNumber);
            Assert.AreEqual(250, raid.Bribe);
            Assert.AreEqual(100, raid.Available);
            Assert.AreEqual(100, _treasury.CleanBalance);
            Assert.IsTrue(_bribe.IsRaided);

            _bus.Publish(new DayEnded(5));
            _bus.Publish(new DayStarted(6));
            Assert.AreEqual(1, _raids.Count);
            Assert.IsEmpty(_paid);
        }

        [Test]
        public void DirtyMoneyCounts_TowardPaying()
        {
            _treasury.Extract(900, MoneyCategories.Repair);
            _treasury.Earn(MoneyKind.Dirty, 200, MoneyCategories.TableIncome); // 100 temiz + 200 kirli
            _bus.Publish(new DayStarted(4));
            Brawls(4);
            _bus.Publish(new DayEnded(4));
            _bus.Publish(new DayStarted(5));

            Assert.IsEmpty(_raids);
            Assert.AreEqual(250, _paid.Single().Amount);
            Assert.AreEqual(50, _treasury.CleanBalance + _treasury.DirtyBalance);
        }

        [Test]
        public void Period_ContinuesAbove80_EndsWhenNoExcessAndBelow80()
        {
            _bus.Publish(new DayStarted(4));
            Brawls(4); // 100, fazla 0
            CopsServed(5); // 85
            _bus.Publish(new DayEnded(4));
            Assert.IsTrue(_bribe.IsBribing, "80 üstünde dönem sürer.");
            Assert.AreEqual(250, _due.Last().Amount);

            _bus.Publish(new DayStarted(5)); // 80
            CopsServed(1); // 77
            _bus.Publish(new DayEnded(5));
            Assert.IsFalse(_bribe.IsBribing);
            Assert.AreEqual(0, _due.Last().Amount);
        }

        [Test]
        public void BeforeRevealDay_NoBribeCharged()
        {
            _bus.Publish(new DayStarted(2));
            Brawls(4);
            _bus.Publish(new DayEnded(2));
            Assert.AreEqual(0, _due.Last().Amount, "3. gün bar gizli: rüşvet yok.");
            _bus.Publish(new DayStarted(3));
            Assert.IsEmpty(_paid);

            _bus.Publish(new DayEnded(3));
            Assert.Greater(_due.Last().Amount, 0, "Dönem sürer, 4. gün alınır.");
            _bus.Publish(new DayStarted(4));
            Assert.AreEqual(1, _paid.Count);
        }

        [Test]
        public void Save_RoundTripsBribing_AndRecomputesNextBribe()
        {
            _bus.Publish(new DayStarted(4));
            Brawls(4);
            CopsServed(3); // 91, dönem açık
            _bus.Publish(new DayEnded(4));
            var json = JToken.FromObject(new SuspicionSaveable(_meter, _bribe).Capture());
            Assert.IsTrue((bool)json["bribing"]);

            var bus = new EventBus();
            using (var meter = new SuspicionMeter(TestRules.Docs(), bus, isAuthority: true))
            using (var bribe = new PoliceBribe(Rules(), meter, new Treasury(1000, bus, true), bus))
            {
                new SuspicionSaveable(meter, bribe).Restore(json);
                Assert.IsTrue(bribe.IsBribing);
                Assert.AreEqual(250, bribe.PendingAmount);
            }
        }

        [Test]
        public void Save_AtDayStartAfterPaying_ResumeDoesNotChargeTwice()
        {
            _bus.Publish(new DayStarted(4));
            Brawls(4); // 100, dönem açık
            _bus.Publish(new DayEnded(4));
            _bus.Publish(new DayStarted(5)); // rüşvet ödendi; oto kayıt gün başında bu durumu yazar
            Assert.AreEqual(1, _paid.Count);
            var json = JToken.FromObject(new SuspicionSaveable(_meter, _bribe).Capture());
            Assert.AreEqual(0, (int)json["pendingBribe"]);

            var bus = new EventBus();
            var paid = new List<PoliceBribePaid>();
            bus.Subscribe<PoliceBribePaid>(paid.Add);
            using (var meter = new SuspicionMeter(TestRules.Docs(), bus, isAuthority: true))
            using (var bribe = new PoliceBribe(Rules(), meter, new Treasury(1000, bus, true), bus))
            {
                new SuspicionSaveable(meter, bribe).Restore(json);
                Assert.IsTrue(bribe.IsBribing);
                Assert.AreEqual(0, bribe.PendingAmount, "Devamda 5. gün yeniden açılır; rüşveti zaten ödendi.");
                bus.Publish(new DayStarted(5));
                Assert.IsEmpty(paid);
            }
        }

        [Test]
        public void Save_AfterReport_KeepsAnnouncedBribe()
        {
            _bus.Publish(new DayStarted(4));
            Brawls(5); // 100 + 25 fazla
            _bus.Publish(new DayEnded(4));
            Assert.AreEqual(375, _due.Last().Amount);
            var json = JToken.FromObject(new SuspicionSaveable(_meter, _bribe).Capture());

            var bus = new EventBus();
            using (var meter = new SuspicionMeter(TestRules.Docs(), bus, isAuthority: true))
            using (var bribe = new PoliceBribe(Rules(), meter, new Treasury(1000, bus, true), bus))
            {
                new SuspicionSaveable(meter, bribe).Restore(json);
                Assert.AreEqual(375, bribe.PendingAmount);
            }
        }

        [Test]
        public void BaseMultiplier_ReadAtAnnouncement()
        {
            var multiplier = 1f;
            var bus = new EventBus();
            var due = new List<PoliceBribeDue>();
            bus.Subscribe<PoliceBribeDue>(due.Add);
            using (var meter = new SuspicionMeter(TestRules.Docs(), bus, isAuthority: true))
            using (var bribe = new PoliceBribe(Rules(), meter, new Treasury(1000, bus, true), bus, () => multiplier))
            {
                bus.Publish(new DayStarted(4));
                for (var i = 0; i < 4; i++)
                {
                    bus.Publish(new BrawlHappened(BrawlScale.Major, "casino"));
                }

                multiplier = 0.5f; // 1 oyuncu kaldı
                bus.Publish(new DayEnded(4));
                Assert.AreEqual(125, due.Last().Amount);
            }
        }

        [Test]
        public void Save_OldSaveWithoutBribing_DefaultsToClosed()
        {
            var bus = new EventBus();
            using (var meter = new SuspicionMeter(TestRules.Docs(), bus, isAuthority: true))
            using (var bribe = new PoliceBribe(Rules(), meter, new Treasury(1000, bus, true), bus))
            {
                new SuspicionSaveable(meter, bribe).Restore(JObject.Parse("{\"value\": 90, \"excess\": 0}"));
                Assert.IsFalse(bribe.IsBribing);
                Assert.AreEqual(0, bribe.PendingAmount);

                new SuspicionSaveable(meter, bribe).Restore(JObject.Parse("{\"value\": 100, \"excess\": 4}"));
                Assert.IsTrue(bribe.IsBribing, "Bar doluysa dönem açık.");
                Assert.AreEqual(270, bribe.PendingAmount);
            }
        }

        [Test]
        public void ClientMeter_Refused()
        {
            using (var client = new SuspicionMeter(TestRules.Docs(), new EventBus(), isAuthority: false))
            {
                Assert.Throws<System.InvalidOperationException>(() =>
                    new PoliceBribe(Rules(), client, _treasury, new EventBus()));
            }
        }

        [Test]
        public void RaidScreenFlow_ShowsOnceOnRaid()
        {
            using (var flow = new RaidScreenFlow(_bus))
            {
                var shown = 0;
                flow.Shown += () => shown++;
                Assert.IsFalse(flow.IsShown);

                _bus.Publish(new VenueRaided(6, 400, 120));
                _bus.Publish(new VenueRaided(7, 500, 0));

                Assert.IsTrue(flow.IsShown);
                Assert.AreEqual(1, shown);
                Assert.AreEqual(6, flow.DayNumber);
                Assert.AreEqual(400, flow.Bribe);
            }
        }

        [Test]
        public void Config_BribeDefaults_MatchDocs()
        {
            var config = ScriptableObject.CreateInstance<SuspicionConfig>();
            try
            {
                var rules = config.CreateBribeRules();
                Assert.AreEqual(BribeBase, rules.BaseAmount);
                Assert.AreEqual(BribePerExcess, rules.PerExcess);
                Assert.AreEqual(EndsBelow, rules.EndsBelow);
                Assert.AreEqual(TestRules.RevealDay, rules.FirstDay);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Save_AfterRaid_RestoresUnpaidBribe()
        {
            _treasury.Extract(900, MoneyCategories.Repair);
            _bus.Publish(new DayStarted(4));
            Brawls(4);
            _bus.Publish(new DayEnded(4));
            _bus.Publish(new DayStarted(5));
            var state = JToken.FromObject(new SuspicionSaveable(_meter, _bribe).Capture());
            var bus = new EventBus();
            using var meter = new SuspicionMeter(TestRules.Docs(), bus, true);
            using var bribe = new PoliceBribe(Rules(), meter, new Treasury(100, bus, true), bus);
            new SuspicionSaveable(meter, bribe).Restore(state);
            Assert.AreEqual(_raids.Single().Bribe, bribe.PendingAmount);
            bus.Publish(new DayStarted(5));
            Assert.IsTrue(bribe.IsRaided);
        }

        [Test]
        public void Save_NightDecayRunsOnceAcrossReportAndMorningLoads()
        {
            _bus.Publish(new DayStarted(4));
            Brawls(3);
            _bus.Publish(new DayEnded(4));
            var report = JToken.FromObject(new SuspicionSaveable(_meter).Capture());
            var bus = new EventBus();
            using var meter = new SuspicionMeter(TestRules.Docs(), bus, true);
            var save = new SuspicionSaveable(meter);
            save.Restore(report);
            bus.Publish(new DayStarted(5));
            var morning = meter.Value;
            Assert.Less(morning, _meter.Value);
            var nextBus = new EventBus();
            using var loaded = new SuspicionMeter(TestRules.Docs(), nextBus, true);
            new SuspicionSaveable(loaded).Restore(JToken.FromObject(save.Capture()));
            nextBus.Publish(new DayStarted(5));
            Assert.AreEqual(morning, loaded.Value);
            nextBus.Publish(new DayStarted(6));
            Assert.Less(loaded.Value, morning);
        }
    }
}
