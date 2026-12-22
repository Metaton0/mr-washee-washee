using System;
using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Suspicion.Tests
{
    public class SuspicionMeterTests
    {
        private EventBus _bus;
        private List<SuspicionChanged> _changes;
        private SuspicionMeter _meter;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _changes = new List<SuspicionChanged>();
            _bus.Subscribe<SuspicionChanged>(_changes.Add);
        }

        [TearDown]
        public void TearDown() => _meter?.Dispose();

        private SuspicionMeter Host() => _meter = new SuspicionMeter(TestRules.Docs(), _bus, isAuthority: true);

        private SuspicionMeter Client() => _meter = new SuspicionMeter(TestRules.Docs(), _bus, isAuthority: false);

        private void StartDay(int day) => _bus.Publish(new DayStarted(day));

        private void Incident(SuspicionIncidentKind kind) => _bus.Publish(new SuspicionIncident(kind));

        [Test]
        public void New_StartsAtZeroHidden()
        {
            var meter = Host();

            Assert.AreEqual(0f, meter.Value);
            Assert.AreEqual(0f, meter.Excess);
            Assert.IsFalse(meter.IsRevealed);
            Assert.AreEqual(SuspicionLevel.Calm, meter.Level);
        }

        [Test]
        public void MajorBrawl_RaisesSuspicion()
        {
            var meter = Host();
            StartDay(1);

            _bus.Publish(new BrawlHappened(BrawlScale.Major, "casino"));

            Assert.AreEqual(TestRules.MajorBrawl, meter.Value);
            Assert.AreEqual(TestRules.MajorBrawl, _changes.Last().Value);
        }

        [Test]
        public void SmallBrawl_DoesNotChangeSuspicion()
        {
            var meter = Host();

            _bus.Publish(new BrawlHappened(BrawlScale.Small, "casino"));

            Assert.AreEqual(0f, meter.Value);
            Assert.AreEqual(0, _changes.Count);
        }

        [Test]
        public void ThrownOut_RaisesSuspicion()
        {
            var meter = Host();

            _bus.Publish(new ThrownOut("npc_1"));

            Assert.AreEqual(TestRules.ThrownOut, meter.Value);
        }

        [TestCase(SuspicionIncidentKind.CopLedIntoCasino, 20f)]
        [TestCase(SuspicionIncidentKind.CopThrownOut, 8f)]
        [TestCase(SuspicionIncidentKind.LaunderingNearCop, 5f)]
        [TestCase(SuspicionIncidentKind.LaunderingOverThreshold, 4f)]
        [TestCase(SuspicionIncidentKind.UnauthorizedCasinoEntry, 3f)]
        [TestCase(SuspicionIncidentKind.FalseCheatAccusation, 2f)]
        [TestCase(SuspicionIncidentKind.MarkedMoneyLaundered, 10f)]
        [TestCase(SuspicionIncidentKind.Renovation, 10f)]
        public void RaisingIncident_AddsDocsAmount(SuspicionIncidentKind kind, float expected)
        {
            var meter = Host();

            Incident(kind);

            Assert.AreEqual(expected, meter.Value, 0.0001f);
        }

        [Test]
        public void CopServedAsCustomer_LowersSuspicion()
        {
            var meter = Host();
            Incident(SuspicionIncidentKind.CopLedIntoCasino);

            Incident(SuspicionIncidentKind.CopServedAsCustomer);

            Assert.AreEqual(17f, meter.Value, 0.0001f);
        }

        [Test]
        public void Decrease_NeverGoesBelowZero()
        {
            var meter = Host();
            Incident(SuspicionIncidentKind.FalseCheatAccusation);

            Incident(SuspicionIncidentKind.CopServedAsCustomer);

            Assert.AreEqual(0f, meter.Value);
        }

        [Test]
        public void LaundryCustomerServed_IsCappedPerDay()
        {
            var meter = Host();
            StartDay(1);
            Incident(SuspicionIncidentKind.CopLedIntoCasino);

            // 0,5 × 20 = 10, ama günlük sınır 6.
            for (var i = 0; i < 20; i++)
            {
                Incident(SuspicionIncidentKind.LaundryCustomerServed);
            }

            Assert.AreEqual(14f, meter.Value, 0.0001f);
        }

        [Test]
        public void LaundryCustomerCap_ResetsEachDay()
        {
            var meter = Host();
            StartDay(1);
            Incident(SuspicionIncidentKind.CopLedIntoCasino);
            Incident(SuspicionIncidentKind.CopLedIntoCasino);
            for (var i = 0; i < 12; i++)
            {
                Incident(SuspicionIncidentKind.LaundryCustomerServed);
            }

            StartDay(2); // gece −5
            for (var i = 0; i < 12; i++)
            {
                Incident(SuspicionIncidentKind.LaundryCustomerServed);
            }

            Assert.AreEqual(40f - 6f - 5f - 6f, meter.Value, 0.0001f);
        }

        [Test]
        public void NightlyDecay_AppliesFromSecondDay()
        {
            var meter = Host();
            Incident(SuspicionIncidentKind.CopLedIntoCasino);

            StartDay(1);
            Assert.AreEqual(20f, meter.Value, 0.0001f, "1. günden önce gece yok.");

            StartDay(2);
            Assert.AreEqual(15f, meter.Value, 0.0001f);
        }

        [Test]
        public void Bar_IsHiddenBeforeDayFour_AndRevealedFromDayFour()
        {
            var meter = Host();

            for (var day = 1; day <= 3; day++)
            {
                StartDay(day);
                Assert.IsFalse(meter.IsRevealed, $"{day}. gün");
                Assert.IsFalse(_changes.Last().IsRevealed, $"{day}. gün olayı");
            }

            StartDay(4);
            Assert.IsTrue(meter.IsRevealed);
            Assert.IsTrue(_changes.Last().IsRevealed);
        }

        [Test]
        public void HiddenDays_StillCountSuspicion()
        {
            var meter = Host();
            StartDay(3);

            _bus.Publish(new BrawlHappened(BrawlScale.Major, "casino"));

            Assert.IsFalse(meter.IsRevealed);
            Assert.AreEqual(TestRules.MajorBrawl, meter.Value);
        }

        [Test]
        public void Overflow_GoesToExcess_AndDecreaseDrainsExcessFirst()
        {
            var meter = Host();
            for (var i = 0; i < 5; i++)
            {
                _bus.Publish(new BrawlHappened(BrawlScale.Major, "casino")); // 125
            }

            Assert.AreEqual(100f, meter.Value);
            Assert.AreEqual(25f, meter.Excess);
            Assert.AreEqual(SuspicionLevel.Full, meter.Level);

            StartDay(2); // −5, önce fazladan
            Assert.AreEqual(100f, meter.Value);
            Assert.AreEqual(20f, meter.Excess);
        }

        [TestCase(0f, SuspicionLevel.Calm)]
        [TestCase(19.9f, SuspicionLevel.Calm)]
        [TestCase(20f, SuspicionLevel.Watched)]
        [TestCase(50f, SuspicionLevel.Tailed)]
        [TestCase(80f, SuspicionLevel.Hot)]
        [TestCase(99.9f, SuspicionLevel.Hot)]
        [TestCase(100f, SuspicionLevel.Full)]
        public void Level_FollowsDocsThresholds(float value, SuspicionLevel expected)
        {
            Assert.AreEqual(expected, TestRules.Docs().GetLevel(value));
        }

        [Test]
        public void Client_IgnoresGameplayEvents()
        {
            var meter = Client();

            _bus.Publish(new BrawlHappened(BrawlScale.Major, "casino"));
            Incident(SuspicionIncidentKind.CopLedIntoCasino);

            Assert.AreEqual(0f, meter.Value);
        }

        [Test]
        public void Client_AppliesSnapshotAndPublishes()
        {
            var meter = Client();

            meter.ApplySnapshot(new SuspicionSnapshot(42f, 0f, 4));

            Assert.AreEqual(42f, meter.Value);
            Assert.IsTrue(meter.IsRevealed);
            Assert.AreEqual(42f, _changes.Last().Value);
        }

        [Test]
        public void Host_CannotApplySnapshot()
        {
            var meter = Host();

            Assert.Throws<InvalidOperationException>(() => meter.ApplySnapshot(new SuspicionSnapshot(1f, 0f, 1)));
        }

        [Test]
        public void Host_RaisesSnapshotOnChange()
        {
            var meter = Host();
            var snapshots = new List<SuspicionSnapshot>();
            meter.SnapshotReady += snapshots.Add;

            Incident(SuspicionIncidentKind.CopThrownOut);

            Assert.AreEqual(1, snapshots.Count);
            Assert.AreEqual(8f, snapshots[0].Value, 0.0001f);
        }

        [Test]
        public void Dispose_StopsListening()
        {
            var meter = Host();
            meter.Dispose();

            Incident(SuspicionIncidentKind.CopLedIntoCasino);

            Assert.AreEqual(0f, meter.Value);
        }
    }
}
