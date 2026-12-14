using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public class DayEventsTests
    {
        [Test]
        public void DayStarted_PublishedOnBus_ReachesListenerWithDayNumber()
        {
            // Arrange
            var bus = new EventBus();
            DayStarted? received = null;
            bus.Subscribe<DayStarted>(e => received = e);

            // Act
            bus.Publish(new DayStarted(3));

            // Assert
            Assert.IsTrue(received.HasValue);
            Assert.AreEqual(3, received.Value.DayNumber);
        }

        [Test]
        public void DayEnded_PublishedOnBus_ReachesListenerWithDayNumber()
        {
            var bus = new EventBus();
            var ended = new List<int>();
            bus.Subscribe<DayEnded>(e => ended.Add(e.DayNumber));

            bus.Publish(new DayEnded(2));

            CollectionAssert.AreEqual(new[] { 2 }, ended);
        }

        [Test]
        public void DayEventTriggered_PublishedOnBus_CarriesDayAndEventId()
        {
            var bus = new EventBus();
            DayEventTriggered? received = null;
            bus.Subscribe<DayEventTriggered>(e => received = e);

            bus.Publish(new DayEventTriggered(2, "cheater_arrives"));

            Assert.AreEqual(2, received.Value.DayNumber);
            Assert.AreEqual("cheater_arrives", received.Value.EventId);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void DayStarted_WithNonPositiveDay_Throws(int day)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DayStarted(day));
        }

        [TestCase(0)]
        [TestCase(-4)]
        public void DayEnded_WithNonPositiveDay_Throws(int day)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DayEnded(day));
        }

        [TestCase(0, "x")]
        public void DayEventTriggered_WithNonPositiveDay_Throws(int day, string id)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DayEventTriggered(day, id));
        }

        [TestCase(null)]
        [TestCase("")]
        public void DayEventTriggered_WithoutEventId_Throws(string id)
        {
            Assert.Throws<ArgumentException>(() => new DayEventTriggered(1, id));
        }

        [Test]
        public void DayEvents_AreDistinctTypes_ListenersDoNotCrossReceive()
        {
            var bus = new EventBus();
            var startedCount = 0;
            bus.Subscribe<DayStarted>(_ => startedCount++);

            bus.Publish(new DayEnded(1));
            bus.Publish(new DayEventTriggered(1, "x"));

            Assert.AreEqual(0, startedCount);
        }
    }
}
