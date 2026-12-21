using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.UI.Tests
{
    public sealed class DayAwardsFlowTests
    {
        private static DayAwardsReady Awards(int day) =>
            new DayAwardsReady(day, "ledger.headline.quiet", new[] { new AwardResult("award.mvp", new PlayerId(0), 3) });

        [Test]
        public void AwardsReady_Published_Opens()
        {
            var bus = new EventBus();
            using (var flow = new DayAwardsFlow(bus, 25f, true))
            {
                var shown = 0;
                flow.Shown += _ => shown++;

                bus.Publish(Awards(2));

                Assert.IsTrue(flow.IsOpen);
                Assert.AreEqual(1, shown);
                Assert.AreEqual(25f, flow.Remaining);
            }
        }

        [Test]
        public void Tick_PastShowSeconds_Closes()
        {
            var bus = new EventBus();
            using (var flow = new DayAwardsFlow(bus, 5f, false))
            {
                var closed = 0;
                flow.Closed += () => closed++;
                bus.Publish(Awards(1));

                flow.Tick(4f);
                Assert.IsTrue(flow.IsOpen);
                flow.Tick(1.5f);

                Assert.IsFalse(flow.IsOpen);
                Assert.AreEqual(1, closed);
            }
        }

        [Test]
        public void Skip_OnHost_PublishesDismissedAndCloses()
        {
            var bus = new EventBus();
            using (var flow = new DayAwardsFlow(bus, 25f, true))
            {
                DayAwardsDismissed? dismissed = null;
                bus.Subscribe<DayAwardsDismissed>(e => dismissed = e);
                bus.Publish(Awards(3));

                flow.Skip();

                Assert.IsTrue(dismissed.HasValue);
                Assert.AreEqual(3, dismissed.Value.DayNumber);
                Assert.IsFalse(flow.IsOpen);
            }
        }

        [Test]
        public void Skip_OnClient_ClosesLocallyWithoutPublishing()
        {
            var bus = new EventBus();
            using (var flow = new DayAwardsFlow(bus, 25f, false))
            {
                var published = false;
                bus.Subscribe<DayAwardsDismissed>(_ => published = true);
                bus.Publish(Awards(3));

                flow.Skip();

                Assert.IsFalse(published);
                Assert.IsFalse(flow.IsOpen);
            }
        }

        [Test]
        public void Dismissed_ForOtherDay_KeepsOpen()
        {
            var bus = new EventBus();
            using (var flow = new DayAwardsFlow(bus, 25f, false))
            {
                bus.Publish(Awards(4));

                bus.Publish(new DayAwardsDismissed(3));

                Assert.IsTrue(flow.IsOpen);
            }
        }

        [Test]
        public void DayStarted_WhileOpen_Closes()
        {
            var bus = new EventBus();
            using (var flow = new DayAwardsFlow(bus, 25f, false))
            {
                bus.Publish(Awards(4));

                bus.Publish(new DayStarted(5));

                Assert.IsFalse(flow.IsOpen);
            }
        }
    }
}
