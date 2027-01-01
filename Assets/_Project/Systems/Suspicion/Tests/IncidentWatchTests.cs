using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Suspicion.Tests
{
    public class IncidentWatchTests
    {
        private EventBus _bus;
        private IncidentWatch _watch;
        private List<SuspicionIncidentKind> _incidents;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _incidents = new List<SuspicionIncidentKind>();
            _bus.Subscribe<SuspicionIncident>(e => _incidents.Add(e.Kind));
            _watch = new IncidentWatch(_bus);
            _bus.Publish(new DayStarted(4));
        }

        [TearDown]
        public void TearDown() => _watch.Dispose();

        private int Count(SuspicionIncidentKind kind) => _incidents.Count(k => k == kind);

        [Test]
        public void LaundryCustomerServed_IsReported()
        {
            _bus.Publish(new CustomerLeft(1, CustomerTypeIds.Laundry, CustomerLeaveReason.Served, 50f));

            Assert.AreEqual(1, Count(SuspicionIncidentKind.LaundryCustomerServed));
        }

        [Test]
        public void LaundryCustomerWhoLeftImpatient_IsNotReported()
        {
            _bus.Publish(new CustomerLeft(1, CustomerTypeIds.Laundry, CustomerLeaveReason.Impatient, 0f));
            _bus.Publish(new CustomerLeft(2, CustomerTypeIds.Cop, CustomerLeaveReason.Served, 50f));

            Assert.AreEqual(0, Count(SuspicionIncidentKind.LaundryCustomerServed));
        }

        [Test]
        public void NoPasswordCustomerRoutedIntoCasino_IsUnauthorizedEntry()
        {
            _bus.Publish(new CustomerSpoke(5, CustomerTypeIds.Persistent, "line", "decoy", false));
            _bus.Publish(new CustomerRouted(5, CustomerTypeIds.Persistent, CustomerDestination.Casino, selfService: false));

            Assert.AreEqual(1, Count(SuspicionIncidentKind.UnauthorizedCasinoEntry));
        }

        [Test]
        public void PasswordCustomer_SelfService_OrUnheardCustomer_IsNotUnauthorized()
        {
            _bus.Publish(new CustomerSpoke(1, CustomerTypeIds.Regular, "line", "password", true));
            _bus.Publish(new CustomerRouted(1, CustomerTypeIds.Regular, CustomerDestination.Casino, selfService: false));
            _bus.Publish(new CustomerSpoke(2, CustomerTypeIds.Persistent, "line", "decoy", false));
            _bus.Publish(new CustomerRouted(2, CustomerTypeIds.Persistent, CustomerDestination.Casino, selfService: true));
            _bus.Publish(new CustomerRouted(3, CustomerTypeIds.Regular, CustomerDestination.Casino, selfService: false));
            _bus.Publish(new CustomerSpoke(4, CustomerTypeIds.Persistent, "line", "decoy", false));
            _bus.Publish(new CustomerRouted(4, CustomerTypeIds.Persistent, CustomerDestination.Outside, selfService: false));

            Assert.AreEqual(0, Count(SuspicionIncidentKind.UnauthorizedCasinoEntry));
        }

        [Test]
        public void MoneySack_SeenByCop_CountsOnce_EvenAfterItGoesIntoAMachine()
        {
            _bus.Publish(new CustomerArrived(7, CustomerTypeIds.Cop));
            _bus.Publish(new MoneySackSeen(3, 7));
            _bus.Publish(new MoneySackSeen(3, 7));
            _bus.Publish(new LaunderLoadStarted(0, 150, false, sackId: 3));

            Assert.AreEqual(1, Count(SuspicionIncidentKind.LaunderingNearCop));

            _bus.Publish(new LaunderLoadStarted(1, 150, false, sackId: 4));
            Assert.AreEqual(2, Count(SuspicionIncidentKind.LaunderingNearCop), "Görmediği çuval makinede yine sayılır.");
        }

        [Test]
        public void CopLedIntoCasino_IsNotAlsoUnauthorizedEntry()
        {
            _bus.Publish(new CustomerSpoke(7, CustomerTypeIds.Cop, "line", "decoy", false));
            _bus.Publish(new CustomerRouted(7, CustomerTypeIds.Cop, CustomerDestination.Casino, selfService: false));

            Assert.AreEqual(0, Count(SuspicionIncidentKind.UnauthorizedCasinoEntry));
        }

        [Test]
        public void LoadStartedWhileCopInLaundromat_CountsOncePerCopPerLoad()
        {
            _bus.Publish(new CustomerArrived(9, CustomerTypeIds.Cop));
            _bus.Publish(new LaunderLoadStarted(0, 150, false));
            _bus.Publish(new LaunderLoadStarted(1, 150, false));

            Assert.AreEqual(2, Count(SuspicionIncidentKind.LaunderingNearCop));
        }

        [Test]
        public void CopArrivingWhileLoadRuns_Counts_AndFinishedLoadDoesNot()
        {
            _bus.Publish(new LaunderLoadStarted(0, 150, false));
            _bus.Publish(new LaunderLoadStarted(1, 150, false));
            _bus.Publish(new LaunderLoadFinished(1, 2));
            _bus.Publish(new CustomerArrived(9, CustomerTypeIds.Cop));
            _bus.Publish(new CustomerArrived(10, CustomerTypeIds.Laundry));

            Assert.AreEqual(1, Count(SuspicionIncidentKind.LaunderingNearCop));
        }

        [Test]
        public void CopWhoLeftOrWentIntoCasino_NoLongerWatchesLaundering()
        {
            _bus.Publish(new CustomerArrived(9, CustomerTypeIds.Cop));
            _bus.Publish(new CustomerArrived(10, CustomerTypeIds.Cop));
            _bus.Publish(new CustomerLeft(9, CustomerTypeIds.Cop, CustomerLeaveReason.Served, 50f));
            _bus.Publish(new CustomerRouted(10, CustomerTypeIds.Cop, CustomerDestination.Casino, selfService: false));
            _bus.Publish(new LaunderLoadStarted(0, 150, false));

            Assert.AreEqual(0, Count(SuspicionIncidentKind.LaunderingNearCop));
        }

        [Test]
        public void NewDay_ForgetsCopsAndLoads()
        {
            _bus.Publish(new CustomerArrived(9, CustomerTypeIds.Cop));
            _bus.Publish(new DayEnded(4));
            _bus.Publish(new DayStarted(5));
            _bus.Publish(new LaunderLoadStarted(0, 150, false));

            Assert.AreEqual(0, Count(SuspicionIncidentKind.LaunderingNearCop));
        }

        [Test]
        public void HostMeter_AppliesWatchedIncidents()
        {
            _watch.Dispose();
            var meter = new SuspicionMeter(TestRules.Docs(), _bus, isAuthority: true);
            try
            {
                _bus.Publish(new CustomerSpoke(5, CustomerTypeIds.Persistent, "line", "decoy", false));
                _bus.Publish(new CustomerRouted(5, CustomerTypeIds.Persistent, CustomerDestination.Casino, selfService: false));

                Assert.AreEqual(TestRules.Docs().GetIncidentDelta(SuspicionIncidentKind.UnauthorizedCasinoEntry), meter.Value, 1e-4f);
            }
            finally
            {
                meter.Dispose();
            }
        }

        [Test]
        public void LaundryCustomerWhoStayedToPlay_IsNotAnOrdinaryLaundryVisit()
        {
            _bus.Publish(new CustomerRouted(1, CustomerTypeIds.Laundry, CustomerDestination.Casino, selfService: false));
            _bus.Publish(new CustomerLeft(1, CustomerTypeIds.Laundry, CustomerLeaveReason.Served, 50f));
            Assert.AreEqual(0, Count(SuspicionIncidentKind.LaundryCustomerServed));

            _bus.Publish(new CustomerRouted(2, CustomerTypeIds.Laundry, CustomerDestination.Casino, selfService: false));
            _bus.Publish(new CustomerRouted(2, CustomerTypeIds.Laundry, CustomerDestination.Machine, selfService: false));
            _bus.Publish(new CustomerLeft(2, CustomerTypeIds.Laundry, CustomerLeaveReason.Served, 50f));
            Assert.AreEqual(1, Count(SuspicionIncidentKind.LaundryCustomerServed), "Bakıp çamaşırına döndü.");
        }
    }
}
