using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Machines;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Laundering.Tests
{
    /// <summary>Para çuvalı (docs/04): kasadan doldur, makineye at.</summary>
    public class MoneySacksTests
    {
        private static readonly PlayerId Cashier = new PlayerId(1);
        private static readonly PlayerId Brawler = new PlayerId(2);

        private EventBus _bus;
        private Treasury _treasury;
        private LaundromatMachines _machines;
        private MoneyLaundering _laundering;
        private MoneySacks _sacks;
        private List<LaunderLoadStarted> _started;
        private List<MoneySackSeen> _seen;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(1000, _bus, isAuthority: true);
            _machines = new LaundromatMachines(new MachineRules(4, 0, 60f, 0f, 8f, 20), _bus, _treasury, isAuthority: true, new Random(1));
            var roles = new FakeRoles().Set(Cashier, RoleId.Cashier).Set(Brawler, RoleId.Brawler);
            var rules = new LaunderingRules(150, 2, 1.5f, 0.7f, 10, 30f, sackFillSeconds: 0.8f);
            _laundering = new MoneyLaundering(rules, _bus, _treasury, _machines, roles, isAuthority: true);
            _sacks = new MoneySacks(rules, _bus, _treasury, _laundering, roles);
            _started = new List<LaunderLoadStarted>();
            _seen = new List<MoneySackSeen>();
            _bus.Subscribe<LaunderLoadStarted>(_started.Add);
            _bus.Subscribe<MoneySackSeen>(_seen.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _sacks.Dispose();
            _laundering.Dispose();
            _machines.Dispose();
        }

        private void GiveDirty(int amount) => _treasury.Earn(MoneyKind.Dirty, amount, MoneyCategories.TableIncome);

        [Test]
        public void Sack_GoesIntoTheMachine_AndComesBackClean()
        {
            GiveDirty(400);

            Assert.IsTrue(_sacks.TryFill(out var id));
            Assert.AreEqual(400, _treasury.DirtyBalance, "Para makineye girene kadar kasada sayılır.");
            Assert.AreEqual(250, _sacks.Available);

            Assert.AreEqual(SackLoad.Loaded, _sacks.TryLoad(id, Cashier, 0));
            Assert.AreEqual(250, _treasury.DirtyBalance);
            Assert.AreEqual(id, _started[0].SackId);
            Assert.AreEqual(0, _sacks.Count);

            _machines.Tick(60f);
            Assert.AreEqual(1150, _treasury.CleanBalance);
        }

        [Test]
        public void EmptyHands_DoNotLaunder()
        {
            GiveDirty(400);

            Assert.IsFalse(((ILaunderAction)_laundering).TryLaunder(Cashier, 0));
            Assert.AreEqual(400, _treasury.DirtyBalance);
            Assert.IsEmpty(_started);
        }

        [Test]
        public void TwoSacks_DoNotHoldTheSameMoney()
        {
            GiveDirty(200);

            _sacks.TryFill(out var first);
            _sacks.TryFill(out var second);

            Assert.AreEqual(150, _sacks.AmountIn(first));
            Assert.AreEqual(50, _sacks.AmountIn(second));
            Assert.IsFalse(_sacks.TryFill(out _), "Kasada ayrılmamış kirli para kalmadı.");
        }

        [Test]
        public void BusyMachine_KeepsTheSack()
        {
            GiveDirty(400);
            _sacks.TryFill(out var first);
            _sacks.TryFill(out var second);
            _sacks.TryLoad(first, Cashier, 0);

            Assert.AreEqual(SackLoad.Rejected, _sacks.TryLoad(second, Cashier, 0));
            Assert.AreEqual(1, _sacks.Count);
            Assert.AreEqual(SackLoad.Loaded, _sacks.TryLoad(second, Cashier, 1));
        }

        [Test]
        public void ForgottenSack_LosesNothing_WhenTheDayEnds()
        {
            GiveDirty(100);
            _sacks.TryFill(out _);
            var cleared = 0;
            _sacks.Cleared += () => cleared++;

            _bus.Publish(new DayStarted(2));

            Assert.AreEqual(1, cleared);
            Assert.AreEqual(0, _sacks.Count);
            Assert.AreEqual(100, _treasury.DirtyBalance);
            Assert.AreEqual(100, _sacks.Available);
        }

        [Test]
        public void SackWhoseMoneyIsGone_IsEmpty()
        {
            GiveDirty(100);
            _sacks.TryFill(out var id);
            _treasury.Extract(100, "protection");

            Assert.AreEqual(SackLoad.Empty, _sacks.TryLoad(id, Cashier, 0));
            Assert.AreEqual(0, _sacks.Count);
        }

        [Test]
        public void Cashier_FillsFaster()
        {
            Assert.AreEqual(0.8f, _sacks.FillSeconds(Cashier), 0.0001f);
            Assert.AreEqual(1.2f, _sacks.FillSeconds(Brawler), 0.0001f);
        }

        [Test]
        public void Cop_SeesASackOnce()
        {
            GiveDirty(400);
            _sacks.TryFill(out var id);

            _sacks.SeenBy(id, 7);
            _sacks.SeenBy(id, 7);
            _sacks.SeenBy(id, 8);
            _sacks.SeenBy(99, 7);

            Assert.AreEqual(2, _seen.Count);
        }
    }
}
