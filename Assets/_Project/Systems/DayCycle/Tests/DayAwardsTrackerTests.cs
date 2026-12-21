using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.DayCycle.Tests
{
    public sealed class DayAwardsTrackerTests
    {
        private static readonly PlayerId P1 = new PlayerId(1);
        private static readonly PlayerId P2 = new PlayerId(2);

        private static AwardSettings Settings() => new AwardSettings(6, 3, 2, 1, 1, 3, 3, new[]
        {
            AwardIds.CheatHunter, AwardIds.Brawler, AwardIds.Bouncer, AwardIds.Breaker, AwardIds.BigLoser, AwardIds.Fixer, AwardIds.Zen
        });

        [Test]
        public void DayEnded_AfterEvents_PublishesAwards()
        {
            var bus = new EventBus();
            using (new DayAwardsTracker(bus, Settings(), () => new[] { P1, P2 }))
            {
                DayAwardsReady? ready = null;
                bus.Subscribe<DayAwardsReady>(e => ready = e);

                bus.Publish(new DayStarted(2));
                bus.Publish(new PropBroken(7, "chair", 30, default));
                bus.Publish(new PropBrokenBy(7, P1, 30));
                bus.Publish(new NpcKnockedDownBy("customer_3", P2));
                bus.Publish(new NpcThrownOutBy("customer_3", P2));
                bus.Publish(new DayEnded(2));

                Assert.IsTrue(ready.HasValue);
                Assert.AreEqual(2, ready.Value.DayNumber);
                Assert.AreEqual(new AwardResult(AwardIds.Mvp, P2, 3), ready.Value.Awards[0]);
                Assert.IsTrue(ready.Value.Awards.Any(a => a.AwardId == AwardIds.BigLoser && a.Player.Equals(P1) && a.Value == 30));
            }
        }

        [Test]
        public void DayStarted_AfterEvents_ResetsStats()
        {
            var bus = new EventBus();
            using (var tracker = new DayAwardsTracker(bus, Settings(), null))
            {
                bus.Publish(new NpcKnockedDownBy("customer_1", P1));
                bus.Publish(new DayStarted(3));

                Assert.IsEmpty(tracker.Stats.Players);
            }
        }

        [Test]
        public void CheatEvents_Published_CountedPerPlayer()
        {
            var bus = new EventBus();
            using (var tracker = new DayAwardsTracker(bus, Settings(), null))
            {
                bus.Publish(new CheatAccused(1, 0, P1, CheatAccusationResult.FalseAccusation, "sleeve_card"));
                bus.Publish(new CheaterCaught(2, "sleeve_card", 0, P2));

                Assert.AreEqual(1, tracker.Stats.For(P1).FalseAccusations);
                Assert.AreEqual(1, tracker.Stats.For(P2).CheatersCaught);
                Assert.AreEqual(1, tracker.Stats.CheatersCaughtTotal);
            }
        }

        [Test]
        public void Dispose_ThenEvents_NotCounted()
        {
            var bus = new EventBus();
            var tracker = new DayAwardsTracker(bus, Settings(), null);
            tracker.Dispose();

            bus.Publish(new NpcKnockedDownBy("customer_1", P1));

            Assert.IsEmpty(tracker.Stats.Players);
        }
    }
}
