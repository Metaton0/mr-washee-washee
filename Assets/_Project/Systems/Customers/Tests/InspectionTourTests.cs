using System;
using System.Collections.Generic;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace MrWashee.Customers.Tests
{
    /// <summary>Arkaya bakan polisin turu (#164).</summary>
    public sealed class InspectionTourTests
    {
        private static readonly CustomerTypeSpec Cop =
            new CustomerTypeSpec(CopVisits.TypeId, CustomerDestination.Machine, 50f, 1f, 60f, 90f);

        private static readonly CustomerTypeSpec Regular =
            new CustomerTypeSpec(CustomerTypeIds.Regular, CustomerDestination.Casino, 50f, 1f, 60f, 60f);

        private CustomerFlow _flow;
        private FakeSite _site;
        private InspectionTour _tour;
        private List<string> _lines;
        private List<CustomerLeft> _left;

        [SetUp]
        public void SetUp()
        {
            var bus = new EventBus();
            _left = new List<CustomerLeft>();
            bus.Subscribe<CustomerLeft>(_left.Add);
            _flow = new CustomerFlow(bus, new[] { Cop, Regular }, new CustomerFlowSettings(3f, 3, 4), new Random(1));
            _site = new FakeSite();
            _tour = new InspectionTour(_flow, _site);
            _lines = new List<string>();
            _tour.Said += (_, line) => _lines.Add(line);
        }

        private Customer Arrive(string type)
        {
            _flow.StartDay(4, new[] { new PlannedArrival(0f, type) });
            _flow.Tick(0.1f, false);
            var customer = _flow.Queue[0];
            _flow.ReportArrived(customer.Id);
            return customer;
        }

        private void WalkThrough(int stops)
        {
            for (var i = 0; i < stops; i++)
            {
                _flow.ReportArrived(_flow.Customers[0].Id);
                _tour.Tick(0.1f);
                _tour.Tick(0.5f);
                _tour.Tick(0.6f);
            }
        }

        [Test]
        public void AsksAtCounter_LooksAtEveryPoint_ThenLeaves()
        {
            var cop = Arrive(CopVisits.TypeId);
            _tour.Watch(cop.Id);
            _tour.Tick(1f);
            Assert.IsFalse(_tour.Active);
            _tour.Tick(1.1f);
            Assert.IsTrue(_tour.Active);
            Assert.AreEqual(CustomerState.Inspecting, cop.State);
            Assert.IsNull(_flow.WaitingCustomer, "İzin beklerken sırayı tutmaz.");

            _tour.Tick(1f);
            Assert.AreEqual(CustomerTargetKind.CounterSide, cop.Target.Kind);
            _site.Open = true;
            _tour.Tick(0.1f);
            Assert.AreEqual(new CustomerTarget(CustomerTargetKind.Inspection, 0), cop.Target);

            WalkThrough(2);
            Assert.AreEqual(CustomerTargetKind.Curtain, cop.Target.Kind);
            Assert.IsFalse(_site.Finished);
            _flow.ReportArrived(cop.Id);
            _tour.Tick(0.1f);

            Assert.IsTrue(_site.Finished);
            Assert.AreEqual(CustomerLeaveReason.Inspected, _left[0].Reason);
            CollectionAssert.AreEqual(new[] { "ask", "look0", "look1", "verdict" }, _lines);
            Assert.IsFalse(_tour.Active);
        }

        [Test]
        public void RoomNotFound_ReturnsToTheCounter_NotThroughTheCurtain()
        {
            var cop = Arrive(CopVisits.TypeId);
            _tour.Watch(cop.Id);
            _site.Open = true;
            _site.Outside = true;
            _tour.Tick(3f);
            _tour.Tick(0.1f);
            WalkThrough(2);
            Assert.AreEqual(CustomerTargetKind.CounterSide, cop.Target.Kind);
            Assert.IsFalse(_site.Finished, "Tezgaha dönene kadar alarm sürer.");
            _flow.ReportArrived(cop.Id);
            _tour.Tick(0.1f);
            Assert.IsTrue(_site.Finished);
            Assert.AreEqual(CustomerLeaveReason.Inspected, _left[0].Reason);
        }

        [Test]
        public void ThrownOut_CancelsTour()
        {
            var cop = Arrive(CopVisits.TypeId);
            _tour.Watch(cop.Id);
            _tour.Tick(3f);
            _flow.ThrowOut(cop.Id);
            _tour.Tick(0.1f);
            Assert.IsTrue(_site.Cancelled);
            Assert.IsFalse(_tour.Active);
        }

        [Test]
        public void BlockedPath_DoesNotStallTheDay()
        {
            var cop = Arrive(CopVisits.TypeId);
            _tour.Watch(cop.Id);
            _site.Open = true;
            _tour.Tick(3f);
            for (var i = 0; i < 400 && cop.State == CustomerState.Inspecting; i++)
            {
                _tour.Tick(1f);
            }

            Assert.AreEqual(CustomerState.Leaving, cop.State);
        }

        [Test]
        public void CasinoPaused_StopsTableTimer_AndFalseAlarmCostsMood()
        {
            var customer = Arrive(CustomerTypeIds.Regular);
            Assert.IsTrue(_flow.Route(customer.Id, CustomerDestination.Casino));
            _flow.ReportArrived(customer.Id);
            _flow.CasinoPaused = true;
            _flow.Tick(500f, false);
            Assert.AreEqual(CustomerState.AtDestination, customer.State);

            var before = customer.Mood;
            _flow.LowerCasinoMood(12f);
            Assert.AreEqual(before - 12f, customer.Mood, 0.01f);
            _flow.CasinoPaused = false;
            _flow.Tick(500f, false);
            Assert.AreEqual(CustomerState.Leaving, customer.State);
        }

        [Test]
        public void NeighbouringCustomers_ReactDifferently()
        {
            CollectionAssert.AreEquivalent(new[] { PanicAct.Freeze, PanicAct.Hide, PanicAct.Fold },
                new[] { PanicActs.For(7), PanicActs.For(8), PanicActs.For(9) });
        }

        private sealed class FakeSite : IInspectionSite
        {
            public bool Open;
            public bool Finished;
            public bool Cancelled;
            public bool Outside;

            public float AskDelaySeconds => 2f;
            public float LookSeconds => 1f;
            public int PointCount => 2;
            public Vector3 PointAt(int index) => Vector3.zero;
            public Vector3 FocusAt(int index) => Vector3.zero;
            public string Ask() => "ask";
            public bool MayEnter(float waitedSeconds) => Open;
            public string Look(int index) => "look" + index;
            public string Verdict() => "verdict";
            public bool StayedOutside => Outside;
            public void Finish() => Finished = true;
            public void Cancel() => Cancelled = true;
        }
    }
}
