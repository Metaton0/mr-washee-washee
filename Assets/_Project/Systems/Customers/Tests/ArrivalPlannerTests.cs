using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace MrWashee.Customers.Tests
{
    public sealed class ArrivalPlannerTests
    {
        private static readonly ArrivalCount[] Day1 = { new ArrivalCount("laundry", 10), new ArrivalCount("regular", 6) };

        [Test]
        public void SameSeed_SamePlan()
        {
            var a = ArrivalPlanner.Build(Day1, 1f, 10f, 600f, new Random(42));
            var b = ArrivalPlanner.Build(Day1, 1f, 10f, 600f, new Random(42));
            CollectionAssert.AreEqual(a.Select(x => x.TypeId + x.Time), b.Select(x => x.TypeId + x.Time));
        }

        [Test]
        public void Plan_HasTableCounts_SortedInsideWindow()
        {
            var plan = ArrivalPlanner.Build(Day1, 1f, 10f, 600f, new Random(7));
            Assert.AreEqual(10, plan.Count(x => x.TypeId == "laundry"));
            Assert.AreEqual(6, plan.Count(x => x.TypeId == "regular"));
            for (var i = 0; i < plan.Count; i++)
            {
                Assert.That(plan[i].Time, Is.InRange(10f, 600f));
                if (i > 0)
                {
                    Assert.GreaterOrEqual(plan[i].Time, plan[i - 1].Time);
                }
            }
        }

        [TestCase(10, 1f, 10)]
        [TestCase(10, 0.5f, 5)]
        [TestCase(6, 0.65f, 4)]
        [TestCase(1, 0.5f, 1)]
        [TestCase(0, 1f, 0)]
        public void ScaledCount_RoundsAndKeepsAtLeastOne(int count, float flow, int expected)
        {
            Assert.AreEqual(expected, ArrivalPlanner.ScaledCount(count, flow));
        }

        [Test]
        public void PlayerScaling_ShrinksPlan()
        {
            var plan = ArrivalPlanner.Build(Day1, 0.5f, 0f, 100f, new Random(1));
            Assert.AreEqual(5 + 3, plan.Count);
        }

        [Test]
        public void EmptyTypeIds_AreSkipped_AndNullsThrow()
        {
            var plan = ArrivalPlanner.Build(new List<ArrivalCount> { new ArrivalCount("", 3) }, 1f, 0f, 1f, new Random(1));
            Assert.IsEmpty(plan);
            Assert.Throws<ArgumentNullException>(() => ArrivalPlanner.Build(null, 1f, 0f, 1f, new Random(1)));
            Assert.Throws<ArgumentNullException>(() => ArrivalPlanner.Build(Day1, 1f, 0f, 1f, null));
        }

        [Test]
        public void Group_SpreadsPeopleOverItsSeconds()
        {
            var group = ArrivalPlanner.Group("wedding", 5, 100f, 12f);
            Assert.AreEqual(5, group.Count);
            Assert.AreEqual(100f, group[0].Time);
            Assert.AreEqual(112f, group[4].Time, 0.001f);
            Assert.AreEqual(1, ArrivalPlanner.Group("celebrity", 1, 40f, 12f).Count);
            Assert.IsEmpty(ArrivalPlanner.Group("x", 0, 0f, 1f));
        }
    }
}
