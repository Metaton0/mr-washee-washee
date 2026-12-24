using System;
using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Customers.Tests
{
    public sealed class CopVisitsTests
    {
        private static readonly CustomerTypeSpec Laundry =
            new CustomerTypeSpec("laundry", CustomerDestination.Machine, 50f, 5f, 60f, 60f);

        private static readonly CustomerTypeSpec Cop =
            new CustomerTypeSpec(CopVisits.TypeId, CustomerDestination.Machine, 50f, 1f, 60f, 90f);

        private EventBus _bus;
        private CustomerFlow _flow;
        private CopVisits _cops;
        private List<SuspicionIncidentKind> _incidents;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _incidents = new List<SuspicionIncidentKind>();
            _bus.Subscribe<SuspicionIncident>(e => _incidents.Add(e.Kind));
            _flow = new CustomerFlow(_bus, new[] { Laundry, Cop }, new CustomerFlowSettings(3f, 3, 4), new Random(1));
            _cops = new CopVisits(_bus);
        }

        [TearDown]
        public void TearDown() => _cops.Dispose();

        private static CopVisitSpec Visit(string disguise, params string[] signs) => new CopVisitSpec(disguise, signs, false);

        /// <summary>Günü başlatır, polisleri plana ekler ve ilk polisi tezgaha getirir.</summary>
        private int CopAtCounter(params CopVisitSpec[] visits)
        {
            _flow.StartDay(4, new PlannedArrival[0]);
            _flow.AddArrivals(_cops.Plan(visits, 10f, 10f));
            _flow.Tick(10f, false);
            var cop = _flow.Queue[0];
            _flow.ReportArrived(cop.Id);
            return cop.Id;
        }

        [Test]
        public void BoundFlow_KnowsPasswordWithoutMachines()
        {
            _flow.BindServices(() => null, () => null, _cops);
            var id = CopAtCounter(new CopVisitSpec("a", new[] { "police_boots" }, true));
            Assert.IsTrue(_flow.TryGetSpeakAs(id, out var type));
            Assert.AreEqual(CustomerTypeIds.Regular, type);
        }

        [Test]
        public void Plan_SpreadsArrivalsEvenly_AsCopType()
        {
            var arrivals = _cops.Plan(new[] { Visit("a"), Visit("b"), Visit("c") }, 100f, 300f);

            CollectionAssert.AreEqual(new[] { 100f, 200f, 300f }, arrivals.Select(a => a.Time).ToArray());
            Assert.IsTrue(arrivals.All(a => a.TypeId == CopVisits.TypeId));
            Assert.AreEqual(3, _cops.PendingCount);
        }

        [Test]
        public void CopWhoKnowsPassword_SpeaksAsRegular_OthersDoNot()
        {
            _flow.SpeakAs = _cops.SpeakAs;
            var knows = new CopVisitSpec("a", new[] { "police_boots" }, true);
            var id = CopAtCounter(knows);

            Assert.IsTrue(_flow.TryGetSpeakAs(id, out var asType));
            Assert.AreEqual(CustomerTypeIds.Regular, asType);
            Assert.IsFalse(_flow.TryGetSpeakAs(id + 1000, out _), "Polis olmayan kendi cümlesini söyler.");
        }

        [Test]
        public void CopWhoDoesNotKnowPassword_SpeaksAsHimself()
        {
            _flow.SpeakAs = _cops.SpeakAs;
            var id = CopAtCounter(Visit("a", "police_boots"));

            Assert.IsFalse(_flow.TryGetSpeakAs(id, out _));
        }

        [Test]
        public void CopWhoKnowsPassword_LedIntoCasino_StillCounts()
        {
            _flow.SpeakAs = _cops.SpeakAs;
            var id = CopAtCounter(new CopVisitSpec("a", null, true));
            _flow.ExternalRouting = true;

            Assert.IsTrue(_flow.Route(id, CustomerDestination.Casino));
            CollectionAssert.AreEqual(new[] { SuspicionIncidentKind.CopLedIntoCasino }, _incidents);
        }

        [Test]
        public void ArrivingCop_GetsNextVisit_InOrder()
        {
            var assigned = new List<string>();
            _cops.Assigned += (_, v) => assigned.Add(v.DisguiseId);
            _flow.StartDay(4, new PlannedArrival[0]);
            _flow.AddArrivals(_cops.Plan(new[] { Visit("student", "police_boots"), Visit("courier") }, 5f, 6f));

            _flow.Tick(6f, false);

            CollectionAssert.AreEqual(new[] { "student", "courier" }, assigned);
            Assert.IsTrue(_cops.TryGetVisit(_flow.Queue[0].Id, out var first));
            Assert.IsTrue(first.Shows("police_boots"));
        }

        [Test]
        public void ServedAtMachine_LowersSuspicion()
        {
            var id = CopAtCounter(Visit("student"));
            Assert.IsTrue(_flow.Route(id, CustomerDestination.Machine));
            _flow.ReportArrived(id);
            _flow.Tick(91f, false);

            CollectionAssert.AreEqual(new[] { SuspicionIncidentKind.CopServedAsCustomer }, _incidents);
        }

        [Test]
        public void SentToCasino_SeesInside()
        {
            var id = CopAtCounter(Visit("student"));

            _flow.Route(id, CustomerDestination.Casino);

            CollectionAssert.AreEqual(new[] { SuspicionIncidentKind.CopLedIntoCasino }, _incidents);
        }

        [Test]
        public void Refused_CountsOnce_EvenIfThrownOutAfter()
        {
            var id = CopAtCounter(Visit("student"));

            _flow.Route(id, CustomerDestination.Outside);
            _flow.ThrowOut(id);

            CollectionAssert.AreEqual(new[] { SuspicionIncidentKind.CopThrownOut }, _incidents);
        }

        [Test]
        public void ThrownOutFromQueue_IsRude()
        {
            var id = CopAtCounter(Visit("student"));

            _flow.ThrowOut(id);

            CollectionAssert.AreEqual(new[] { SuspicionIncidentKind.CopThrownOut }, _incidents);
        }

        [Test]
        public void OrdinaryCustomers_DoNotTouchSuspicion()
        {
            _flow.StartDay(4, new[] { new PlannedArrival(1f, "laundry") });
            _flow.Tick(1f, false);
            var id = _flow.Queue[0].Id;
            _flow.ReportArrived(id);
            _flow.Route(id, CustomerDestination.Casino);

            Assert.IsEmpty(_incidents);
            Assert.IsFalse(_cops.IsCop(id));
        }

        [Test]
        public void DayEnd_DoesNotCount_AndForgetsPending()
        {
            CopAtCounter(Visit("student"), Visit("courier"));
            _flow.EndDay();
            _cops.EndDay();

            Assert.IsEmpty(_incidents);
            Assert.AreEqual(0, _cops.PendingCount);
        }

        [Test]
        public void AddArrivals_KeepsPlanOrder_AndPastTimesComeAtOnce()
        {
            _flow.StartDay(4, new[] { new PlannedArrival(50f, "laundry") });
            _flow.Tick(20f, false);
            _flow.AddArrivals(new[] { new PlannedArrival(10f, CopVisits.TypeId), new PlannedArrival(60f, CopVisits.TypeId) });

            _flow.Tick(0.1f, false);
            Assert.AreEqual(1, _flow.Customers.Count);
            _flow.Tick(40f, false);
            CollectionAssert.AreEqual(new[] { CopVisits.TypeId, "laundry", CopVisits.TypeId },
                _flow.Customers.Select(c => c.Type.Id).ToArray());
        }

        [Test]
        public void ExtraVisit_ComesFirst_AndThePlannedOnesStillCome()
        {
            _flow.StartDay(4, new PlannedArrival[0]);
            _flow.AddArrivals(_cops.Plan(new[] { Visit("planned") }, 50f, 50f));
            _flow.Tick(10f, false);
            _flow.AddArrivals(_cops.AddNow(new[] { Visit("extra") }, _flow.Elapsed));
            Assert.AreEqual(2, _cops.PendingCount);

            _flow.Tick(0.1f, false);
            Assert.AreEqual(1, _flow.Customers.Count);
            Assert.IsTrue(_cops.TryGetVisit(_flow.Customers[0].Id, out var first));
            Assert.AreEqual("extra", first.DisguiseId);

            _flow.Tick(45f, false);
            Assert.IsTrue(_cops.TryGetVisit(_flow.Customers[1].Id, out var second));
            Assert.AreEqual("planned", second.DisguiseId);
        }

        [Test]
        public void LowerEveryonesMood_SkipsThoseLeaving()
        {
            CopAtCounter(Visit("student"));
            var customer = _flow.Customers[0];
            var before = customer.Mood;
            _flow.LowerEveryonesMood(3f);
            Assert.AreEqual(before - 3f, customer.Mood, 0.01f);
            _flow.LowerEveryonesMood(500f);
            Assert.AreEqual(0f, customer.Mood);
        }
    }
}
