using System.Collections.Generic;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Gang.Tests
{
    /// <summary>docs/11 "Çete": kavgada makineleri devirebilirler, devrilen makine bozulur (#132).</summary>
    public sealed class GangWreckingTests
    {
        private const float First = 12f;
        private const float Interval = 25f;
        private const float Timeout = 15f;

        private EventBus _bus;
        private FakeMachines _machines;
        private GangWrecking _wrecking;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _machines = new FakeMachines(3);
            _wrecking = new GangWrecking(new GangWreckSettings(First, Interval, 2, Timeout), _bus) { Machines = _machines };
        }

        [TearDown]
        public void TearDown() => _wrecking.Dispose();

        private void StartFight() => _bus.Publish(new GangFightStarted("day3_harac", 3, 90f));

        [Test]
        public void NoJob_BeforeFight_OrBeforeFirstDelay()
        {
            _wrecking.Tick(First + 1f);
            Assert.IsFalse(_wrecking.HasJob, "Kavga yokken devirme yok.");

            StartFight();
            _wrecking.Tick(First - 1f);
            Assert.IsFalse(_wrecking.HasJob);
            _wrecking.Tick(1f);
            Assert.IsTrue(_wrecking.HasJob);
        }

        [Test]
        public void OneMemberTakesJob_KnocksMachine_MachineBreaks()
        {
            StartFight();
            _wrecking.Tick(First);

            Assert.IsTrue(_wrecking.TryTakeJob(7, out var machine));
            Assert.IsFalse(_wrecking.TryTakeJob(8, out _), "Görevi tek çeteci alır.");
            Assert.IsTrue(_wrecking.TryTakeJob(7, out _), "Görev sahibinde kalır.");
            Assert.IsFalse(_wrecking.Knock(8), "Başkası deviremez.");

            Assert.IsTrue(_wrecking.Knock(7));
            Assert.IsFalse(_machines.IsWorking(machine));
            Assert.AreEqual(1, _wrecking.KnockedCount);
            Assert.IsFalse(_wrecking.HasJob);
        }

        [Test]
        public void PrefersIdleMachine_OverWashingOne()
        {
            _machines.Washing.Add(0);
            StartFight();
            _wrecking.Tick(First);

            Assert.AreEqual(1, _wrecking.JobMachine);
        }

        [Test]
        public void SkipsBrokenMachines_AndStopsAtMax()
        {
            _machines.Broken.Add(0);
            StartFight();
            _wrecking.Tick(First);
            Assert.AreEqual(1, _wrecking.JobMachine);
            _wrecking.TryTakeJob(1, out _);
            _wrecking.Knock(1);

            _wrecking.Tick(Interval);
            Assert.AreEqual(2, _wrecking.JobMachine);
            _wrecking.TryTakeJob(1, out _);
            _wrecking.Knock(1);

            _bus.Publish(new GangFightStarted("x", 3, 90f));
            Assert.AreEqual(0, _wrecking.KnockedCount, "Yeni kavga sayacı sıfırlar.");

            _machines.Broken.Clear();
            var wrecking = new GangWrecking(new GangWreckSettings(0f, 0f, 2, Timeout), _bus) { Machines = _machines };
            _bus.Publish(new GangFightStarted("y", 3, 90f));
            for (var i = 0; i < 2; i++)
            {
                wrecking.Tick(0.1f);
                wrecking.TryTakeJob(1, out _);
                wrecking.Knock(1);
            }

            wrecking.Tick(0.1f);
            Assert.IsFalse(wrecking.HasJob, "Bir kavgada en fazla 2 makine.");
            Assert.AreEqual(2, wrecking.KnockedCount);
            wrecking.Dispose();
        }

        [Test]
        public void JobTimesOut_WhenMemberNeverArrives()
        {
            StartFight();
            _wrecking.Tick(First);
            _wrecking.TryTakeJob(3, out _);

            _wrecking.Tick(Timeout);

            Assert.IsFalse(_wrecking.HasJob);
            Assert.AreEqual(0, _wrecking.KnockedCount);
        }

        [Test]
        public void Released_WhenMemberLeaves_AndStops_WhenFightResolved()
        {
            StartFight();
            _wrecking.Tick(First);
            _wrecking.TryTakeJob(3, out _);
            _wrecking.Release(3);
            Assert.IsFalse(_wrecking.HasJob);

            _wrecking.Tick(Interval);
            Assert.IsTrue(_wrecking.HasJob);
            _bus.Publish(new GangResolved("day3_harac", GangOutcome.FightWon, 0));
            Assert.IsFalse(_wrecking.HasJob);
            Assert.IsFalse(_wrecking.TryTakeJob(3, out _));
        }

        [Test]
        public void NoMachines_NoJob()
        {
            _wrecking.Machines = null;
            StartFight();
            _wrecking.Tick(First);
            Assert.IsFalse(_wrecking.HasJob);
        }

        private sealed class FakeMachines : IKnockableMachines
        {
            public readonly HashSet<int> Broken = new HashSet<int>();
            public readonly HashSet<int> Washing = new HashSet<int>();

            public FakeMachines(int count) => Count = count;

            public int Count { get; }

            public bool IsWorking(int machineIndex) => !Broken.Contains(machineIndex);

            public bool IsFree(int machineIndex) => IsWorking(machineIndex) && !Washing.Contains(machineIndex);

            public int FreeWorkingCount
            {
                get
                {
                    var n = 0;
                    for (var i = 0; i < Count; i++)
                    {
                        if (IsFree(i))
                        {
                            n++;
                        }
                    }

                    return n;
                }
            }

            public bool TryKnockOver(int machineIndex) => IsWorking(machineIndex) && Broken.Add(machineIndex);
        }
    }
}
