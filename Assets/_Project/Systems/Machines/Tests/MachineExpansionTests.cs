using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;
using Random = System.Random;

namespace MrWashee.Machines.Tests
{
    /// <summary>"Yeni çamaşır makinesi" geliştirmesi (docs/10, #126): makine ekleme.</summary>
    public sealed class MachineExpansionTests
    {
        private const float Wash = 60f;
        private const int Fee = 20;

        private EventBus _bus;
        private Treasury _treasury;
        private LaundromatMachines _machines;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(0, _bus, isAuthority: true);
        }

        [TearDown]
        public void TearDown() => _machines?.Dispose();

        private LaundromatMachines Host(int count, int max) =>
            _machines = new LaundromatMachines(new MachineRules(count, 0, Wash, 0f, 8f, Fee, max), _bus, _treasury,
                isAuthority: true, new Random(1));

        [Test]
        public void TryAddMachine_AddsIdleMachine_UpToMax()
        {
            var machines = Host(count: 3, max: 4);
            Assert.AreEqual(4, machines.MaxMachines);

            Assert.IsTrue(machines.TryAddMachine());
            Assert.AreEqual(4, machines.Count);
            Assert.IsTrue(machines.IsFree(3));
            Assert.AreEqual(4, machines.FreeWorkingCount);

            Assert.IsFalse(machines.TryAddMachine(), "Sınırda ekleme yok.");
            Assert.AreEqual(4, machines.Count);
        }

        [Test]
        public void MaxBelowCount_MeansNoExpansion()
        {
            var machines = Host(count: 3, max: 0);

            Assert.AreEqual(3, machines.MaxMachines);
            Assert.IsFalse(machines.TryAddMachine());
        }

        [Test]
        public void AddedMachine_WashesAndPays()
        {
            var machines = Host(count: 1, max: 2);
            var washed = new List<LaundryWashed>();
            _bus.Subscribe<LaundryWashed>(washed.Add);
            machines.TryAddMachine();

            _bus.Publish(new CustomerRouted(7, "laundry", CustomerDestination.Machine, false, 1));
            machines.Tick(Wash);

            Assert.AreEqual(1, washed.Count);
            Assert.AreEqual(1, washed[0].MachineIndex, "Yıkama yönlendirilen yeni makinede.");
            Assert.AreEqual(Fee, _treasury.CleanBalance);
        }

        [Test]
        public void AddedMachine_TakesLaunderLoad()
        {
            var machines = Host(count: 1, max: 2);
            machines.TryAddMachine();

            Assert.IsTrue(machines.TryStartLaunderLoad(1, 1, 1f));
            Assert.IsTrue(machines.IsLaundering(1));
        }

        [Test]
        public void Client_ApplySnapshot_GrowsToHostCount()
        {
            var host = Host(count: 3, max: 4);
            var client = new LaundromatMachines(new MachineRules(3, 0, Wash, 0f, 8f, Fee, 4), new EventBus(), null,
                isAuthority: false, null);
            MachineStatus[] last = null;
            host.SnapshotReady += s => last = s;

            host.TryAddMachine();
            client.ApplySnapshot(last);

            Assert.AreEqual(4, client.Count);
            Assert.AreEqual(MachineStatus.Idle, client.GetStatus(3));
            Assert.Throws<ArgumentException>(() => client.ApplySnapshot(new MachineStatus[5]));
            client.Dispose();
        }

        [Test]
        public void Client_CannotAddMachine()
        {
            var client = new LaundromatMachines(new MachineRules(3, 0, Wash, 0f, 8f, Fee, 4), new EventBus(), null,
                isAuthority: false, null);

            Assert.Throws<InvalidOperationException>(() => client.TryAddMachine());
            client.Dispose();
        }

        [Test]
        public void Rules_RejectNegativeMax() =>
            Assert.Throws<ArgumentOutOfRangeException>(() => new MachineRules(3, 0, Wash, 0f, 8f, Fee, -1));
    }
}
