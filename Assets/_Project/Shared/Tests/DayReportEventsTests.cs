using System;
using System.Collections.Generic;
using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public class DayReportEventsTests
    {
        [Test]
        public void DayReportConfirmed_PublishedOnBus_ReachesListenerWithDayNumber()
        {
            // Arrange
            var bus = new EventBus();
            var confirmed = new List<int>();
            bus.Subscribe<DayReportConfirmed>(e => confirmed.Add(e.DayNumber));

            // Act
            bus.Publish(new DayReportConfirmed(4));

            // Assert
            CollectionAssert.AreEqual(new[] { 4 }, confirmed);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void DayReportConfirmed_WithDayBelowOne_Throws(int day)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new DayReportConfirmed(day));
        }
    }
}
