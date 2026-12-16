using System;
using System.Linq;
using NUnit.Framework;
using MrWashee.Shared;

namespace MrWashee.Economy.Tests
{
    public class RepairPaymentTests
    {
        private EventBus _bus;

        [SetUp]
        public void SetUp() => _bus = new EventBus();

        [Test]
        public void Bill_ExtractsTotalAsRepairLine_DirtyFirst()
        {
            var treasury = new Treasury(1000, _bus, isAuthority: true);
            treasury.Earn(MoneyKind.Dirty, 100, MoneyCategories.TableIncome);
            using var payment = new RepairPayment(_bus, treasury);

            _bus.Publish(new RepairBillReady(3, 185, 3));

            Assert.AreEqual(185, payment.LastPaid);
            Assert.AreEqual(0, treasury.DirtyBalance);
            Assert.AreEqual(1000 - 85, treasury.CleanBalance);
            var repair = treasury.GetLedger().Where(l => l.Category == MoneyCategories.Repair).ToList();
            Assert.AreEqual(185, repair.Sum(l => l.Expense));
            Assert.AreEqual(0, repair.Sum(l => l.Income));
        }

        [Test]
        public void Bill_MoreThanCash_TakesWhatIsThereNoDebt()
        {
            var treasury = new Treasury(50, _bus, isAuthority: true);
            using var payment = new RepairPayment(_bus, treasury);

            _bus.Publish(new RepairBillReady(3, 185, 3));

            Assert.AreEqual(50, payment.LastPaid);
            Assert.AreEqual(0, treasury.CleanBalance);
            Assert.AreEqual(0, treasury.DirtyBalance);
        }

        [Test]
        public void ZeroBill_AddsNoLine()
        {
            var treasury = new Treasury(1000, _bus, isAuthority: true);
            using var payment = new RepairPayment(_bus, treasury);

            _bus.Publish(new RepairBillReady(1, 0, 0));

            Assert.AreEqual(0, payment.LastPaid);
            Assert.AreEqual(1000, treasury.CleanBalance);
            Assert.IsEmpty(treasury.GetLedger());
        }

        [Test]
        public void Dispose_StopsListening()
        {
            var treasury = new Treasury(1000, _bus, isAuthority: true);
            var payment = new RepairPayment(_bus, treasury);
            payment.Dispose();

            _bus.Publish(new RepairBillReady(1, 100, 1));

            Assert.AreEqual(1000, treasury.CleanBalance);
        }

        [Test]
        public void NullArguments_Throw()
        {
            var treasury = new Treasury(0, _bus, isAuthority: true);
            Assert.Throws<ArgumentNullException>(() => new RepairPayment(null, treasury));
            Assert.Throws<ArgumentNullException>(() => new RepairPayment(_bus, null));
        }
    }
}
