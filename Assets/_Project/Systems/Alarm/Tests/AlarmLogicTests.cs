using System.Collections.Generic;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Alarm.Tests
{
    public sealed class AlarmLogicTests
    {
        private const int Spots = 4;
        private EventBus _bus;
        private AlarmLogic _alarm;
        private List<SuspicionIncidentKind> _incidents;
        private List<AlarmEnded> _ended;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _incidents = new List<SuspicionIncidentKind>();
            _ended = new List<AlarmEnded>();
            _bus.Subscribe<SuspicionIncident>(e => _incidents.Add(e.Kind));
            _bus.Subscribe<AlarmEnded>(_ended.Add);
            _alarm = new AlarmLogic(_bus, Rules(), Spots);
            _bus.Publish(new DayStarted(4));
        }

        [TearDown]
        public void TearDown() => _alarm.Dispose();

        private static AlarmRules Rules() => new AlarmRules(countdownSeconds: 15f, fullTeam: 3, extraSecondsPerMissingPlayer: 6f,
            cooldownSeconds: 5f, askDelaySeconds: 2f, patienceSeconds: 9f, lookSeconds: 1f, falseAlarmMoodLoss: 12f);

        private void LookAtEverything()
        {
            for (var i = 0; i < _alarm.Route.Count; i++)
            {
                _alarm.Look(i);
            }
        }

        [TestCase(1, 27f)]
        [TestCase(2, 21f)]
        [TestCase(3, 15f)]
        [TestCase(5, 15f)]
        public void Countdown_IsLongerForSmallTeams(int players, float seconds)
        {
            Assert.IsTrue(_alarm.Ring(players));
            Assert.AreEqual(seconds, _alarm.TimeLeft, 0.001f);
        }

        [Test]
        public void Ring_OnlyWhileDayRuns()
        {
            _bus.Publish(new DayEnded(4));
            Assert.IsFalse(_alarm.Ring(1));
        }

        [Test]
        public void FalseAlarm_CostsMood_AndCoolsDown()
        {
            _alarm.Ring(3);
            _alarm.Tick(15f);

            Assert.AreEqual(AlarmPhase.Idle, _alarm.Phase);
            Assert.AreEqual(AlarmResult.FalseAlarm, _ended[0].Result);
            Assert.AreEqual(12f, _ended[0].MoodLoss);
            Assert.IsEmpty(_incidents);
            Assert.IsFalse(_alarm.CanRing);
            _alarm.Tick(5f);
            Assert.IsTrue(_alarm.CanRing);
        }

        [Test]
        public void EverythingHidden_LowersSuspicion()
        {
            _alarm.BeginInspection();
            _alarm.Ring(1);
            for (var i = 0; i < Spots; i++)
            {
                Assert.IsTrue(_alarm.Hide(i));
            }

            LookAtEverything();
            Assert.IsTrue(_alarm.Verdict());
            _alarm.FinishInspection();

            Assert.AreEqual(new[] { SuspicionIncidentKind.InspectionClean }, _incidents);
            Assert.AreEqual(AlarmResult.Clean, _ended[0].Result);
            Assert.AreEqual(0f, _ended[0].MoodLoss);
        }

        [Test]
        public void EachExposedThing_AddsSuspicion()
        {
            _alarm.BeginInspection();
            _alarm.Ring(3);
            _alarm.Hide(0);
            _alarm.Hide(2);

            LookAtEverything();
            Assert.IsFalse(_alarm.Verdict());
            _alarm.FinishInspection();

            Assert.AreEqual(new[] { SuspicionIncidentKind.InspectionExposed, SuspicionIncidentKind.InspectionExposed }, _incidents);
            Assert.AreEqual(2, _ended[0].Exposed);
            Assert.AreEqual(AlarmResult.Caught, _ended[0].Result);
        }

        [Test]
        public void WithoutBell_InspectorWalksInAfterPatience()
        {
            _alarm.BeginInspection();
            Assert.IsFalse(_alarm.MayEnter(8.9f));
            Assert.IsTrue(_alarm.MayEnter(9f));
        }

        [Test]
        public void WithBell_InspectorWaitsForCountdown()
        {
            _alarm.BeginInspection();
            _alarm.Ring(3);
            Assert.IsFalse(_alarm.MayEnter(60f));
            _alarm.Tick(15f);
            Assert.AreEqual(AlarmPhase.Inspection, _alarm.Phase);
            Assert.IsTrue(_alarm.MayEnter(0f));
            Assert.IsTrue(_alarm.NeedsHiding(1), "Polis bakana kadar hâlâ örtülebilir.");
        }

        [Test]
        public void MissingThing_IsSkipped()
        {
            _alarm.SetPresent(1, false);
            _alarm.BeginInspection();
            _alarm.Ring(3);
            Assert.AreEqual(new[] { 0, 2, 3 }, _alarm.Route);
            Assert.IsFalse(_alarm.Hide(1));
        }

        [Test]
        public void Hide_WorksOnlyDuringAlarm_AndOnce()
        {
            Assert.IsFalse(_alarm.Hide(0));
            _alarm.Ring(3);
            Assert.IsTrue(_alarm.Hide(0));
            Assert.IsFalse(_alarm.Hide(0));
        }

        [Test]
        public void CoversStay_UntilInspectorIsGone()
        {
            _alarm.BeginInspection();
            _alarm.Ring(3);
            _alarm.Hide(0);
            _alarm.Tick(15f);
            LookAtEverything();
            _alarm.Verdict();
            Assert.IsTrue(_alarm.IsHidden(0));
            _alarm.FinishInspection();
            Assert.IsFalse(_alarm.IsHidden(0));
        }

        [Test]
        public void DayEnd_CancelsAlarm_WithoutPenalty()
        {
            _alarm.BeginInspection();
            _alarm.Ring(3);
            _bus.Publish(new DayEnded(4));
            Assert.AreEqual(AlarmResult.Cancelled, _ended[0].Result);
            Assert.AreEqual(0f, _ended[0].MoodLoss);
            Assert.IsFalse(_alarm.Inspecting);
        }

        // ---- Gizli geçit (dönen dolap, öneri) ----

        private const int Gate = 0;

        private void WithGate()
        {
            _alarm.Dispose();
            _alarm = new AlarmLogic(_bus, Rules(), Spots, Gate);
            _bus.Publish(new DayStarted(4));
        }

        [Test]
        public void BellRang_AndCabinetClosed_RoomIsNeverFound()
        {
            WithGate();
            _alarm.SetHidden(Gate, true);
            _alarm.BeginInspection();
            _alarm.Ring(1);
            for (var i = 0; i < Spots; i++)
            {
                Assert.IsFalse(_alarm.NeedsHiding(i), "Dolap kapalı: örtülecek bir şey yok.");
            }

            Assert.IsTrue(_alarm.IsGate(0));
            Assert.IsFalse(_alarm.Look(0));
            Assert.IsFalse(_alarm.RoomFound);
            Assert.AreEqual(new[] { Gate }, _alarm.Route, "Rafa bakıp döner.");
            Assert.IsTrue(_alarm.StayedOutside);
            Assert.IsTrue(_alarm.Verdict());
            _alarm.FinishInspection();
            Assert.AreEqual(new[] { SuspicionIncidentKind.InspectionClean }, _incidents);
            Assert.AreEqual(AlarmResult.Clean, _ended[0].Result);
        }

        [Test]
        public void CabinetLeftOpen_CoversAreThePlanB()
        {
            WithGate();
            _alarm.BeginInspection();
            _alarm.Ring(1);
            Assert.IsTrue(_alarm.NeedsHiding(Gate));
            Assert.IsTrue(_alarm.Hide(1));
            Assert.IsTrue(_alarm.Look(0), "Açık dolap");
            _alarm.SetHidden(Gate, true);
            Assert.IsTrue(_alarm.NeedsHiding(2), "İçeri girdi: dolabı arkasından kapatmak yetmez.");
            Assert.IsTrue(_alarm.Hide(2));
            Assert.AreEqual(Spots, _alarm.Route.Count);
            Assert.IsFalse(_alarm.Look(1));
            Assert.IsFalse(_alarm.Look(2));
            Assert.IsTrue(_alarm.Look(3));
            Assert.IsFalse(_alarm.Verdict());
        }

        [Test]
        public void NoBell_HeHearsTheMusicBehindTheClosedCabinet()
        {
            WithGate();
            _alarm.SetHidden(Gate, true);
            _alarm.BeginInspection();
            Assert.IsFalse(_alarm.Look(0), "Dolabın kendisi şüphe yazmaz.");
            Assert.IsTrue(_alarm.RoomFound);
            Assert.IsFalse(_alarm.StayedOutside);
            Assert.AreEqual(Spots, _alarm.Route.Count);
            Assert.IsTrue(_alarm.Ring(1), "İçeri yürürken hâlâ örtülebilir.");
            Assert.IsTrue(_alarm.NeedsHiding(1));
        }

        [Test]
        public void ClosedCabinet_StaysClosed_WhenTheBellRings()
        {
            WithGate();
            _alarm.SetHidden(Gate, true);
            _alarm.Ring(3);
            Assert.IsTrue(_alarm.IsHidden(Gate));
            _alarm.Tick(15f);
            Assert.IsTrue(_alarm.IsHidden(Gate), "Alarm bitince örtüler kalkar, dolap olduğu gibi kalır.");
        }
    }
}
