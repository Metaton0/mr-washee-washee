using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;

namespace MrWashee.DayCycle.Tests
{
    /// <summary>Rastgele olaylar (docs/30, öneri): tohumdan çekilir, belli güne bağlı değildir, senaryoyu bozmaz.</summary>
    public sealed class RandomEventsTests
    {
        private const string PoolPath = "Assets/_Project/Systems/DayCycle/Data/RandomEventPool.asset";
        private const float Open = 420f;
        private const float Gap = 70f;

        private static RandomEvents Events(params float[] chances) => new RandomEvents(new[]
        {
            new RandomEventOption("a", 2, 1f), new RandomEventOption("b", 2, 1f), new RandomEventOption("c", 3, 1f), new RandomEventOption("d", 4, 0.5f)
        }, chances.Length > 0 ? chances : new[] { 0.85f, 0.4f }, 0.14f, 0.78f, Gap);

        private static DayPlan Plan(int day, params DayEventEntry[] events) => new DayPlan(day, Open, events);

        [Test]
        public void SameSeed_SameEvents()
        {
            for (var day = 1; day < 12; day++)
            {
                var first = Events().AddTo(Plan(day), new RunSeed(9)).Events;
                var second = Events().AddTo(Plan(day), new RunSeed(9)).Events;
                CollectionAssert.AreEqual(first.Select(e => e.EventId + e.TimeSeconds), second.Select(e => e.EventId + e.TimeSeconds));
            }
        }

        [Test]
        public void DifferentRuns_GetDifferentEventsAndTimes_OnTheSameDay()
        {
            var ids = new HashSet<string>();
            var times = new HashSet<float>();
            for (var seed = 0; seed < 60; seed++)
            {
                var events = Events().AddTo(Plan(4), new RunSeed(seed)).Events;
                ids.Add(string.Join(",", events.Select(e => e.EventId)));
                foreach (var e in events)
                {
                    times.Add(e.TimeSeconds);
                }
            }

            Assert.Greater(ids.Count, 5);
            Assert.Greater(times.Count, 40);
        }

        [Test]
        public void Events_RespectTheirFirstDay_AndNeverRepeatTheNextDay()
        {
            for (var seed = 0; seed < 80; seed++)
            {
                Assert.IsEmpty(Events(1f, 1f).PickFor(1, new RunSeed(seed)));
                var yesterday = new string[0];
                for (var day = 2; day < 10; day++)
                {
                    var today = Events(1f, 1f).PickFor(day, new RunSeed(seed)).ToArray();
                    CollectionAssert.AllItemsAreUnique(today);
                    Assert.IsEmpty(today.Intersect(yesterday));
                    Assert.IsFalse(day < 3 && today.Contains("c"));
                    Assert.IsFalse(day < 4 && today.Contains("d"));
                    yesterday = today;
                }
            }
        }

        [Test]
        public void Scripted_Stays_AndRandomOnesKeepTheirDistance()
        {
            for (var seed = 0; seed < 80; seed++)
            {
                var plan = Events(1f, 1f).AddTo(Plan(5, new DayEventEntry(150f, "gang_arrives")), new RunSeed(seed));
                Assert.AreEqual(1, plan.Events.Count(e => e.EventId == "gang_arrives" && e.TimeSeconds == 150f));
                var times = plan.Events.Select(e => e.TimeSeconds).OrderBy(t => t).ToArray();
                for (var i = 1; i < times.Length; i++)
                {
                    Assert.GreaterOrEqual(times[i] - times[i - 1], Gap);
                }

                Assert.IsTrue(plan.Events.All(e => e.TimeSeconds >= Open * 0.14f && e.TimeSeconds <= Open * 0.78f));
            }
        }

        [Test]
        public void ScriptedEvent_IsNotDoubled()
        {
            for (var seed = 0; seed < 40; seed++)
            {
                var plan = Events(1f, 1f).AddTo(Plan(4, new DayEventEntry(300f, "a")), new RunSeed(seed));
                Assert.AreEqual(1, plan.Events.Count(e => e.EventId == "a"));
            }
        }

        [Test]
        public void ZeroChance_LeavesThePlanAlone()
        {
            var plan = Plan(6);
            Assert.AreSame(plan, Events(0f).AddTo(plan, new RunSeed(3)));
        }

        [Test]
        public void Pool_HasEveryKnownEvent_AndQuietDaysToo()
        {
            var pool = AssetDatabase.LoadAssetAtPath<RandomEventPool>(PoolPath);
            Assert.IsNotNull(pool, PoolPath);
            var known = new[] { RandomEventIds.PowerCut, RandomEventIds.Wedding, RandomEventIds.Celebrity, RandomEventIds.Inspector, RandomEventIds.GrocerTip, RandomEventIds.MachineLeak };
            CollectionAssert.IsSubsetOf(known, pool.Events.Select(e => e.EventId));
            Assert.IsTrue(pool.Events.All(e => e.FromDay >= 2), "İlk gün öğretmendir.");

            var counts = Enumerable.Range(0, 200).Select(seed => pool.Create().PickFor(3, new RunSeed(seed)).Count).ToArray();
            Assert.Greater(counts.Count(c => c == 0), 0);
            Assert.Greater(counts.Count(c => c == 1), 0);
            Assert.Greater(counts.Count(c => c == 2), 0);
        }
    }
}
