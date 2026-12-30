using System;
using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Customers.Tests
{
    public sealed class CustomerFlowTests
    {
        private static readonly CustomerTypeSpec Laundry =
            new CustomerTypeSpec("laundry", CustomerDestination.Machine, 50f, 5f, 60f, 60f);

        private static readonly CustomerTypeSpec Regular =
            new CustomerTypeSpec("regular", CustomerDestination.Casino, 50f, 5f, 120f, 180f);

        private static readonly CustomerTypeSpec Pushy =
            new CustomerTypeSpec("persistent", CustomerDestination.Outside, 50f, 10f, 0f, 0f, insistChance: 1f);

        private static readonly CustomerTypeSpec Polite =
            new CustomerTypeSpec("curious", CustomerDestination.Outside, 50f, 10f, 0f, 0f, insistChance: 0f);

        private EventBus _bus;
        private List<IGameEvent> _events;
        private List<int> _spawned;
        private List<int> _despawned;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _events = new List<IGameEvent>();
            _bus.Subscribe<CustomerArrived>(e => _events.Add(e));
            _bus.Subscribe<CustomerRouted>(e => _events.Add(e));
            _bus.Subscribe<CustomerLeft>(e => _events.Add(e));
            _spawned = new List<int>();
            _despawned = new List<int>();
        }

        private CustomerFlow Create(int machines = 3, int seats = 8, float selfServeDelay = 3f)
        {
            var flow = new CustomerFlow(_bus, new[] { Laundry, Regular, Pushy, Polite },
                new CustomerFlowSettings(selfServeDelay, machines, seats), new Random(1));
            flow.Spawned += c => _spawned.Add(c.Id);
            flow.Despawned += c => _despawned.Add(c.Id);
            return flow;
        }

        private static PlannedArrival[] Plan(params (float time, string type)[] items) =>
            items.Select(x => new PlannedArrival(x.time, x.type)).ToArray();

        private sealed class Venue : ILaundryMachines, IVenueMoodBonus
        {
            public int Count => 2;
            public bool IsWorking(int machineIndex) => true;
            public bool IsFree(int machineIndex) => machineIndex == 1;
            public int FreeWorkingCount => 1;
            public float BaseMoodBonus => 6f;
        }

        [Test]
        public void BoundFlow_SkipsWorkingButOccupiedMachine()
        {
            var flow = Create();
            using var cops = new CopVisits(_bus);
            var venue = new Venue();
            flow.BindServices(() => venue, () => null, cops);
            flow.StartDay(1, Plan((0f, "laundry")));
            flow.Tick(0f, false);
            var customer = flow.Queue[0];
            flow.ReportArrived(customer.Id);
            Assert.IsTrue(flow.Route(customer.Id, CustomerDestination.Machine));
            Assert.AreEqual(1, customer.Target.Index);
            Assert.AreEqual(1, _events.OfType<CustomerRouted>().Single().SlotIndex);
        }

        [Test]
        public void HeldArrivals_NobodyComes_ThenThePlanStartsFromTheBeginning()
        {
            var flow = Create();
            flow.ArrivalsHeld = true;
            flow.StartDay(1, Plan((10f, "laundry"), (100f, "regular")));
            flow.Tick(500f, false);
            Assert.IsEmpty(_spawned);
            Assert.AreEqual(0f, flow.Elapsed);

            flow.ArrivalsHeld = false;
            flow.Tick(9f, false);
            Assert.IsEmpty(_spawned);
            flow.Tick(2f, false);
            Assert.AreEqual(1, _spawned.Count, "Bekleyen müşteriler yığılıp birden gelmez.");
        }

        [Test]
        public void BoundFlow_UsesLateDecorWithoutMachines()
        {
            var flow = Create();
            using var cops = new CopVisits(_bus);
            Venue venue = null;
            flow.BindServices(() => null, () => venue, cops);
            venue = new Venue();
            flow.StartDay(1, Plan((0f, "regular")));
            flow.Tick(0f, false);
            Assert.AreEqual(56f, flow.Queue[0].Mood);
        }

        [Test]
        public void ExtraTable_OpensOnlyNewSeatsAndPreservesReservations()
        {
            var flow = Create(seats: 2);
            flow.StartDay(1, Plan((0f, "regular"), (0f, "regular"), (0f, "regular")));
            flow.Tick(0f, false);
            for (var i = 0; i < 2; i++)
            {
                var id = flow.Queue[0].Id;
                flow.ReportArrived(id);
                Assert.IsTrue(flow.Route(id, CustomerDestination.Casino));
            }

            var third = flow.Queue[0];
            flow.ReportArrived(third.Id);
            Assert.IsFalse(flow.Route(third.Id, CustomerDestination.Casino));
            flow.ExpandSeats(3);
            flow.ExpandSeats(3);
            Assert.IsTrue(flow.Route(third.Id, CustomerDestination.Casino));
            Assert.AreEqual(2, third.Target.Index);
            Assert.AreEqual(0, flow.FreeSeats);
        }

        [Test]
        public void Tick_WithStableQueue_ReusesSnapshot()
        {
            var flow = Create();
            flow.StartDay(1, Plan((0f, "regular")));
            flow.Tick(0f, false);
            var before = GC.GetAllocatedBytesForCurrentThread();
            flow.Tick(0f, false);
            var after = GC.GetAllocatedBytesForCurrentThread();
            Assert.AreEqual(before, after);
        }

        [Test]
        public void Arrivals_FollowPlanTimes_AndJoinQueueInOrder()
        {
            var flow = Create();
            flow.StartDay(1, Plan((1f, "laundry"), (2f, "regular")));
            flow.Tick(0.5f, false);
            Assert.IsEmpty(_spawned);
            flow.Tick(1f, false);
            Assert.AreEqual(1, _spawned.Count);
            flow.Tick(1f, false);
            Assert.AreEqual(2, flow.Queue.Count);
            Assert.AreEqual(new CustomerTarget(CustomerTargetKind.QueueSlot, 1), flow.Queue[1].Target);
            Assert.IsInstanceOf<CustomerArrived>(_events[0]);
        }

        [Test]
        public void UnknownType_IsIgnored()
        {
            var flow = Create();
            flow.StartDay(1, Plan((0f, "ghost")));
            flow.Tick(1f, false);
            Assert.IsEmpty(flow.Customers);
        }

        [Test]
        public void FrontCustomer_WaitsForRoute_OnlyAfterReachingCounter()
        {
            var flow = Create();
            flow.StartDay(1, Plan((0f, "laundry")));
            flow.Tick(0.1f, false);
            Assert.IsFalse(flow.TryGetWaitingCustomer(out _, out _));
            var id = flow.Queue[0].Id;
            flow.ReportArrived(id);
            Assert.IsTrue(flow.TryGetWaitingCustomer(out var waiting, out var type));
            Assert.AreEqual(id, waiting);
            Assert.AreEqual("laundry", type);
        }

        [Test]
        public void Route_ToMachine_SkipsUnavailableMachines_AndWaitsWhenNoneWork()
        {
            var flow = Create();
            var working = new[] { false, false, true };
            flow.MachineAvailable = i => working[i];
            flow.StartDay(1, Plan((0f, "laundry"), (0f, "laundry")));
            flow.Tick(0.1f, false);
            var first = flow.Queue[0];
            flow.ReportArrived(first.Id);

            Assert.IsTrue(flow.Route(first.Id, CustomerDestination.Machine));
            Assert.AreEqual(2, first.Target.Index, "Bozuk makineler atlanır.");

            var second = flow.Queue[0];
            flow.ReportArrived(second.Id);
            Assert.IsFalse(flow.Route(second.Id, CustomerDestination.Machine), "Çalışan boş makine yok: sırada bekler.");
            Assert.AreEqual(CustomerState.InQueue, second.State);

            working[0] = true; // tamir edildi
            Assert.IsTrue(flow.Route(second.Id, CustomerDestination.Machine));
            Assert.AreEqual(0, second.Target.Index);
        }

        [Test]
        public void Route_ToCorrectPlace_ReservesSlot_ThenServesAndLeaves()
        {
            var flow = Create();
            flow.StartDay(1, Plan((0f, "laundry")));
            flow.Tick(0.1f, false);
            var customer = flow.Queue[0];
            flow.ReportArrived(customer.Id);

            Assert.IsTrue(flow.Route(customer.Id, CustomerDestination.Machine));
            Assert.AreEqual(CustomerState.ToDestination, customer.State);
            Assert.AreEqual(CustomerTargetKind.Machine, customer.Target.Kind);
            Assert.AreEqual(2, flow.FreeMachines);

            flow.ReportArrived(customer.Id);
            Assert.AreEqual(CustomerState.AtDestination, customer.State);
            flow.Tick(61f, false);
            Assert.AreEqual(CustomerState.Leaving, customer.State);
            Assert.AreEqual(3, flow.FreeMachines);
            var left = _events.OfType<CustomerLeft>().Single();
            Assert.AreEqual(CustomerLeaveReason.Served, left.Reason);

            flow.ReportArrived(customer.Id);
            CollectionAssert.AreEqual(new[] { customer.Id }, _despawned);
            Assert.IsEmpty(flow.Customers);
        }

        [Test]
        public void Route_OnlyTheWaitingFrontCustomer()
        {
            var flow = Create();
            flow.StartDay(1, Plan((0f, "laundry"), (0f, "regular")));
            flow.Tick(0.1f, false);
            var second = flow.Queue[1];
            flow.ReportArrived(second.Id);
            Assert.IsFalse(flow.Route(second.Id, CustomerDestination.Casino));
        }

        [Test]
        public void Misrouted_AndRefused_Leave()
        {
            var flow = Create();
            flow.StartDay(1, Plan((0f, "laundry"), (0f, "regular")));
            flow.Tick(0.1f, false);
            var first = flow.Queue[0];
            flow.ReportArrived(first.Id);
            Assert.IsTrue(flow.Route(first.Id, CustomerDestination.Casino));
            Assert.AreEqual(CustomerState.Leaving, first.State);
            Assert.AreEqual(CustomerLeaveReason.Misrouted, _events.OfType<CustomerLeft>().Last().Reason);

            var second = flow.Queue[0];
            Assert.AreEqual(new CustomerTarget(CustomerTargetKind.QueueSlot, 0), second.Target, "Arkadaki öne geçer.");
            flow.ReportArrived(second.Id);
            Assert.IsTrue(flow.Route(second.Id, CustomerDestination.Outside));
            Assert.AreEqual(CustomerLeaveReason.Refused, _events.OfType<CustomerLeft>().Last().Reason);
        }

        [Test]
        public void DecorMoodBonus_RaisesNewCustomersBaseMood_CappedAt100()
        {
            var flow = Create();
            var bonus = 6f;
            flow.BaseMoodBonus = () => bonus;
            flow.StartDay(1, Plan((0f, "regular"), (1f, "laundry")));
            flow.Tick(0f, false);
            Assert.AreEqual(56f, flow.Queue[0].Mood, 0.001f, "docs/10: yerleşmiş dekor yeni müşterinin baz mutluluğuna eklenir.");

            bonus = 80f;
            flow.Tick(1f, false);
            Assert.LessOrEqual(flow.Queue[1].Mood, 100f, "Mutluluk 100'ü geçmez.");
            Assert.Greater(flow.Queue[1].Mood, 99f);
        }

        [Test]
        public void Waiting_LowersMood_AndImpatientCustomerLeaves()
        {
            var flow = Create();
            flow.StartDay(1, Plan((0f, "regular")));
            flow.Tick(0f, false);
            var customer = flow.Queue[0];
            flow.Tick(10f, false);
            Assert.AreEqual(45f, customer.Mood, 0.001f);
            flow.Tick(90f, false); // 50 mutluluk / 0,5 sn başına = 100 sn
            Assert.AreEqual(CustomerState.Leaving, customer.State);
            Assert.AreEqual(CustomerLeaveReason.Impatient, _events.OfType<CustomerLeft>().Single().Reason);
            Assert.IsEmpty(flow.Queue);
        }

        [Test]
        public void SelfService_RoutesToCorrectPlace_AfterDelay()
        {
            var flow = Create(selfServeDelay: 3f);
            flow.StartDay(1, Plan((0f, "regular")));
            flow.Tick(0f, true);
            var customer = flow.Queue[0];
            flow.ReportArrived(customer.Id);
            flow.Tick(2f, true);
            Assert.AreEqual(CustomerState.InQueue, customer.State);
            flow.Tick(1.5f, true);
            Assert.AreEqual(CustomerState.ToDestination, customer.State);
            Assert.AreEqual(CustomerTargetKind.Seat, customer.Target.Kind);
            Assert.IsTrue(_events.OfType<CustomerRouted>().Single().SelfService);
        }

        [Test]
        public void Routed_CarriesReservedSlot_AndNoSlotWhenSentOutside()
        {
            var flow = Create(selfServeDelay: 0f);
            flow.StartDay(1, Plan((0f, "regular"), (0f, "regular"), (0f, "laundry")));
            flow.Tick(0f, false);

            for (var i = 0; i < 2; i++)
            {
                var front = flow.Queue[0];
                flow.ReportArrived(front.Id);
                Assert.IsTrue(flow.Route(front.Id, CustomerDestination.Casino));
            }

            var last = flow.Queue[0];
            flow.ReportArrived(last.Id);
            Assert.IsTrue(flow.Route(last.Id, CustomerDestination.Outside));

            var routed = _events.OfType<CustomerRouted>().ToArray();
            Assert.AreEqual(0, routed[0].SlotIndex);
            Assert.AreEqual(1, routed[1].SlotIndex);
            Assert.AreEqual(CustomerRouted.NoSlot, routed[2].SlotIndex);
        }

        [Test]
        public void NoFreeMachine_CustomerKeepsWaiting()
        {
            var flow = Create(machines: 0, selfServeDelay: 0f);
            flow.StartDay(1, Plan((0f, "laundry")));
            flow.Tick(0f, true);
            var customer = flow.Queue[0];
            flow.ReportArrived(customer.Id);
            flow.Tick(1f, true);
            Assert.AreEqual(CustomerState.InQueue, customer.State);
            Assert.IsFalse(flow.Route(customer.Id, CustomerDestination.Machine));
        }

        [Test]
        public void EndDay_SendsEveryoneOut_AndStopsArrivals()
        {
            var flow = Create();
            flow.StartDay(1, Plan((0f, "laundry"), (100f, "regular")));
            flow.Tick(1f, false);
            flow.EndDay();
            Assert.IsEmpty(flow.Customers);
            Assert.AreEqual(1, _despawned.Count);
            Assert.AreEqual(CustomerLeaveReason.DayEnded, _events.OfType<CustomerLeft>().Single().Reason);
            flow.Tick(200f, true);
            Assert.AreEqual(1, _spawned.Count);
            Assert.IsFalse(flow.DayRunning);
        }

        [Test]
        public void TypeSpec_RejectsEmptyId_AllowsOutsideForTrespassers()
        {
            Assert.Throws<ArgumentException>(() => new CustomerTypeSpec("", CustomerDestination.Machine, 50, 5, 1, 2));
            Assert.IsTrue(new CustomerTypeSpec("x", CustomerDestination.Outside, 50, 5, 1, 2).IsTrespasser);
            Assert.AreEqual(1f, new CustomerTypeSpec("x", CustomerDestination.Outside, 50, 5, 1, 2, 3f).InsistChance);
        }

        private Customer ArriveAtCounter(CustomerFlow flow, string type)
        {
            flow.StartDay(1, Plan((0f, type)));
            flow.Tick(0.1f, false);
            var customer = flow.Queue[0];
            flow.ReportArrived(customer.Id);
            return customer;
        }

        [Test]
        public void Trespasser_WhoDoesNotInsist_LeavesOnFirstRefusal()
        {
            var flow = Create();
            var customer = ArriveAtCounter(flow, "curious");
            Assert.IsTrue(flow.Route(customer.Id, CustomerDestination.Outside));
            Assert.AreEqual(CustomerState.Leaving, customer.State);
            Assert.AreEqual(CustomerLeaveReason.Refused, _events.OfType<CustomerLeft>().Single().Reason);
        }

        [Test]
        public void Trespasser_Insists_ThenLingersAtCurtain_ThenLeavesWhenPatienceRunsOut()
        {
            var flow = Create();
            var customer = ArriveAtCounter(flow, "persistent");

            Assert.IsTrue(flow.Route(customer.Id, CustomerDestination.Outside));
            Assert.AreSame(customer, flow.WaitingCustomer, "ısrar eden tezgahta kalır");

            Assert.IsTrue(flow.Route(customer.Id, CustomerDestination.Outside));
            Assert.AreEqual(CustomerState.Lingering, customer.State);
            Assert.AreEqual(CustomerTargetKind.Curtain, customer.Target.Kind);
            Assert.IsEmpty(flow.Queue);

            flow.Tick(49f, false);
            Assert.AreEqual(CustomerState.Lingering, customer.State);
            flow.Tick(2f, false);
            Assert.AreEqual(CustomerState.Leaving, customer.State);
            Assert.AreEqual(CustomerLeaveReason.Impatient, _events.OfType<CustomerLeft>().Single().Reason);
        }

        [Test]
        public void Trespasser_SelfServiceRefusesToo()
        {
            var flow = Create(selfServeDelay: 1f);
            var customer = ArriveAtCounter(flow, "persistent");
            flow.Tick(1.1f, true);
            flow.Tick(1.1f, true);
            Assert.AreEqual(CustomerState.Lingering, customer.State);
            Assert.IsTrue(_events.OfType<CustomerRouted>().All(e => e.SelfService && e.Destination == CustomerDestination.Outside));
        }

        [Test]
        public void Trespasser_LetIntoCasino_TakesASeat()
        {
            var flow = Create();
            var customer = ArriveAtCounter(flow, "persistent");
            Assert.IsTrue(flow.Route(customer.Id, CustomerDestination.Casino));
            Assert.AreEqual(CustomerState.ToDestination, customer.State);
            Assert.AreEqual(CustomerTargetKind.Seat, customer.Target.Kind);
        }

        [Test]
        public void ThrowOut_LeavesWithReason_AndFreesQueue()
        {
            var flow = Create();
            var customer = ArriveAtCounter(flow, "persistent");
            Assert.IsTrue(flow.ThrowOut(customer.Id));
            Assert.AreEqual(CustomerState.Leaving, customer.State);
            Assert.AreEqual(CustomerTargetKind.Exit, customer.Target.Kind);
            Assert.IsEmpty(flow.Queue);
            Assert.AreEqual(CustomerLeaveReason.ThrownOut, _events.OfType<CustomerLeft>().Single().Reason);
            Assert.IsFalse(flow.ThrowOut(customer.Id), "çıkmakta olan yeniden atılmaz");
        }

        [Test]
        public void Assaulted_OrdinaryCustomerLeaves_TrespasserComesBack()
        {
            var flow = Create();
            var laundry = ArriveAtCounter(flow, "laundry");
            Assert.IsTrue(flow.ReportAssaulted(laundry.Id));
            Assert.AreEqual(CustomerLeaveReason.Assaulted, _events.OfType<CustomerLeft>().Single().Reason);

            var flow2 = Create();
            var pushy = ArriveAtCounter(flow2, "persistent");
            Assert.IsFalse(flow2.ReportAssaulted(pushy.Id));
            Assert.AreEqual(CustomerState.InQueue, pushy.State);
        }
    }
}
