using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Laundering.Tests
{
    public class CashRegisterTests
    {
        private static readonly PlayerId Cashier = new PlayerId(1);
        private static readonly PlayerId Brawler = new PlayerId(2);

        private EventBus _bus;
        private Treasury _treasury;
        private CashRegister _register;
        private List<CashOutQueueChanged> _queue;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(0, _bus, isAuthority: true);
            _queue = new List<CashOutQueueChanged>();
            _bus.Subscribe<CashOutQueueChanged>(_queue.Add);
        }

        [TearDown]
        public void TearDown() => _register?.Dispose();

        private CashRegister Create(IRoleService roles) =>
            _register = new CashRegister(new LaunderingRules(150, 2, 1.5f, 0.7f, cashOutCommission: 10, cashOutTicketSeconds: 30f),
                _bus, _treasury, roles);

        private void CasinoCustomerLeaves(int id, CustomerLeaveReason reason = CustomerLeaveReason.Served)
        {
            _bus.Publish(new CustomerRouted(id, "regular", CustomerDestination.Casino, false, 0));
            _bus.Publish(new CustomerLeft(id, "regular", reason, 60f));
        }

        [Test]
        public void ServedCasinoCustomer_LeavesATicket_CashierTurnsItIntoCommission()
        {
            Create(new FakeRoles().Set(Cashier, RoleId.Cashier));

            CasinoCustomerLeaves(1);
            CasinoCustomerLeaves(2);

            Assert.AreEqual(2, _register.PendingTickets);
            Assert.AreEqual(2, _queue[_queue.Count - 1].PendingTickets);

            Assert.AreEqual(20, _register.CashOut(Cashier));
            Assert.AreEqual(20, _treasury.DirtyBalance);
            Assert.AreEqual(0, _register.PendingTickets);
            Assert.AreEqual(0, _queue[_queue.Count - 1].PendingTickets);
        }

        [Test]
        public void AnyRole_CanCashOut_NoRoleLock()
        {
            Create(new FakeRoles().Set(Cashier, RoleId.Cashier).Set(Brawler, RoleId.Brawler));
            CasinoCustomerLeaves(1);

            Assert.IsTrue(_register.CanCashOut(Brawler), "Rol kilidi yok (docs/02).");
            Assert.Greater(_register.CashOut(Brawler), 0);
            Assert.AreEqual(0, _register.PendingTickets);
        }

        [Test]
        public void LaundryCustomers_AndUnhappyLeavers_LeaveNoTicket()
        {
            Create(new FakeRoles().Set(Cashier, RoleId.Cashier));

            _bus.Publish(new CustomerRouted(1, "laundry", CustomerDestination.Machine, false, 0));
            _bus.Publish(new CustomerLeft(1, "laundry", CustomerLeaveReason.Served, 60f));
            CasinoCustomerLeaves(2, CustomerLeaveReason.ThrownOut);
            CasinoCustomerLeaves(3, CustomerLeaveReason.Impatient);

            Assert.AreEqual(0, _register.PendingTickets);
        }

        [Test]
        public void Ticket_Expires_IfNobodyCashesIt()
        {
            Create(new FakeRoles().Set(Cashier, RoleId.Cashier));
            CasinoCustomerLeaves(1);

            _register.Tick(29f);
            Assert.AreEqual(1, _register.PendingTickets);

            _register.Tick(1f);
            Assert.AreEqual(0, _register.PendingTickets);
            Assert.AreEqual(0, _register.CashOut(Cashier));
        }

        [Test]
        public void WithoutCashier_CustomersLeaveOnTheirOwn()
        {
            Create(new FakeRoles().Set(Brawler, RoleId.Brawler));
            CasinoCustomerLeaves(1);

            Assert.AreEqual(0, _register.PendingTickets);
        }

        [Test]
        public void DayEnd_ClearsTickets()
        {
            Create(new FakeRoles().Set(Cashier, RoleId.Cashier));
            CasinoCustomerLeaves(1);

            _bus.Publish(new DayEnded(1));

            Assert.AreEqual(0, _register.PendingTickets);
        }

        [Test]
        public void LaundryCustomerWhoOnlyLookedAtTheCasino_LeavesNoTicket()
        {
            Create(new FakeRoles().Set(Cashier, RoleId.Cashier));
            _bus.Publish(new CustomerRouted(1, "laundry", CustomerDestination.Casino, false));
            _bus.Publish(new CustomerRouted(1, "laundry", CustomerDestination.Machine, false, 0));
            _bus.Publish(new CustomerLeft(1, "laundry", CustomerLeaveReason.Served, 60f));
            Assert.AreEqual(0, _register.PendingTickets);
        }
    }
}
