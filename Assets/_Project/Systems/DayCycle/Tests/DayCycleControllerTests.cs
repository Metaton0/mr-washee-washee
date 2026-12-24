using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using MrWashee.Shared;

namespace MrWashee.DayCycle.Tests
{
    public class DayCycleControllerTests
    {
        private static readonly PlayerId Host = new PlayerId(0);
        private static readonly PlayerId Guest = new PlayerId(2);

        private EventBus _bus;
        private List<IGameEvent> _events;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _events = new List<IGameEvent>();
            _bus.Subscribe<DayStarted>(e => _events.Add(e));
            _bus.Subscribe<DayEnded>(e => _events.Add(e));
            _bus.Subscribe<DayEventTriggered>(e => _events.Add(e));
        }

        private DayCycleController HostController() => new DayCycleController(_bus, isAuthority: true, hostPlayer: Host);

        private static DayPlan EmptyPlan(int day = 1, float duration = 720f) => new DayPlan(day, duration, null);

        // --- Başlat / bitir ---

        [Test]
        public void New_IsNotStartedAndOnDayZero()
        {
            var controller = HostController();

            Assert.AreEqual(DayPhase.NotStarted, controller.Phase);
            Assert.AreEqual(0, controller.DayNumber);
        }

        [Test]
        public void StartDay_WithEmptyPlan_StartsDayAndPublishesDayStarted()
        {
            var controller = HostController();

            controller.StartDay(EmptyPlan());

            Assert.AreEqual(DayPhase.InProgress, controller.Phase);
            Assert.AreEqual(1, controller.DayNumber);
            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(1, ((DayStarted)_events[0]).DayNumber);
        }

        [Test]
        public void EndDay_ByHostRequest_EndsDayAndPublishesDayEnded()
        {
            var controller = HostController();
            controller.StartDay(EmptyPlan());

            var accepted = controller.RequestEndDay(Host);

            Assert.IsTrue(accepted);
            Assert.AreEqual(DayPhase.Ended, controller.Phase);
            Assert.IsInstanceOf<DayEnded>(_events.Last());
            Assert.AreEqual(1, ((DayEnded)_events.Last()).DayNumber);
        }

        [Test]
        public void StartDay_WhileDayIsInProgress_Throws()
        {
            var controller = HostController();
            controller.StartDay(EmptyPlan(1));

            Assert.Throws<InvalidOperationException>(() => controller.StartDay(EmptyPlan(2)));
        }

        [Test]
        public void StartDay_NextDayAfterEnded_Works()
        {
            var controller = HostController();
            controller.StartDay(EmptyPlan(1));
            controller.RequestEndDay(Host);

            controller.StartDay(EmptyPlan(2));

            Assert.AreEqual(2, controller.DayNumber);
            Assert.AreEqual(DayPhase.InProgress, controller.Phase);
        }

        [Test]
        public void StartDay_WithWrongDayNumber_Throws()
        {
            var controller = HostController();

            Assert.Throws<ArgumentException>(() => controller.StartDay(EmptyPlan(3)));
            Assert.AreEqual(DayPhase.NotStarted, controller.Phase);
        }

        [Test]
        public void StartDay_AfterLoadingASave_ContinuesFromTheNextDay()
        {
            var controller = new DayCycleController(_bus, isAuthority: true, hostPlayer: Host, lastCompletedDay: 3);

            controller.StartDay(EmptyPlan(4));

            Assert.AreEqual(4, controller.DayNumber);
        }

        [Test]
        public void RequestEndDay_BeforeDayStarted_IsRefused()
        {
            var controller = HostController();

            Assert.IsFalse(controller.RequestEndDay(Host));
            Assert.AreEqual(0, _events.Count);
        }

        [Test]
        public void RequestEndDay_AfterDayEnded_IsRefused()
        {
            var controller = HostController();
            controller.StartDay(EmptyPlan());
            controller.RequestEndDay(Host);
            var before = _events.Count;

            Assert.IsFalse(controller.RequestEndDay(Host));
            Assert.AreEqual(before, _events.Count);
        }

        // --- Host onayı (Öneri: herhangi bir oyuncu ister, host onaylar) ---

        [Test]
        public void RequestEndDay_ByGuest_WaitsForHostApproval()
        {
            var controller = HostController();
            controller.StartDay(EmptyPlan());
            PlayerId? asked = null;
            controller.EndDayRequested += p => asked = p;

            var accepted = controller.RequestEndDay(Guest);

            Assert.IsTrue(accepted);
            Assert.AreEqual(DayPhase.InProgress, controller.Phase);
            Assert.AreEqual(Guest, controller.PendingEndRequest);
            Assert.AreEqual(Guest, asked);
        }

        [Test]
        public void ApproveEndDay_AfterGuestRequest_EndsTheDay()
        {
            var controller = HostController();
            controller.StartDay(EmptyPlan());
            controller.RequestEndDay(Guest);

            controller.ApproveEndDay();

            Assert.AreEqual(DayPhase.Ended, controller.Phase);
            Assert.IsNull(controller.PendingEndRequest);
            Assert.IsInstanceOf<DayEnded>(_events.Last());
        }

        [Test]
        public void RejectEndDay_ClearsTheRequestAndKeepsTheDayRunning()
        {
            var controller = HostController();
            controller.StartDay(EmptyPlan());
            controller.RequestEndDay(Guest);

            controller.RejectEndDay();

            Assert.AreEqual(DayPhase.InProgress, controller.Phase);
            Assert.IsNull(controller.PendingEndRequest);
        }

        [Test]
        public void ApproveEndDay_WithoutRequest_Throws()
        {
            var controller = HostController();
            controller.StartDay(EmptyPlan());

            Assert.Throws<InvalidOperationException>(() => controller.ApproveEndDay());
        }

        [Test]
        public void RequestEndDay_SecondGuestWhilePending_IsKeptAsFirst()
        {
            var controller = HostController();
            controller.StartDay(EmptyPlan());
            controller.RequestEndDay(Guest);

            controller.RequestEndDay(new PlayerId(3));

            Assert.AreEqual(Guest, controller.PendingEndRequest);
        }

        [Test]
        public void StartDay_ClearsAnyOldPendingRequest()
        {
            var controller = HostController();
            controller.StartDay(EmptyPlan(1));
            controller.RequestEndDay(Guest);
            controller.RequestEndDay(Host); // host kendi isteğiyle bitirir
            controller.StartDay(EmptyPlan(2));

            Assert.IsNull(controller.PendingEndRequest);
        }

        // --- Süre ve gün olayları ---

        [Test]
        public void Tick_AdvancesElapsedTimeAndOpenProgress()
        {
            var controller = HostController();
            controller.StartDay(EmptyPlan(1, 100f));

            controller.Tick(25f);

            Assert.AreEqual(25f, controller.ElapsedSeconds, 0.0001f);
            Assert.AreEqual(0.25f, controller.OpenProgress, 0.0001f);
            Assert.IsTrue(controller.IsOpen);
        }

        [Test]
        public void Tick_PastOpenDuration_ClosesTheVenueButDoesNotEndTheDay()
        {
            var controller = HostController();
            controller.StartDay(EmptyPlan(1, 100f));

            controller.Tick(150f);

            Assert.IsFalse(controller.IsOpen);
            Assert.AreEqual(1f, controller.OpenProgress, 0.0001f);
            Assert.AreEqual(DayPhase.InProgress, controller.Phase);
            Assert.IsFalse(_events.Any(e => e is DayEnded));
        }

        [Test]
        public void Tick_WhenNoDayRunning_DoesNothing()
        {
            var controller = HostController();

            controller.Tick(10f);

            Assert.AreEqual(0f, controller.ElapsedSeconds);
        }

        [Test]
        public void Tick_AfterDayEnded_DoesNotAdvanceTime()
        {
            var controller = HostController();
            controller.StartDay(EmptyPlan(1, 100f));
            controller.Tick(10f);
            controller.RequestEndDay(Host);

            controller.Tick(50f);

            Assert.AreEqual(10f, controller.ElapsedSeconds, 0.0001f);
        }

        [Test]
        public void Tick_WithNegativeDelta_Throws()
        {
            var controller = HostController();
            controller.StartDay(EmptyPlan());

            Assert.Throws<ArgumentOutOfRangeException>(() => controller.Tick(-1f));
        }

        [Test]
        public void Tick_PublishesDayEventsInTimeOrderOnceEach()
        {
            var controller = new DayCycleController(_bus, isAuthority: true, hostPlayer: Host, lastCompletedDay: 1);
            var plan = new DayPlan(2, 720f, new[]
            {
                new DayEventEntry(120f, "cheater_arrives"),
                new DayEventEntry(30f, "old_customer_arrives"),
            });
            controller.StartDay(plan);

            controller.Tick(20f);
            Assert.AreEqual(0, _events.OfType<DayEventTriggered>().Count());

            controller.Tick(15f);
            controller.Tick(200f);
            controller.Tick(10f);

            var triggered = _events.OfType<DayEventTriggered>().ToList();
            CollectionAssert.AreEqual(new[] { "old_customer_arrives", "cheater_arrives" }, triggered.Select(e => e.EventId));
            Assert.IsTrue(triggered.All(e => e.DayNumber == 2));
        }

        [Test]
        public void Tick_OneBigStep_PublishesAllDueEventsInOrder()
        {
            var controller = HostController();
            controller.StartDay(new DayPlan(1, 720f, new[]
            {
                new DayEventEntry(10f, "a"),
                new DayEventEntry(20f, "b"),
                new DayEventEntry(30f, "c"),
            }));

            controller.Tick(25f);

            CollectionAssert.AreEqual(new[] { "a", "b" }, _events.OfType<DayEventTriggered>().Select(e => e.EventId));
        }

        [Test]
        public void Tick_EventAtTimeZero_TriggersOnFirstTick()
        {
            var controller = HostController();
            controller.StartDay(new DayPlan(1, 720f, new[] { new DayEventEntry(0f, "intro") }));

            Assert.AreEqual(0, _events.OfType<DayEventTriggered>().Count());
            controller.Tick(0f);

            Assert.AreEqual(1, _events.OfType<DayEventTriggered>().Count());
        }

        [Test]
        public void Tick_EventsAfterTheVenueClosed_StillTrigger()
        {
            // Gün kapanıştan sonra da sürebilir; olay zamanı açık süresini aşıyorsa yine tetiklenir.
            var controller = HostController();
            controller.StartDay(new DayPlan(1, 100f, new[] { new DayEventEntry(150f, "late") }));

            controller.Tick(200f);

            Assert.AreEqual(1, _events.OfType<DayEventTriggered>().Count());
        }

        [Test]
        public void EndedDay_DoesNotTriggerRemainingEvents()
        {
            var controller = HostController();
            controller.StartDay(new DayPlan(1, 720f, new[] { new DayEventEntry(300f, "never") }));
            controller.RequestEndDay(Host);

            controller.Tick(400f);

            Assert.AreEqual(0, _events.OfType<DayEventTriggered>().Count());
        }

        // --- Host yetkisi ---

        [Test]
        public void ClientController_CannotChangeDayState()
        {
            var client = new DayCycleController(new EventBus(), isAuthority: false, hostPlayer: Host);

            Assert.Throws<InvalidOperationException>(() => client.StartDay(EmptyPlan()));
            Assert.Throws<InvalidOperationException>(() => client.Tick(1f));
            Assert.Throws<InvalidOperationException>(() => client.RequestEndDay(Guest));
            Assert.Throws<InvalidOperationException>(() => client.ApproveEndDay());
            Assert.Throws<InvalidOperationException>(() => client.RejectEndDay());
        }

        // --- Senkron (gün sayısı ağda) ---

        [Test]
        public void SnapshotReady_FiresOnStartAndOnEnd()
        {
            var controller = HostController();
            var snapshots = new List<DaySnapshot>();
            controller.SnapshotReady += snapshots.Add;

            controller.StartDay(EmptyPlan(1, 100f));
            controller.RequestEndDay(Host);

            Assert.AreEqual(2, snapshots.Count);
            Assert.AreEqual(DayPhase.InProgress, snapshots[0].Phase);
            Assert.AreEqual(DayPhase.Ended, snapshots[1].Phase);
            Assert.AreEqual(1, snapshots[1].DayNumber);
        }

        [Test]
        public void ApplySnapshot_OnClient_CopiesDayNumberPhaseAndTime()
        {
            var host = HostController();
            host.StartDay(EmptyPlan(1, 100f));
            host.Tick(40f);
            var client = new DayCycleController(new EventBus(), isAuthority: false, hostPlayer: Host);

            client.ApplySnapshot(host.CreateSnapshot());

            Assert.AreEqual(1, client.DayNumber);
            Assert.AreEqual(DayPhase.InProgress, client.Phase);
            Assert.AreEqual(40f, client.ElapsedSeconds, 0.0001f);
            Assert.AreEqual(0.4f, client.OpenProgress, 0.0001f);
        }

        [Test]
        public void ApplySnapshot_NewDay_PublishesDayStartedOnClient()
        {
            var host = HostController();
            host.StartDay(EmptyPlan(1));
            var clientBus = new EventBus();
            var seen = new List<IGameEvent>();
            clientBus.Subscribe<DayStarted>(e => seen.Add(e));
            clientBus.Subscribe<DayEnded>(e => seen.Add(e));
            var client = new DayCycleController(clientBus, isAuthority: false, hostPlayer: Host);

            client.ApplySnapshot(host.CreateSnapshot());

            Assert.AreEqual(1, seen.Count);
            Assert.IsInstanceOf<DayStarted>(seen[0]);
        }

        [Test]
        public void ApplySnapshot_DayEnded_PublishesDayEndedOnClient()
        {
            var host = HostController();
            host.StartDay(EmptyPlan(1));
            var clientBus = new EventBus();
            var seen = new List<IGameEvent>();
            clientBus.Subscribe<DayStarted>(e => seen.Add(e));
            clientBus.Subscribe<DayEnded>(e => seen.Add(e));
            var client = new DayCycleController(clientBus, isAuthority: false, hostPlayer: Host);
            client.ApplySnapshot(host.CreateSnapshot());
            seen.Clear();

            host.RequestEndDay(Host);
            client.ApplySnapshot(host.CreateSnapshot());

            Assert.AreEqual(1, seen.Count);
            Assert.IsInstanceOf<DayEnded>(seen[0]);
        }

        [Test]
        public void ApplySnapshot_SameStateAgain_PublishesNothing()
        {
            var host = HostController();
            host.StartDay(EmptyPlan(1));
            var clientBus = new EventBus();
            var count = 0;
            clientBus.Subscribe<DayStarted>(_ => count++);
            clientBus.Subscribe<DayEnded>(_ => count++);
            var client = new DayCycleController(clientBus, isAuthority: false, hostPlayer: Host);
            client.ApplySnapshot(host.CreateSnapshot());

            host.Tick(5f);
            client.ApplySnapshot(host.CreateSnapshot());

            Assert.AreEqual(1, count);
        }

        [Test]
        public void ApplySnapshot_OnAuthority_Throws()
        {
            var host = HostController();

            Assert.Throws<InvalidOperationException>(() => host.ApplySnapshot(host.CreateSnapshot()));
        }

        [Test]
        public void Snapshot_IsACopy_LaterChangesDoNotAffectIt()
        {
            var host = HostController();
            host.StartDay(EmptyPlan(1, 100f));
            var snapshot = host.CreateSnapshot();

            host.Tick(50f);

            Assert.AreEqual(0f, snapshot.ElapsedSeconds);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ConfirmedSnapshot_ClosesOnceWithoutReopening(bool sawEnd)
        {
            var bus = new EventBus();
            var client = new DayCycleController(bus, false, Host);
            var opened = 0;
            var closed = 0;
            bus.Subscribe<DayEnded>(_ => opened++);
            bus.Subscribe<DayReportConfirmed>(_ => closed++);
            var end = new DaySnapshot(1, DayPhase.Ended, 10f, 10f);
            if (sawEnd)
            {
                client.ApplySnapshot(end);
            }

            client.ApplySnapshot(end, true);
            client.ApplySnapshot(end, true);
            Assert.AreEqual(sawEnd ? 1 : 0, opened);
            Assert.AreEqual(1, closed);
            Assert.AreEqual(DayPhase.Ended, client.Phase);
        }
    }
}
