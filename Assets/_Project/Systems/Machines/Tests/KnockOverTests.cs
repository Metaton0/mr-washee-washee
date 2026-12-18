using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Machines.Tests
{
    /// <summary>docs/11 "Çete": devrilen makine bozuk olur, çamaşırhaneci tamir eder (#132).</summary>
    public sealed class KnockOverTests
    {
        private const int Fee = 25;

        private EventBus _bus;
        private Treasury _treasury;
        private LaundromatMachines _machines;
        private List<MachineBroke> _broke;
        private List<LaundryWashed> _washed;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(0, _bus, isAuthority: true);
            _broke = new List<MachineBroke>();
            _washed = new List<LaundryWashed>();
            _bus.Subscribe<MachineBroke>(_broke.Add);
            _bus.Subscribe<LaundryWashed>(_washed.Add);
            _machines = new LaundromatMachines(new MachineRules(3, 0, 60f, 0f, 8f, Fee), _bus, _treasury, isAuthority: true,
                new Random(1));
        }

        [TearDown]
        public void TearDown() => _machines.Dispose();

        [Test]
        public void IdleMachine_KnockedOver_Breaks_ThenRepairable()
        {
            Assert.IsTrue(_machines.TryKnockOver(1));

            Assert.AreEqual(MachineStatus.Broken, _machines.GetStatus(1));
            Assert.AreEqual(1, _broke.Count);
            Assert.AreEqual(1, _broke[0].MachineIndex);
            Assert.IsTrue(_machines.CanRepair(1));
            Assert.IsFalse(_machines.TryKnockOver(1), "Bozuk makine bir daha devrilmez.");
        }

        [Test]
        public void WashingMachine_KnockedOver_FinishesWash_ThenBreaks()
        {
            _bus.Publish(new CustomerRouted(5, "laundry", CustomerDestination.Machine, selfService: false, 0));
            Assert.AreEqual(MachineStatus.Washing, _machines.GetStatus(0));

            Assert.IsTrue(_machines.TryKnockOver(0));

            Assert.AreEqual(MachineStatus.Broken, _machines.GetStatus(0));
            Assert.AreEqual(1, _washed.Count, "Öneri: yarım kalan çamaşır biter, ücret kaybolmaz.");
            Assert.AreEqual(Fee, _treasury.CleanBalance);
        }

        [Test]
        public void RepairingMachine_NotKnockedOver()
        {
            _machines.TryKnockOver(2);
            _machines.TryStartRepair(2, new PlayerId(1));

            Assert.IsFalse(_machines.TryKnockOver(2));
            Assert.AreEqual(MachineStatus.Repairing, _machines.GetStatus(2));
        }
    }
}
