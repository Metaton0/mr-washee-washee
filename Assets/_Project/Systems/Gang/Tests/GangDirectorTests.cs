using System.Collections.Generic;
using System.Linq;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Gang.Tests
{
    public sealed class GangDirectorTests
    {
        private static readonly PlayerId A = new PlayerId(1);
        private static readonly PlayerId B = new PlayerId(2);

        private EventBus _bus;
        private Treasury _treasury;
        private List<PlayerId> _players;
        private GangDirector _gang;
        private readonly List<IGameEvent> _events = new List<IGameEvent>();

        private static GangSettings Settings() => new GangSettings("day3_harac", 3, "gang_arrives", "gang",
            harac: 600, fightLossTake: 900, decisionSeconds: 30f, fightTimeLimitSeconds: 90f, playerDownSeconds: 3f,
            hitsToKnockDownPlayer: 2);

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(1500, _bus, isAuthority: true);
            _players = new List<PlayerId> { A, B };
            _events.Clear();
            _gang = new GangDirector(Settings(), _bus, _treasury, () => _players, _ => new GangScale(1f, 2));
            _bus.Subscribe<GangArrived>(e => _events.Add(e));
            _bus.Subscribe<GangFightStarted>(e => _events.Add(e));
            _bus.Subscribe<GangResolved>(e => _events.Add(e));
            _bus.Subscribe<BrawlHappened>(e => _events.Add(e));
            _bus.Subscribe<PlayerKnockedDown>(e => _events.Add(e));
            _bus.Subscribe<PlayerGotUp>(e => _events.Add(e));
        }

        [TearDown]
        public void TearDown() => _gang.Dispose();

        private void ArriveOnDay3() => _bus.Publish(new DayEventTriggered(3, "gang_arrives"));

        private GangResolved Resolved() => _events.OfType<GangResolved>().Single();

        private int ProtectionExpense() =>
            _treasury.GetLedger().Where(l => l.Category == MoneyCategories.GangProtection).Sum(l => l.Expense);

        [Test]
        public void ArrivesOnlyOnDay3Event()
        {
            _bus.Publish(new DayEventTriggered(2, "gang_arrives"));
            _bus.Publish(new DayEventTriggered(3, "cheater_arrives"));
            Assert.AreEqual(GangPhase.Idle, _gang.Phase);

            ArriveOnDay3();

            Assert.AreEqual(GangPhase.Deciding, _gang.Phase);
            var arrived = _events.OfType<GangArrived>().Single();
            Assert.AreEqual(600, arrived.Demand);
            Assert.AreEqual(2, arrived.MemberCount);
        }

        [Test]
        public void Pay_TakesHarac_ShowsInLedger()
        {
            ArriveOnDay3();

            Assert.IsTrue(_gang.Pay(A));

            Assert.AreEqual(GangPhase.Done, _gang.Phase);
            Assert.AreEqual(GangOutcome.Paid, Resolved().Outcome);
            Assert.AreEqual(600, Resolved().AmountTaken);
            Assert.AreEqual(900, _treasury.CleanBalance);
            Assert.AreEqual(600, ProtectionExpense());
            Assert.AreEqual(GangOutcome.Paid, _gang.Outcomes["day3_harac"]);
            Assert.IsFalse(_events.OfType<BrawlHappened>().Any());
        }

        [Test]
        public void Pay_NotEnoughMoney_TakesWhatThereIs()
        {
            _treasury.Extract(1200, MoneyCategories.Upgrade);
            ArriveOnDay3();

            _gang.Pay(A);

            Assert.AreEqual(300, Resolved().AmountTaken);
            Assert.AreEqual(0, _treasury.CleanBalance);
        }

        [Test]
        public void Refuse_StartsBigBrawl()
        {
            ArriveOnDay3();

            Assert.IsTrue(_gang.Refuse(B));

            Assert.AreEqual(GangPhase.Fighting, _gang.Phase);
            Assert.AreEqual(90f, _events.OfType<GangFightStarted>().Single().TimeLimitSeconds);
            var brawl = _events.OfType<BrawlHappened>().Single();
            Assert.AreEqual(BrawlScale.Major, brawl.Scale);
            Assert.AreEqual(BrawlAreas.LaundromatId, brawl.LocationId);
            Assert.IsFalse(_gang.Pay(A), "Kavga başladıktan sonra ödenemez.");
        }

        [Test]
        public void DecisionTimeout_CountsAsRefusal()
        {
            ArriveOnDay3();

            _gang.Tick(29f);
            Assert.AreEqual(GangPhase.Deciding, _gang.Phase);
            _gang.Tick(1.5f);

            Assert.AreEqual(GangPhase.Fighting, _gang.Phase);
        }

        [Test]
        public void ThrowingAllMembersOut_WinsFight_NoMoneyTaken()
        {
            ArriveOnDay3();
            _gang.Refuse(A);

            _bus.Publish(new ThrownOut("gang_10"));
            _bus.Publish(new ThrownOut("gang_10"));
            _bus.Publish(new ThrownOut("persistent_11"));
            Assert.AreEqual(GangPhase.Fighting, _gang.Phase, "Aynı çeteci iki kez sayılmaz, müşteri sayılmaz.");

            _bus.Publish(new ThrownOut("gang_12"));

            Assert.AreEqual(GangOutcome.FightWon, Resolved().Outcome);
            Assert.AreEqual(0, Resolved().AmountTaken);
            Assert.AreEqual(1500, _treasury.CleanBalance);
        }

        [Test]
        public void TimeLimit_LosesFight_GangTakesExtra()
        {
            ArriveOnDay3();
            _gang.Refuse(A);

            _gang.Tick(91f);

            Assert.AreEqual(GangOutcome.FightLost, Resolved().Outcome);
            Assert.AreEqual(900, Resolved().AmountTaken);
            Assert.AreEqual(900, ProtectionExpense());
        }

        [Test]
        public void PlayerKnockedDown_AfterHits_GetsUpAfter3Seconds()
        {
            ArriveOnDay3();
            _gang.Refuse(A);

            Assert.IsFalse(_gang.HitPlayer(A));
            Assert.IsTrue(_gang.HitPlayer(A));
            Assert.IsTrue(_gang.IsPlayerDown(A));
            Assert.AreEqual(3f, _events.OfType<PlayerKnockedDown>().Single().Seconds);
            Assert.IsFalse(_gang.HitPlayer(A), "Yerdekine vuruş sayılmaz.");

            _gang.Tick(2.9f);
            Assert.IsTrue(_gang.IsPlayerDown(A));
            _gang.Tick(0.2f);

            Assert.IsFalse(_gang.IsPlayerDown(A));
            Assert.AreEqual(A, _events.OfType<PlayerGotUp>().Single().Player);
            Assert.AreEqual(GangPhase.Fighting, _gang.Phase);
        }

        [Test]
        public void AllFightersDown_LosesFight_AndEveryoneGetsUp()
        {
            ArriveOnDay3();
            _gang.Refuse(A);

            _gang.HitPlayer(A);
            _gang.HitPlayer(A);
            Assert.AreEqual(GangPhase.Fighting, _gang.Phase);
            _gang.HitPlayer(B);
            _gang.HitPlayer(B);

            Assert.AreEqual(GangOutcome.FightLost, Resolved().Outcome);
            Assert.AreEqual(2, _events.OfType<PlayerGotUp>().Count());
        }

        [Test]
        public void PlayerLeavingMidFight_RemainingDownPlayerLoses()
        {
            ArriveOnDay3();
            _gang.Refuse(A);
            _gang.HitPlayer(A);
            _gang.HitPlayer(A);

            _bus.Publish(new PlayerLeft(B));

            Assert.AreEqual(GangOutcome.FightLost, Resolved().Outcome);
        }

        [Test]
        public void PlayerScaling_ScalesDemandAndMembers()
        {
            _gang.Dispose();
            _gang = new GangDirector(Settings(), _bus, _treasury, () => _players, n => new GangScale(0.65f, n));

            ArriveOnDay3();

            Assert.AreEqual(390, _gang.Demand);
            Assert.AreEqual(585, _gang.LossTake);
            Assert.AreEqual(2, _gang.MemberCount);
        }

        [Test]
        public void ResolvedEncounter_DoesNotComeAgain()
        {
            ArriveOnDay3();
            _gang.Pay(A);
            _bus.Publish(new DayEnded(3));

            Assert.AreEqual(GangPhase.Idle, _gang.Phase);
            ArriveOnDay3();

            Assert.AreEqual(GangPhase.Idle, _gang.Phase);
            Assert.AreEqual(1, _events.OfType<GangArrived>().Count());
        }

        [Test]
        public void DayEnds_WhileDeciding_CountsAsPaid_WhileFighting_CountsAsLost()
        {
            ArriveOnDay3();
            _bus.Publish(new DayEnded(3));
            Assert.AreEqual(GangOutcome.Paid, _gang.Outcomes["day3_harac"]);

            _gang.Restore(null);
            ArriveOnDay3();
            _gang.Refuse(A);
            _bus.Publish(new DayEnded(3));

            Assert.AreEqual(GangOutcome.FightLost, _gang.Outcomes["day3_harac"]);
        }

        [Test]
        public void ChoicesOutsideDecision_AreIgnored()
        {
            Assert.IsFalse(_gang.Pay(A));
            Assert.IsFalse(_gang.Refuse(A));
            Assert.IsFalse(_gang.HitPlayer(A));
            Assert.IsEmpty(_events);
        }
    }
}
