using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace MrWashee.DayCycle.Tests
{
    public class DayPlanTests
    {
        [Test]
        public void New_WithEmptyEventList_IsValid()
        {
            var plan = new DayPlan(1, 720f, new List<DayEventEntry>());

            Assert.AreEqual(1, plan.DayNumber);
            Assert.AreEqual(720f, plan.OpenDurationSeconds);
            Assert.AreEqual(0, plan.Events.Count);
        }

        [Test]
        public void New_WithNullEvents_TreatsThemAsEmpty()
        {
            var plan = new DayPlan(1, 720f, null);

            Assert.AreEqual(0, plan.Events.Count);
        }

        [Test]
        public void New_SortsEventsByTime()
        {
            var plan = new DayPlan(2, 720f, new[]
            {
                new DayEventEntry(300f, "later"),
                new DayEventEntry(10f, "first"),
                new DayEventEntry(120f, "middle"),
            });

            CollectionAssert.AreEqual(new[] { "first", "middle", "later" }, plan.Events.Select(e => e.EventId));
        }

        [Test]
        public void New_KeepsOrderOfEventsAtTheSameTime()
        {
            var plan = new DayPlan(2, 720f, new[]
            {
                new DayEventEntry(60f, "a"),
                new DayEventEntry(60f, "b"),
                new DayEventEntry(60f, "c"),
            });

            CollectionAssert.AreEqual(new[] { "a", "b", "c" }, plan.Events.Select(e => e.EventId));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void New_WithNonPositiveDayNumber_Throws(int day)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DayPlan(day, 720f, null));
        }

        [TestCase(0f)]
        [TestCase(-5f)]
        public void New_WithNonPositiveDuration_Throws(float duration)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DayPlan(1, duration, null));
        }

        [Test]
        public void New_WithNullEntry_Throws()
        {
            Assert.Throws<ArgumentException>(() => new DayPlan(1, 720f, new DayEventEntry[] { null }));
        }

        [Test]
        public void Entry_WithNegativeTime_Throws()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DayEventEntry(-1f, "x"));
        }

        [TestCase(null)]
        [TestCase("")]
        public void Entry_WithoutEventId_Throws(string id)
        {
            Assert.Throws<ArgumentException>(() => new DayEventEntry(1f, id));
        }
    }
}
