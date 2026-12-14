using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using MrWashee.Shared;

namespace MrWashee.Economy.Tests
{
    public class TreasuryTests
    {
        private const int Start = 1500;

        private EventBus _bus;
        private List<MoneyChanged> _changes;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _changes = new List<MoneyChanged>();
            _bus.Subscribe<MoneyChanged>(_changes.Add);
        }

        private Treasury Host() => new Treasury(Start, _bus, isAuthority: true);

        [Test]
        public void New_StartsWithStartingCleanMoneyAndNoDirtyMoney()
        {
            var treasury = Host();

            Assert.AreEqual(Start, treasury.CleanBalance);
            Assert.AreEqual(0, treasury.DirtyBalance);
            Assert.AreEqual(0, _changes.Count);
        }

        [Test]
        public void Earn_Dirty_RaisesDirtyBalanceAndPublishesEvent()
        {
            var treasury = Host();

            treasury.Earn(MoneyKind.Dirty, 30, MoneyCategories.TableIncome);

            Assert.AreEqual(30, treasury.DirtyBalance);
            Assert.AreEqual(Start, treasury.CleanBalance);
            Assert.AreEqual(1, _changes.Count);
            Assert.AreEqual(MoneyKind.Dirty, _changes[0].Kind);
            Assert.AreEqual(30, _changes[0].Delta);
            Assert.AreEqual(MoneyCategories.TableIncome, _changes[0].Category);
            Assert.AreEqual(30, _changes[0].DirtyBalance);
            Assert.AreEqual(Start, _changes[0].CleanBalance);
        }

        [Test]
        public void Earn_Clean_RaisesCleanBalance()
        {
            var treasury = Host();

            treasury.Earn(MoneyKind.Clean, 20, MoneyCategories.LaundryFee);

            Assert.AreEqual(Start + 20, treasury.CleanBalance);
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void Earn_WithNonPositiveAmount_Throws(int amount)
        {
            var treasury = Host();

            Assert.Throws<ArgumentOutOfRangeException>(() => treasury.Earn(MoneyKind.Clean, amount, MoneyCategories.LaundryFee));
            Assert.AreEqual(0, _changes.Count);
        }

        [Test]
        public void Earn_WithoutCategory_Throws()
        {
            var treasury = Host();

            Assert.Throws<ArgumentException>(() => treasury.Earn(MoneyKind.Clean, 1, ""));
            Assert.AreEqual(Start, treasury.CleanBalance);
        }

        [Test]
        public void Earn_BeyondIntRange_ThrowsAndKeepsBalance()
        {
            var treasury = new Treasury(int.MaxValue, _bus, isAuthority: true);

            Assert.Throws<OverflowException>(() => treasury.Earn(MoneyKind.Clean, 1, MoneyCategories.LaundryFee));
            Assert.AreEqual(int.MaxValue, treasury.CleanBalance);
        }

        [Test]
        public void TrySpendClean_WithEnoughMoney_SpendsAndPublishesNegativeDelta()
        {
            var treasury = Host();

            var ok = treasury.TrySpendClean(400, MoneyCategories.Upgrade);

            Assert.IsTrue(ok);
            Assert.AreEqual(Start - 400, treasury.CleanBalance);
            Assert.AreEqual(-400, _changes[0].Delta);
            Assert.AreEqual(MoneyKind.Clean, _changes[0].Kind);
        }

        [Test]
        public void TrySpendClean_WhenNotEnoughCleanMoney_IsRefusedEvenIfDirtyMoneyCovers()
        {
            var treasury = Host();
            treasury.Earn(MoneyKind.Dirty, 5000, MoneyCategories.TableIncome);
            _changes.Clear();

            var ok = treasury.TrySpendClean(Start + 1, MoneyCategories.Upgrade);

            Assert.IsFalse(ok);
            Assert.AreEqual(Start, treasury.CleanBalance);
            Assert.AreEqual(5000, treasury.DirtyBalance);
            Assert.AreEqual(0, _changes.Count);
        }

        [Test]
        public void TrySpendClean_ExactBalance_BringsItToZero()
        {
            var treasury = Host();

            Assert.IsTrue(treasury.TrySpendClean(Start, MoneyCategories.Upgrade));
            Assert.AreEqual(0, treasury.CleanBalance);
        }

        [Test]
        public void Extract_TakesDirtyMoneyFirst()
        {
            var treasury = Host();
            treasury.Earn(MoneyKind.Dirty, 500, MoneyCategories.TableIncome);
            _changes.Clear();

            var taken = treasury.Extract(300, MoneyCategories.GangProtection);

            Assert.AreEqual(300, taken);
            Assert.AreEqual(200, treasury.DirtyBalance);
            Assert.AreEqual(Start, treasury.CleanBalance);
            Assert.AreEqual(1, _changes.Count);
            Assert.AreEqual(MoneyKind.Dirty, _changes[0].Kind);
        }

        [Test]
        public void Extract_WhenDirtyIsNotEnough_TakesTheRestFromClean()
        {
            var treasury = Host();
            treasury.Earn(MoneyKind.Dirty, 200, MoneyCategories.TableIncome);
            _changes.Clear();

            var taken = treasury.Extract(600, MoneyCategories.GangProtection);

            Assert.AreEqual(600, taken);
            Assert.AreEqual(0, treasury.DirtyBalance);
            Assert.AreEqual(Start - 400, treasury.CleanBalance);
            CollectionAssert.AreEqual(new[] { MoneyKind.Dirty, MoneyKind.Clean }, _changes.Select(c => c.Kind));
            CollectionAssert.AreEqual(new[] { -200, -400 }, _changes.Select(c => c.Delta));
        }

        [Test]
        public void Extract_WhenTotalIsNotEnough_TakesEverythingAndNeverGoesNegative()
        {
            var treasury = new Treasury(100, _bus, isAuthority: true);
            treasury.Earn(MoneyKind.Dirty, 50, MoneyCategories.TableIncome);
            _changes.Clear();

            var taken = treasury.Extract(900, MoneyCategories.GangProtection);

            Assert.AreEqual(150, taken);
            Assert.AreEqual(0, treasury.CleanBalance);
            Assert.AreEqual(0, treasury.DirtyBalance);
        }

        [Test]
        public void Extract_WhenEmpty_ReturnsZeroAndPublishesNothing()
        {
            var treasury = new Treasury(0, _bus, isAuthority: true);

            Assert.AreEqual(0, treasury.Extract(100, MoneyCategories.GangProtection));
            Assert.AreEqual(0, _changes.Count);
        }

        [Test]
        public void Extract_WithNonPositiveAmount_Throws()
        {
            var treasury = Host();

            Assert.Throws<ArgumentOutOfRangeException>(() => treasury.Extract(0, MoneyCategories.GangProtection));
        }

        [Test]
        public void Ledger_SumsIncomeAndExpenseByCategory()
        {
            var treasury = Host();
            treasury.Earn(MoneyKind.Dirty, 30, MoneyCategories.TableIncome);
            treasury.Earn(MoneyKind.Dirty, 30, MoneyCategories.TableIncome);
            treasury.Earn(MoneyKind.Dirty, 15, MoneyCategories.Drink);
            treasury.Extract(50, MoneyCategories.GangProtection);

            var ledger = treasury.GetLedger();

            var table = ledger.Single(l => l.Category == MoneyCategories.TableIncome);
            Assert.AreEqual(60, table.Income);
            Assert.AreEqual(0, table.Expense);
            Assert.AreEqual(MoneyKind.Dirty, table.Kind);
            Assert.AreEqual(15, ledger.Single(l => l.Category == MoneyCategories.Drink).Income);
            Assert.AreEqual(50, ledger.Single(l => l.Category == MoneyCategories.GangProtection).Expense);
        }

        [Test]
        public void Ledger_KeepsCleanAndDirtyLinesOfTheSameCategorySeparate()
        {
            var treasury = Host();
            treasury.Extract(1, MoneyCategories.GangProtection); // dirty yok: temizden
            treasury.Earn(MoneyKind.Dirty, 10, MoneyCategories.TableIncome);
            treasury.Extract(5, MoneyCategories.GangProtection); // kirliden

            var lines = treasury.GetLedger().Where(l => l.Category == MoneyCategories.GangProtection).ToList();

            Assert.AreEqual(2, lines.Count);
            Assert.AreEqual(1, lines.Single(l => l.Kind == MoneyKind.Clean).Expense);
            Assert.AreEqual(5, lines.Single(l => l.Kind == MoneyKind.Dirty).Expense);
        }

        [Test]
        public void ResetLedger_ClearsLinesButNotBalances()
        {
            var treasury = Host();
            treasury.Earn(MoneyKind.Dirty, 30, MoneyCategories.TableIncome);

            treasury.ResetLedger();

            Assert.AreEqual(0, treasury.GetLedger().Count);
            Assert.AreEqual(30, treasury.DirtyBalance);
        }

        [Test]
        public void ClientTreasury_CannotChangeMoney()
        {
            var client = new Treasury(Start, _bus, isAuthority: false);

            Assert.Throws<InvalidOperationException>(() => client.Earn(MoneyKind.Clean, 1, MoneyCategories.LaundryFee));
            Assert.Throws<InvalidOperationException>(() => client.TrySpendClean(1, MoneyCategories.Upgrade));
            Assert.Throws<InvalidOperationException>(() => client.Extract(1, MoneyCategories.GangProtection));
            Assert.Throws<InvalidOperationException>(() => client.ResetLedger());
        }

        [Test]
        public void SnapshotReady_FiresAfterEveryChange()
        {
            var treasury = Host();
            var snapshots = new List<TreasurySnapshot>();
            treasury.SnapshotReady += snapshots.Add;

            treasury.Earn(MoneyKind.Dirty, 30, MoneyCategories.TableIncome);
            treasury.TrySpendClean(100, MoneyCategories.Upgrade);

            Assert.AreEqual(2, snapshots.Count);
            Assert.AreEqual(Start - 100, snapshots[1].CleanBalance);
            Assert.AreEqual(30, snapshots[1].DirtyBalance);
        }

        [Test]
        public void ApplySnapshot_OnClient_CopiesBalancesAndLedger()
        {
            var host = Host();
            host.Earn(MoneyKind.Dirty, 90, MoneyCategories.TableIncome);
            host.TrySpendClean(200, MoneyCategories.Upgrade);
            var client = new Treasury(0, new EventBus(), isAuthority: false);

            client.ApplySnapshot(host.CreateSnapshot());

            Assert.AreEqual(host.CleanBalance, client.CleanBalance);
            Assert.AreEqual(host.DirtyBalance, client.DirtyBalance);
            Assert.AreEqual(host.GetLedger().Count, client.GetLedger().Count);
        }

        [Test]
        public void ApplySnapshot_OnClient_PublishesMoneyChangedForTheDifference()
        {
            var host = Host();
            host.Earn(MoneyKind.Dirty, 90, MoneyCategories.TableIncome);
            var clientBus = new EventBus();
            var seen = new List<MoneyChanged>();
            clientBus.Subscribe<MoneyChanged>(seen.Add);
            var client = new Treasury(Start, clientBus, isAuthority: false);

            client.ApplySnapshot(host.CreateSnapshot());

            Assert.AreEqual(1, seen.Count);
            Assert.AreEqual(MoneyKind.Dirty, seen[0].Kind);
            Assert.AreEqual(90, seen[0].Delta);
            Assert.AreEqual(MoneyCategories.Sync, seen[0].Category);
        }

        [Test]
        public void ApplySnapshot_WithSameBalances_PublishesNothing()
        {
            var host = Host();
            var clientBus = new EventBus();
            var seen = new List<MoneyChanged>();
            clientBus.Subscribe<MoneyChanged>(seen.Add);
            var client = new Treasury(Start, clientBus, isAuthority: false);

            client.ApplySnapshot(host.CreateSnapshot());

            Assert.AreEqual(0, seen.Count);
        }

        [Test]
        public void ApplySnapshot_OnAuthority_Throws()
        {
            var host = Host();

            Assert.Throws<InvalidOperationException>(() => host.ApplySnapshot(host.CreateSnapshot()));
        }

        [Test]
        public void Snapshot_IsACopy_LaterChangesDoNotAffectIt()
        {
            var host = Host();
            var snapshot = host.CreateSnapshot();

            host.Earn(MoneyKind.Dirty, 99, MoneyCategories.TableIncome);

            Assert.AreEqual(0, snapshot.DirtyBalance);
            Assert.AreEqual(0, snapshot.Lines.Count);
        }
    }
}
