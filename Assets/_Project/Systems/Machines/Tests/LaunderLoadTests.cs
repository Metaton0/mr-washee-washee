using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Machines.Tests
{
    public class LaunderLoadTests
    {
        private const float Wash = 60f;

        private EventBus _bus;
        private Treasury _treasury;
        private LaundromatMachines _machines;
        private List<LaunderLoadFinished> _finished;
        private List<LaundryWashed> _washed;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(1000, _bus, isAuthority: true);
            _finished = new List<LaunderLoadFinished>();
            _washed = new List<LaundryWashed>();
            _bus.Subscribe<LaunderLoadFinished>(_finished.Add);
            _bus.Subscribe<LaundryWashed>(_washed.Add);
            _machines = new LaundromatMachines(new MachineRules(3, 0, Wash, 0f, 8f, 20), _bus, _treasury, isAuthority: true, new Random(1));
        }

        [TearDown]
        public void TearDown() => _machines.Dispose();

        [Test]
        public void LaunderLoad_TakesTheMachine_AndBlocksLaundryCustomers()
        {
            Assert.IsTrue(_machines.TryStartLaunderLoad(0, loadId: 7, durationScale: 1f));

            Assert.IsTrue(_machines.IsLaundering(0));
            Assert.IsFalse(_machines.IsFree(0));
            Assert.AreEqual(1, _machines.LaunderLoadCount);
            Assert.AreEqual(2, _machines.FreeWorkingCount);

            _bus.Publish(new CustomerRouted(1, "laundry", CustomerDestination.Machine, false, 0));
            Assert.IsTrue(_machines.IsLaundering(0), "Müşteri aklama yapan makineye alınmaz.");
            Assert.IsTrue(_machines.IsFree(1), "Ayrılmamış makinede kendiliğinden yıkama başlamaz.");
            _bus.Publish(new CustomerRouted(1, "laundry", CustomerDestination.Machine, false, 1));
            Assert.AreEqual(MachineStatus.Washing, _machines.GetStatus(1), "Müşteri boş makineye geçer.");
        }

        [Test]
        public void LaunderLoad_FinishesWithEvent_AndNoLaundryFee()
        {
            _machines.TryStartLaunderLoad(1, loadId: 3, durationScale: 1f);

            _machines.Tick(Wash - 1f);
            Assert.IsEmpty(_finished);

            _machines.Tick(1f);

            Assert.AreEqual(1, _finished.Count);
            Assert.AreEqual(1, _finished[0].MachineIndex);
            Assert.AreEqual(3, _finished[0].LoadId);
            Assert.IsEmpty(_washed, "Aklama yükü çamaşır müşterisi değildir.");
            Assert.AreEqual(1000, _treasury.CleanBalance, "Aklama yükü yıkama ücreti getirmez.");
            Assert.IsTrue(_machines.IsFree(1));
            Assert.AreEqual(0, _machines.LaunderLoadCount);
        }

        [Test]
        public void LaunderLoad_DurationScale_MakesItSlower()
        {
            _machines.TryStartLaunderLoad(0, loadId: 1, durationScale: 1.5f);

            _machines.Tick(Wash);
            Assert.IsEmpty(_finished);

            _machines.Tick(Wash * 0.5f);
            Assert.AreEqual(1, _finished.Count);
        }

        [Test]
        public void LaunderLoad_NeedsAFreeWorkingMachine()
        {
            _machines.TryStartWash(customerId: 5, preferredIndex: 0, out _);

            Assert.IsFalse(_machines.TryStartLaunderLoad(0, loadId: 1, durationScale: 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _machines.TryStartLaunderLoad(1, loadId: 0, durationScale: 1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => _machines.TryStartLaunderLoad(1, loadId: 1, durationScale: 0f));
        }

        [Test]
        public void EndLaunderLoad_FreesTheMachine_WithoutEvent()
        {
            _machines.TryStartLaunderLoad(2, loadId: 9, durationScale: 1f);

            Assert.IsTrue(_machines.EndLaunderLoad(2));
            Assert.IsFalse(_machines.EndLaunderLoad(2));
            Assert.IsTrue(_machines.IsFree(2));
            Assert.IsEmpty(_finished);
        }

        [Test]
        public void EndLaunderLoad_DoesNotTouchALaundryCustomer()
        {
            _machines.TryStartWash(customerId: 5, preferredIndex: 0, out _);

            Assert.IsFalse(_machines.EndLaunderLoad(0));
            Assert.AreEqual(MachineStatus.Washing, _machines.GetStatus(0));
        }
    }
}
