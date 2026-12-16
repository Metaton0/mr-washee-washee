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
            var flow = new CustomerFlow(_bus, new[] { Laundry, Regular },
                new CustomerFlowSettings(selfServeDelay, machines, seats), new Random(1));
            flow.Spawned += c => _spawned.Add(c.Id);
            flow.Despawned += c => _despawned.Add(c.Id);
            return flow;
        }

        private static PlannedArrival[] Plan(params (float time, string type)[] items) =>
            items.Select(x => new PlannedArrival(x.time, x.type)).ToArray();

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
        public void TypeSpec_RejectsOutsideAndEmptyId()
        {
            Assert.Throws<ArgumentException>(() => new CustomerTypeSpec("", CustomerDestination.Machine, 50, 5, 1, 2));
            Assert.Throws<ArgumentException>(() => new CustomerTypeSpec("x", CustomerDestination.Outside, 50, 5, 1, 2));
        }
    }
}
