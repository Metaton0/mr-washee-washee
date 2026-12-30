using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Machines.Tests
{
    public class LaundromatMachinesTests
    {
        private const int Fee = 20;
        private const float Wash = 60f;
        private const float Repair = 8f;
        private const int StartMoney = 1500;

        private EventBus _bus;
        private Treasury _treasury;
        private LaundromatMachines _machines;
        private List<LaundryWashed> _washed;
        private List<MachineBroke> _broke;
        private List<MachineRepaired> _repaired;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(StartMoney, _bus, isAuthority: true);
            _washed = new List<LaundryWashed>();
            _broke = new List<MachineBroke>();
            _repaired = new List<MachineRepaired>();
            _bus.Subscribe<LaundryWashed>(_washed.Add);
            _bus.Subscribe<MachineBroke>(_broke.Add);
            _bus.Subscribe<MachineRepaired>(_repaired.Add);
        }

        [TearDown]
        public void TearDown() => _machines?.Dispose();

        private static MachineRules Rules(float breakChance = 0f) =>
            new MachineRules(machineCount: 3, brokenOnFirstDay: 2, Wash, breakChance, Repair, Fee);

        private LaundromatMachines Host(float breakChance = 0f) =>
            _machines = new LaundromatMachines(Rules(breakChance), _bus, _treasury, isAuthority: true, new Random(1));

        private void Route(int customerId, int slot = 0) =>
            _bus.Publish(new CustomerRouted(customerId, "laundry", CustomerDestination.Machine, selfService: false, slot));

        [Test]
        public void MisroutedCustomer_NoSlot_NoWashOrFee()
        {
            var machines = Host();
            _bus.Publish(new CustomerRouted(7, "regular", CustomerDestination.Machine, false));
            machines.Tick(Wash);
            Assert.IsEmpty(_washed);
            Assert.AreEqual(StartMoney, _treasury.CleanBalance);
        }

        [Test]
        public void SelfService_HalfFeeOnlyForThatWash()
        {
            var machines = Host();
            _bus.Publish(new CustomerRouted(7, "laundry", CustomerDestination.Machine, true, 0));
            machines.Tick(Wash);
            Assert.AreEqual(StartMoney + Fee / 2, _treasury.CleanBalance);
            Route(8);
            machines.Tick(Wash);
            Assert.AreEqual(StartMoney + Fee / 2 + Fee, _treasury.CleanBalance);
        }

        [Test]
        public void DayOne_StartsWithTwoBrokenMachines()
        {
            var machines = Host();

            _bus.Publish(new DayStarted(1));

            Assert.AreEqual(MachineStatus.Broken, machines.GetStatus(0));
            Assert.AreEqual(MachineStatus.Broken, machines.GetStatus(1));
            Assert.AreEqual(MachineStatus.Idle, machines.GetStatus(2));
            Assert.AreEqual(1, machines.FreeWorkingCount);
        }

        [Test]
        public void LaterDays_DoNotResetMachines()
        {
            var machines = Host();
            _bus.Publish(new DayStarted(1));

            _bus.Publish(new DayStarted(2));

            Assert.AreEqual(MachineStatus.Broken, machines.GetStatus(0));
        }

        [Test]
        public void RoutedCustomer_PaysAtTheCounter_AndWashesOnWorkingMachine()
        {
            var machines = Host();
            _bus.Publish(new DayStarted(1));

            Route(7, 2);
            Assert.AreEqual(MachineStatus.Washing, machines.GetStatus(2));

            Assert.AreEqual(StartMoney + Fee, _treasury.CleanBalance, "Ücret makineye gönderilince ödenir.");

            machines.Tick(Wash - 1f);
            Assert.IsEmpty(_washed);

            machines.Tick(1f);
            Assert.AreEqual(StartMoney + Fee, _treasury.CleanBalance, "Bitince bir daha ödemez.");
            Assert.AreEqual(MachineStatus.Idle, machines.GetStatus(2));
            Assert.AreEqual(1, _washed.Count);
            Assert.AreEqual(7, _washed[0].CustomerId);
            Assert.AreEqual(2, _washed[0].MachineIndex);
        }

        [Test]
        public void RoutedCustomer_WashesOnTheMachineItWasSentTo()
        {
            var machines = Host();
            _bus.Publish(new DayStarted(2));

            _bus.Publish(new CustomerRouted(5, "laundry", CustomerDestination.Machine, selfService: false, slotIndex: 1));

            Assert.AreEqual(MachineStatus.Washing, machines.GetStatus(1));
            Assert.AreEqual(MachineStatus.Idle, machines.GetStatus(0));
        }

        [Test]
        public void BrokenMachine_ProducesNoIncome()
        {
            var machines = Host();
            _bus.Publish(new DayStarted(1));
            Route(1, 2); // tek çalışan makine dolar

            Route(2); // kalan iki makine bozuk
            machines.Tick(Wash);

            Assert.AreEqual(StartMoney + Fee, _treasury.CleanBalance);
            Assert.AreEqual(1, _washed.Count);
        }

        [Test]
        public void RepairedMachine_ProducesIncome()
        {
            var machines = Host();
            _bus.Publish(new DayStarted(1));
            Route(1, 2);

            Assert.IsTrue(machines.TryStartRepair(0, new PlayerId(5)));
            Assert.AreEqual(MachineStatus.Repairing, machines.GetStatus(0));
            machines.Tick(Repair);
            Assert.AreEqual(MachineStatus.Idle, machines.GetStatus(0));
            Assert.AreEqual(1, _repaired.Count);
            Assert.AreEqual(new PlayerId(5), _repaired[0].RepairedBy);

            Route(2);
            machines.Tick(Wash);

            Assert.AreEqual(StartMoney + (2 * Fee), _treasury.CleanBalance);
        }

        [Test]
        public void Repair_OnlyOnBrokenMachine()
        {
            var machines = Host();
            _bus.Publish(new DayStarted(1));

            Assert.IsFalse(machines.TryStartRepair(2, new PlayerId(1)));
            Assert.IsFalse(machines.CanRepair(2));
            Assert.IsTrue(machines.CanRepair(0));
        }

        [Test]
        public void BreakChanceOne_BreaksAfterWash()
        {
            var machines = Host(breakChance: 1f);
            Route(1);

            machines.Tick(Wash);

            Assert.AreEqual(MachineStatus.Broken, machines.GetStatus(0));
            Assert.AreEqual(1, _broke.Count);
            Assert.AreEqual(StartMoney + Fee, _treasury.CleanBalance, "Bozulan yıkamanın ücreti yine alınır.");
        }

        [Test]
        public void BreakChanceZero_NeverBreaks()
        {
            var machines = Host(breakChance: 0f);

            for (var i = 0; i < 50; i++)
            {
                Route(i);
                machines.Tick(Wash);
            }

            Assert.AreEqual(0, _broke.Count);
        }

        [Test]
        public void SameSeed_SameBreaks()
        {
            var a = RunBreaks(seed: 42);
            var b = RunBreaks(seed: 42);

            CollectionAssert.AreEqual(a, b);
        }

        [Test]
        public void CasinoRoute_DoesNotUseMachine()
        {
            var machines = Host();

            _bus.Publish(new CustomerRouted(1, "regular", CustomerDestination.Casino, selfService: true));

            Assert.AreEqual(3, machines.FreeWorkingCount);
        }

        [Test]
        public void Client_IgnoresEventsAndCannotChange()
        {
            _machines = new LaundromatMachines(Rules(), _bus, null, isAuthority: false, null);

            _bus.Publish(new DayStarted(1));

            Assert.AreEqual(MachineStatus.Idle, _machines.GetStatus(0));
            Assert.Throws<InvalidOperationException>(() => _machines.Tick(1f));
            Assert.Throws<InvalidOperationException>(() => _machines.TryStartRepair(0, new PlayerId(1)));
        }

        [Test]
        public void Client_AppliesSnapshot()
        {
            var host = Host();
            _bus.Publish(new DayStarted(1));
            using (var client = new LaundromatMachines(Rules(), new EventBus(), null, isAuthority: false, null))
            {
                client.ApplySnapshot(host.CreateSnapshot());

                Assert.AreEqual(MachineStatus.Broken, client.GetStatus(0));
                Assert.AreEqual(MachineStatus.Idle, client.GetStatus(2));
            }
        }

        [Test]
        public void Rules_RejectInvalidValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new MachineRules(0, 0, Wash, 0f, Repair, Fee));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MachineRules(3, 4, Wash, 0f, Repair, Fee));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MachineRules(3, 2, Wash, 1.5f, Repair, Fee));
            Assert.Throws<ArgumentOutOfRangeException>(() => new MachineRules(3, 2, 0f, 0f, Repair, Fee));
        }

        private List<int> RunBreaks(int seed)
        {
            var bus = new EventBus();
            var treasury = new Treasury(StartMoney, bus, isAuthority: true);
            var breaks = new List<int>();
            bus.Subscribe<MachineBroke>(e => breaks.Add(e.MachineIndex));
            using (var machines = new LaundromatMachines(Rules(breakChance: 0.3f), bus, treasury, true, new Random(seed)))
            {
                for (var i = 0; i < 40; i++)
                {
                    machines.TryStartWash(i, out _);
                    machines.Tick(Wash);
                    for (var m = 0; m < machines.Count; m++)
                    {
                        machines.TryStartRepair(m, new PlayerId(1));
                    }

                    machines.Tick(Repair);
                }
            }

            return breaks;
        }

        [Test]
        public void PowerCut_PausesTheWash_AndItFinishesAfterwards()
        {
            var machines = Host();
            Route(1);
            _bus.Publish(new PowerChanged(false));
            machines.Tick(Wash * 2f);
            Assert.IsEmpty(_washed);

            _bus.Publish(new PowerChanged(true));
            machines.Tick(Wash);
            Assert.AreEqual(1, _washed.Count);
        }

        [Test]
        public void PowerCut_DoesNotStopARepair()
        {
            var machines = Host();
            machines.TryKnockOver(0);
            _bus.Publish(new PowerChanged(false));
            Assert.IsTrue(machines.TryStartRepair(0, new PlayerId(1)));
            machines.Tick(Repair);
            Assert.AreEqual(1, _repaired.Count);
        }

        [Test]
        public void LeakEvent_BreaksAWashingMachineFirst_AndLeavesTheLastOne()
        {
            var machines = Host();
            Route(1, slot: 1);
            _bus.Publish(new DayEventTriggered(2, RandomEventIds.MachineLeak));
            Assert.AreEqual(1, _broke.Count);
            Assert.AreEqual(1, _broke[0].MachineIndex);

            _bus.Publish(new DayEventTriggered(2, RandomEventIds.MachineLeak));
            Assert.AreEqual(2, _broke.Count);
            _bus.Publish(new DayEventTriggered(2, RandomEventIds.MachineLeak));
            Assert.AreEqual(2, _broke.Count, "Tek çalışan makineye dokunulmaz.");
        }

        /// <summary>Depoda belli sayıda kullanım olan sahte stok.</summary>
        private sealed class FakeSupplies : ISupplies
        {
            public string Id;
            public int Left;

            public int Use(string supplyId, int amount)
            {
                var used = supplyId == Id ? Math.Min(Left, amount) : 0;
                Left -= used;
                return used;
            }
        }

        [Test]
        public void OrderedDetergent_RaisesTheFee_UntilItRunsOut()
        {
            _machines = new LaundromatMachines(new MachineRules(3, 0, Wash, 0f, Repair, Fee, detergentBonus: 8), _bus, _treasury, isAuthority: true, new Random(1));
            _machines.UseSupplies(new FakeSupplies { Id = SupplyIds.Detergent, Left = 1 });

            Route(1, 0);
            Assert.AreEqual(StartMoney + Fee + 8, _treasury.CleanBalance);
            Route(2, 1);
            Assert.AreEqual(StartMoney + Fee + 8 + Fee, _treasury.CleanBalance, "Deterjan bitti: eski ücret.");
        }

        [Test]
        public void LaunderLoad_DoesNotUseDetergent()
        {
            var supplies = new FakeSupplies { Id = SupplyIds.Detergent, Left = 1 };
            _machines = new LaundromatMachines(new MachineRules(3, 0, Wash, 0f, Repair, Fee, detergentBonus: 8), _bus, _treasury, isAuthority: true, new Random(1));
            _machines.UseSupplies(supplies);

            Assert.IsTrue(_machines.TryStartLaunderLoad(0, 1));
            Assert.AreEqual(1, supplies.Left);
        }
    }
}
