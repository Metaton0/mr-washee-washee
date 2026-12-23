using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.DayCycle.Tests
{
    public sealed class AwardCalculatorTests
    {
        private static readonly PlayerId P1 = new PlayerId(1);
        private static readonly PlayerId P2 = new PlayerId(2);
        private static readonly PlayerId P3 = new PlayerId(3);

        private static AwardSettings Settings(int max = 6) => new AwardSettings(max, 3, 2, 1, 1, 3, 3, new[]
        {
            AwardIds.CheatHunter, AwardIds.Brawler, AwardIds.Bouncer, AwardIds.Breaker, AwardIds.BigLoser, AwardIds.Fixer, AwardIds.Zen
        });

        [Test]
        public void Calculate_EmptyDay_NoAwardsAndQuietHeadline()
        {
            var result = AwardCalculator.Calculate(new DayStats(), new[] { P1, P2 }, Settings());

            Assert.IsEmpty(result.Awards);
            Assert.AreEqual(HeadlineKeys.Quiet, result.HeadlineKey);
        }

        [Test]
        public void Calculate_WeightedScores_MvpFirst()
        {
            var stats = new DayStats();
            stats.For(P1).KnockDowns = 4; // 4 puan
            stats.For(P2).CheatersCaught = 2; // 6 puan

            var result = AwardCalculator.Calculate(stats, new[] { P1, P2 }, Settings());

            Assert.AreEqual(new AwardResult(AwardIds.Mvp, P2, 6), result.Awards[0]);
        }

        [Test]
        public void Calculate_Tie_LowerPlayerIdWins()
        {
            var stats = new DayStats();
            stats.For(P3).PropsBroken = 2;
            stats.For(P2).PropsBroken = 2;

            var result = AwardCalculator.Calculate(stats, new[] { P2, P3 }, Settings());

            var breaker = result.Awards.Single(a => a.AwardId == AwardIds.Breaker);
            Assert.AreEqual(P2, breaker.Player);
        }

        [Test]
        public void Calculate_ZeroValue_AwardSkipped()
        {
            var stats = new DayStats();
            stats.For(P1).CheatersCaught = 1;

            var result = AwardCalculator.Calculate(stats, new[] { P1, P2 }, Settings());

            Assert.IsFalse(result.Awards.Any(a => a.AwardId == AwardIds.Breaker));
            Assert.IsFalse(result.Awards.Any(a => a.AwardId == AwardIds.Brawler));
            Assert.IsTrue(result.Awards.Any(a => a.AwardId == AwardIds.CheatHunter && a.Player.Equals(P1)));
        }

        [Test]
        public void Calculate_ManyWinners_CappedAtMaxInPriorityOrder()
        {
            var stats = new DayStats();
            var p = stats.For(P1);
            p.CheatersCaught = 1;
            p.KnockDowns = 1;
            p.ThrownOut = 1;
            p.PropsBroken = 1;
            p.RepairCost = 30;
            p.MachineRepairs = 1;

            var result = AwardCalculator.Calculate(stats, new[] { P1 }, Settings(max: 3));

            Assert.AreEqual(3, result.Awards.Count);
            Assert.AreEqual(AwardIds.Mvp, result.Awards[0].AwardId);
            Assert.AreEqual(AwardIds.CheatHunter, result.Awards[1].AwardId);
            Assert.AreEqual(AwardIds.Brawler, result.Awards[2].AwardId);
        }

        [Test]
        public void Calculate_OthersFought_ZenGoesToFirstCalmPlayer()
        {
            var stats = new DayStats();
            stats.For(P1).KnockDowns = 2;

            var result = AwardCalculator.Calculate(stats, new[] { P1, P2, P3 }, Settings());

            var zen = result.Awards.Single(a => a.AwardId == AwardIds.Zen);
            Assert.AreEqual(P2, zen.Player);
        }

        [Test]
        public void Calculate_SinglePlayer_NoZenButOtherAwards()
        {
            var stats = new DayStats();
            stats.For(P1).ThrownOut = 1;

            var result = AwardCalculator.Calculate(stats, new[] { P1 }, Settings());

            Assert.IsFalse(result.Awards.Any(a => a.AwardId == AwardIds.Zen));
            Assert.IsTrue(result.Awards.Any(a => a.AwardId == AwardIds.Bouncer));
        }

        [Test]
        public void Calculate_EveryoneCalm_NoZen()
        {
            var stats = new DayStats();
            stats.For(P1).MachineRepairs = 1;

            var result = AwardCalculator.Calculate(stats, new[] { P1, P2 }, Settings());

            Assert.IsFalse(result.Awards.Any(a => a.AwardId == AwardIds.Zen));
        }

        [Test]
        public void Calculate_PlayerOnlyInStats_IsCounted()
        {
            var stats = new DayStats();
            stats.For(P3).KnockDowns = 1;

            var result = AwardCalculator.Calculate(stats, null, Settings());

            Assert.AreEqual(P3, result.Awards[0].Player);
        }

        [TestCase(true, null, 10, 10, 0, HeadlineKeys.Raided)]
        [TestCase(false, GangOutcome.FightWon, 10, 0, 0, HeadlineKeys.GangWon)]
        [TestCase(false, GangOutcome.Paid, 0, 0, 0, HeadlineKeys.GangPaid)]
        [TestCase(false, null, 3, 5, 5, HeadlineKeys.PropsSmashed)]
        [TestCase(false, null, 2, 1, 5, HeadlineKeys.CheatersCaught)]
        [TestCase(false, null, 0, 0, 3, HeadlineKeys.Brawls)]
        [TestCase(false, null, 2, 0, 2, HeadlineKeys.Quiet)]
        public void Headline_ByPriority_PicksBiggestEvent(bool raided, GangOutcome? gang, int props, int cheaters, int brawls, string expected)
        {
            var stats = new DayStats
            {
                Raided = raided,
                Gang = gang,
                PropsBrokenTotal = props,
                CheatersCaughtTotal = cheaters,
                Brawls = brawls
            };

            Assert.AreEqual(expected, AwardCalculator.Headline(stats, Settings()));
        }

        [Test]
        public void Calculate_SameStatsAnyRosterOrder_SameResult()
        {
            DayStats Make()
            {
                var s = new DayStats();
                s.For(P2).KnockDowns = 3;
                s.For(P1).PropsBroken = 1;
                s.For(P1).RepairCost = 120;
                return s;
            }

            var a = AwardCalculator.Calculate(Make(), new[] { P1, P2 }, Settings());
            var b = AwardCalculator.Calculate(Make(), new[] { P2, P1 }, Settings());

            CollectionAssert.AreEqual(a.Awards.ToList(), b.Awards.ToList());
        }
    }
}
