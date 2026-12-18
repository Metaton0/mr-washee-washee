using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Machines;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Laundering.Tests
{
    public class MoneyLaunderingTests
    {
        private const float Wash = 60f;
        private const int MaxLoad = 150;

        private static readonly PlayerId Cashier = new PlayerId(1);
        private static readonly PlayerId Brawler = new PlayerId(2);
        private static readonly PlayerId Bartender = new PlayerId(3);

        private EventBus _bus;
        private Treasury _treasury;
        private LaundromatMachines _machines;
        private MoneyLaundering _laundering;
        private List<SuspicionIncident> _incidents;
        private List<MoneyLaundered> _laundered;
        private List<LaunderLoadStarted> _started;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(1000, _bus, isAuthority: true);
            _machines = new LaundromatMachines(new MachineRules(4, 0, Wash, 0f, 8f, 20), _bus, _treasury, isAuthority: true, new Random(1));
            _incidents = new List<SuspicionIncident>();
            _laundered = new List<MoneyLaundered>();
            _started = new List<LaunderLoadStarted>();
            _bus.Subscribe<SuspicionIncident>(_incidents.Add);
            _bus.Subscribe<MoneyLaundered>(_laundered.Add);
            _bus.Subscribe<LaunderLoadStarted>(_started.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _laundering?.Dispose();
            _machines.Dispose();
        }

        private static LaunderingRules Rules() =>
            new LaunderingRules(MaxLoad, safeConcurrentLoads: 2, standInSlowdown: 1.5f, autoLaunderShare: 0.7f,
                cashOutCommission: 10, cashOutTicketSeconds: 30f);

        private MoneyLaundering Host(IRoleService roles) =>
            _laundering = new MoneyLaundering(Rules(), _bus, _treasury, _machines, roles, isAuthority: true);

        private static FakeRoles CashierAndBrawler() =>
            new FakeRoles().Set(Cashier, RoleId.Cashier).Set(Brawler, RoleId.Brawler);

        private void GiveDirty(int amount) => _treasury.Earn(MoneyKind.Dirty, amount, MoneyCategories.TableIncome);

        [Test]
        public void Launder_TurnsDirtyIntoClean_WhenTheLoadFinishes()
        {
            Host(CashierAndBrawler());
            GiveDirty(400);

            Assert.IsTrue(_laundering.TryLaunder(Cashier, 0));
            Assert.AreEqual(250, _treasury.DirtyBalance, "Yük en fazla 150 ₺ alır.");
            Assert.AreEqual(1000, _treasury.CleanBalance);
            Assert.IsTrue(_machines.IsLaundering(0));

            _machines.Tick(Wash);

            Assert.AreEqual(1150, _treasury.CleanBalance);
            Assert.AreEqual(250, _treasury.DirtyBalance);
            Assert.AreEqual(1, _laundered.Count);
            Assert.AreEqual(MaxLoad, _laundered[0].CleanAmount);
            Assert.AreEqual(0, _laundering.ActiveLoads);
        }

        [Test]
        public void Launder_TakesOnlyWhatIsThere()
        {
            Host(CashierAndBrawler());
            GiveDirty(40);

            _laundering.TryLaunder(Cashier, 0);
            _machines.Tick(Wash);

            Assert.AreEqual(0, _treasury.DirtyBalance);
            Assert.AreEqual(1040, _treasury.CleanBalance);
        }

        [Test]
        public void Launder_NeedsDirtyMoney_TheCashierRole_AndAFreeMachine()
        {
            Host(CashierAndBrawler());

            Assert.IsFalse(_laundering.CanLaunder(Cashier), "Kirli para yok.");
            Assert.IsFalse(_laundering.TryLaunder(Cashier, 0));

            GiveDirty(300);
            Assert.IsFalse(_laundering.CanLaunder(Brawler), "Kavgacı aklayamaz.");
            Assert.IsFalse(_laundering.TryLaunder(Brawler, 0));

            _machines.TryStartWash(customerId: 1, preferredIndex: 0, out _);
            Assert.IsFalse(_laundering.TryLaunder(Cashier, 0), "Makinede müşteri var.");
            Assert.IsFalse(_laundering.TryLaunder(Cashier, 9), "Böyle makine yok.");
            Assert.AreEqual(300, _treasury.DirtyBalance, "Başarısız denemede para yerinde kalır.");
        }

        [Test]
        public void Launder_OverTheSafeLimit_RaisesSuspicionForEachNewLoad()
        {
            Host(CashierAndBrawler());
            GiveDirty(1000);

            _laundering.TryLaunder(Cashier, 0);
            _laundering.TryLaunder(Cashier, 1);
            Assert.IsEmpty(_incidents, "İlk iki yük güvenli.");

            _laundering.TryLaunder(Cashier, 2);
            _laundering.TryLaunder(Cashier, 3);

            Assert.AreEqual(2, _incidents.Count);
            Assert.IsTrue(_incidents.TrueForAll(i => i.Kind == SuspicionIncidentKind.LaunderingOverThreshold));
            Assert.IsFalse(_started[1].OverThreshold);
            Assert.IsTrue(_started[2].OverThreshold);
        }

        [Test]
        public void Launder_AfterALoadFinishes_IsSafeAgain()
        {
            Host(CashierAndBrawler());
            GiveDirty(1000);

            _laundering.TryLaunder(Cashier, 0);
            _laundering.TryLaunder(Cashier, 1);
            _machines.Tick(Wash);
            _laundering.TryLaunder(Cashier, 2);

            Assert.IsEmpty(_incidents);
        }

        [Test]
        public void Launder_ByBartenderStandingIn_IsSlower()
        {
            Host(new FakeRoles().Set(Bartender, RoleId.Bartender));
            GiveDirty(200);

            Assert.IsTrue(_laundering.TryLaunder(Bartender, 0));
            _machines.Tick(Wash);
            Assert.AreEqual(1000, _treasury.CleanBalance, "Barmen ×1,5 sürede aklar.");

            _machines.Tick(Wash * 0.5f);
            Assert.AreEqual(1150, _treasury.CleanBalance);
        }

        [Test]
        public void Launder_MarkedMoney_RaisesSuspicion()
        {
            Host(CashierAndBrawler());
            GiveDirty(300);
            _treasury.Earn(MoneyKind.Dirty, 100, MoneyCategories.BasketMoney);
            _bus.Publish(new BasketOpened(1, BasketContent.MarkedMoney, 100));

            _laundering.TryLaunder(Cashier, 0);

            Assert.AreEqual(1, _incidents.Count);
            Assert.AreEqual(SuspicionIncidentKind.MarkedMoneyLaundered, _incidents[0].Kind);
            Assert.AreEqual(0, _laundering.MarkedMoney);

            _laundering.TryLaunder(Cashier, 1);
            Assert.AreEqual(1, _incidents.Count, "İşaretli para bir kez aklandı.");
        }

        [Test]
        public void DayEnd_FinishesRunningLoads()
        {
            Host(CashierAndBrawler());
            GiveDirty(200);
            _laundering.TryLaunder(Cashier, 0);

            _bus.Publish(new DayEnded(1));

            Assert.AreEqual(1150, _treasury.CleanBalance);
            Assert.IsTrue(_machines.IsFree(0));
            Assert.AreEqual(0, _laundering.ActiveLoads);

            _machines.Tick(Wash);
            Assert.AreEqual(1150, _treasury.CleanBalance, "Yük iki kez sayılmaz.");
        }

        [Test]
        public void DayEnd_WithoutCashier_Launders70PercentByItself()
        {
            Host(new FakeRoles().Set(Brawler, RoleId.Brawler));
            GiveDirty(500);

            _bus.Publish(new DayEnded(1));

            Assert.AreEqual(0, _treasury.DirtyBalance);
            Assert.AreEqual(1350, _treasury.CleanBalance);
            Assert.IsEmpty(_incidents, "Kendiliğinden aklama şüphe getirmez.");
        }

        [Test]
        public void DayEnd_WithCashierOrBartender_LeavesDirtyMoney()
        {
            Host(new FakeRoles().Set(Bartender, RoleId.Bartender));
            GiveDirty(500);

            _bus.Publish(new DayEnded(1));

            Assert.AreEqual(500, _treasury.DirtyBalance);
        }

        [Test]
        public void Ledger_ShowsLaunderingOnBothSides()
        {
            Host(CashierAndBrawler());
            GiveDirty(150);
            _laundering.TryLaunder(Cashier, 0);
            _machines.Tick(Wash);

            var dirtyOut = 0;
            var cleanIn = 0;
            foreach (var line in _treasury.GetLedger())
            {
                if (line.Category != MoneyCategories.Laundering)
                {
                    continue;
                }

                if (line.Kind == MoneyKind.Dirty)
                {
                    dirtyOut += line.Expense;
                }
                else
                {
                    cleanIn += line.Income;
                }
            }

            Assert.AreEqual(150, dirtyOut);
            Assert.AreEqual(150, cleanIn);
        }

        [Test]
        public void Client_CanAskButNotLaunder()
        {
            var clientBus = new EventBus();
            var clientTreasury = new Treasury(0, clientBus, isAuthority: false);
            var clientMachines = new LaundromatMachines(new MachineRules(2, 0, Wash, 0f, 8f, 20), clientBus, null, isAuthority: false, null);
            using (var client = new MoneyLaundering(Rules(), clientBus, clientTreasury, clientMachines, null, isAuthority: false))
            {
                Assert.IsFalse(client.CanLaunder(Cashier));
                Assert.Throws<InvalidOperationException>(() => client.TryLaunder(Cashier, 0));
            }

            clientMachines.Dispose();
        }
    }
}
