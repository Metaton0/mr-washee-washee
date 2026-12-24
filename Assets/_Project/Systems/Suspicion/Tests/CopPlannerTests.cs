using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Suspicion.Tests
{
    public class CopPlannerTests
    {
        private static readonly string[] Disguises = { "d1", "d2", "d3", "d4", "d5", "d6" };
        private static readonly string[] Signs = { "s1", "s2", "s3", "s4", "s5", "s6", "s7", "s8" };

        private static CopRules Rules(float passwordChance = 0.5f) =>
            new CopRules(Disguises, Signs, 3, 5, 2, 3, new[] { 0, 1, 2, 3, 3 }, passwordChance, TestRules.RevealDay);

        [Test]
        public void Inspects_ScriptedAlways_OthersByLevel_OnlyFirstOfDay()
        {
            var rules = new CopRules(Disguises, Signs, 3, 5, 2, 3, new[] { 0, 1, 2, 3, 3 }, 0f, TestRules.RevealDay, new[] { 0f, 0f, 0f, 1f, 1f });
            var roster = CopRoster.Create(rules, new RunSeed(5));
            var day = TestRules.RevealDay;
            Assert.IsTrue(CopPlanner.Plan(rules, roster, day, SuspicionLevel.Calm, 1f, new System.Random(1))[0].Inspects, "Öğreten ilk ziyaret.");
            Assert.IsFalse(CopPlanner.Plan(rules, roster, day + 1, SuspicionLevel.Watched, 1f, new System.Random(1))[0].Inspects);
            var hot = CopPlanner.Plan(rules, roster, day + 1, SuspicionLevel.Hot, 1f, new System.Random(1));
            Assert.IsTrue(hot[0].Inspects);
            Assert.IsFalse(hot[1].Inspects);
            Assert.IsFalse(CopPlanner.Plan(Rules(), roster, day, SuspicionLevel.Calm, 1f, new System.Random(1))[0].Inspects, "Ayar yoksa eski davranış.");
        }

        [Test]
        public void CountFor_BeforeRevealDay_None()
        {
            Assert.AreEqual(0, CopPlanner.CountFor(Rules(), 3, SuspicionLevel.Full, 1f));
        }

        [Test]
        public void CountFor_FollowsDocsTable_FivePlayers()
        {
            Assert.AreEqual(0, CopPlanner.CountFor(Rules(), 5, SuspicionLevel.Calm, 1f));
            Assert.AreEqual(1, CopPlanner.CountFor(Rules(), 5, SuspicionLevel.Watched, 1f));
            Assert.AreEqual(2, CopPlanner.CountFor(Rules(), 5, SuspicionLevel.Tailed, 1f));
            Assert.AreEqual(3, CopPlanner.CountFor(Rules(), 5, SuspicionLevel.Hot, 1f));
            Assert.AreEqual(3, CopPlanner.CountFor(Rules(), 5, SuspicionLevel.Full, 1f));
        }

        [Test]
        public void CountFor_FewerPlayers_ScaledButAtLeastOne()
        {
            Assert.AreEqual(1, CopPlanner.CountFor(Rules(), 5, SuspicionLevel.Watched, 0.3f));
            Assert.AreEqual(1, CopPlanner.CountFor(Rules(), 5, SuspicionLevel.Hot, 0.45f), "3 × 0,45 = 1,35 → 1");
            Assert.AreEqual(2, CopPlanner.CountFor(Rules(), 5, SuspicionLevel.Hot, 0.6f), "3 × 0,6 = 1,8 → 2");
        }

        [Test]
        public void CountFor_FirstDay_ScriptedVisitEvenWhenCalm()
        {
            Assert.AreEqual(1, CopPlanner.CountFor(Rules(), TestRules.RevealDay, SuspicionLevel.Calm, 0.3f));
        }

        [Test]
        public void Roster_PicksThreeDisguisesFiveSigns_SameSeedSameRoster()
        {
            var a = CopRoster.Create(Rules(), new RunSeed(42));
            var b = CopRoster.Create(Rules(), new RunSeed(42));

            Assert.AreEqual(3, a.DisguiseIds.Count);
            Assert.AreEqual(5, a.ValidSignIds.Count);
            Assert.AreEqual(a.DisguiseIds.Distinct().Count(), a.DisguiseIds.Count);
            Assert.AreEqual(a.ValidSignIds.Distinct().Count(), a.ValidSignIds.Count);
            CollectionAssert.IsSubsetOf(a.DisguiseIds, Disguises);
            CollectionAssert.IsSubsetOf(a.ValidSignIds, Signs);
            CollectionAssert.AreEqual(a.DisguiseIds, b.DisguiseIds);
            CollectionAssert.AreEqual(a.ValidSignIds, b.ValidSignIds);
        }

        [Test]
        public void Plan_FirstDay_ScriptedVisitHasThreeSignsAndNoPassword()
        {
            var roster = CopRoster.Create(Rules(1f), new RunSeed(7));
            var visits = CopPlanner.Plan(Rules(1f), roster, TestRules.RevealDay, SuspicionLevel.Hot, 1f, new System.Random(1));

            Assert.AreEqual(3, visits.Count);
            var first = visits[0];
            Assert.IsTrue(first.Scripted);
            Assert.AreEqual(3, first.SignIds.Count);
            Assert.IsFalse(first.KnowsPassword, "Senaryolu polis şifreyi bilmez.");
            Assert.IsTrue(visits.Skip(1).All(v => !v.Scripted && v.SignIds.Count == 2));
        }

        [Test]
        public void Plan_SignsAndDisguise_ComeFromRoster()
        {
            var roster = CopRoster.Create(Rules(), new RunSeed(99));
            var visits = CopPlanner.Plan(Rules(), roster, 6, SuspicionLevel.Full, 1f, new System.Random(3));

            foreach (var visit in visits)
            {
                CollectionAssert.Contains(roster.DisguiseIds, visit.DisguiseId);
                CollectionAssert.IsSubsetOf(visit.SignIds, roster.ValidSignIds);
                Assert.AreEqual(visit.SignIds.Distinct().Count(), visit.SignIds.Count);
            }
        }

        [Test]
        public void Plan_PasswordOnlyWhenHot()
        {
            var always = Rules(1f);
            var roster = CopRoster.Create(always, new RunSeed(5));

            Assert.IsTrue(CopPlanner.Plan(always, roster, 6, SuspicionLevel.Hot, 1f, new System.Random(1)).All(v => v.KnowsPassword));
            Assert.IsTrue(CopPlanner.Plan(always, roster, 6, SuspicionLevel.Tailed, 1f, new System.Random(1)).All(v => !v.KnowsPassword));
            var never = Rules(0f);
            Assert.IsTrue(CopPlanner.Plan(never, roster, 6, SuspicionLevel.Full, 1f, new System.Random(1)).All(v => !v.KnowsPassword));
        }

        [Test]
        public void Director_PlansAfterNightlyDecay()
        {
            var bus = new EventBus();
            var planned = new List<CopVisitsPlanned>();
            bus.Subscribe<CopVisitsPlanned>(planned.Add);
            using (var meter = new SuspicionMeter(TestRules.Docs(), bus, isAuthority: true))
            using (new CopDirector(Rules(), meter, bus, new RunSeed(1)))
            {
                bus.Publish(new DayStarted(5));
                bus.Publish(new BrawlHappened(BrawlScale.Major, "casino"));
                bus.Publish(new BrawlHappened(BrawlScale.Major, "casino")); // 50: Takip

                bus.Publish(new DayStarted(6)); // gece −5 → 45: Göz var

                Assert.AreEqual(6, planned.Last().DayNumber);
                Assert.AreEqual(1, planned.Last().Visits.Count);
            }
        }

        [Test]
        public void Config_CopDefaults_MatchDocs()
        {
            var config = ScriptableObject.CreateInstance<SuspicionConfig>();
            try
            {
                var rules = config.CreateCopRules();
                Assert.AreEqual(6, rules.DisguiseIds.Count);
                Assert.AreEqual(8, rules.SignIds.Count);
                Assert.AreEqual(3, rules.DisguisesPerRun);
                Assert.AreEqual(5, rules.ValidSignsPerRun);
                Assert.AreEqual(2, rules.SignsPerCop);
                Assert.AreEqual(3, rules.ScriptedSigns);
                CollectionAssert.AreEqual(new[] { 0, 1, 2, 3, 3 }, rules.CopsPerLevel);
                Assert.AreEqual(0.5f, rules.PasswordChanceWhenHot);
                Assert.AreEqual(TestRules.RevealDay, rules.FirstDay);
                Assert.IsTrue(rules.DisguiseIds.Concat(rules.SignIds).All(id => !string.IsNullOrEmpty(id)));
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void RandomEvents_SendAnExtraCop_InspectorLooksInTheBack()
        {
            var bus = new EventBus();
            var planned = new List<CopVisitsPlanned>();
            using (var meter = new SuspicionMeter(TestRules.Docs(), bus, isAuthority: true))
            using (new CopDirector(Rules(), meter, bus, new RunSeed(1)))
            {
                bus.Publish(new DayStarted(5));
                bus.Subscribe<CopVisitsPlanned>(planned.Add);
                bus.Publish(new DayEventTriggered(5, RandomEventIds.Inspector));
                bus.Publish(new DayEventTriggered(5, RandomEventIds.GrocerTip));
                bus.Publish(new DayEventTriggered(5, RandomEventIds.Wedding));
            }

            Assert.AreEqual(2, planned.Count);
            Assert.IsTrue(planned[0].Visits.Single().Inspects);
            Assert.IsFalse(planned[1].Visits.Single().Inspects);
            Assert.IsTrue(planned.All(p => p.Visits[0].SignIds.Count > 0 && !p.Visits[0].KnowsPassword));
        }

        [Test]
        public void RandomEvents_BeforeThePoliceStory_SendNobody()
        {
            var bus = new EventBus();
            var planned = new List<CopVisitsPlanned>();
            using (var meter = new SuspicionMeter(TestRules.Docs(), bus, isAuthority: true))
            using (new CopDirector(Rules(), meter, bus, new RunSeed(1)))
            {
                bus.Publish(new DayStarted(2));
                bus.Subscribe<CopVisitsPlanned>(planned.Add);
                bus.Publish(new DayEventTriggered(2, RandomEventIds.Inspector));
            }

            Assert.IsEmpty(planned);
        }
    }
}
