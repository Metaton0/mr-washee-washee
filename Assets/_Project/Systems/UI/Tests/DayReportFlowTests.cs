using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.UI.Tests
{
    public sealed class DayReportFlowTests
    {
        private EventBus _bus;
        private Treasury _treasury;
        private List<int> _confirmed;

        private static DayReportLayout Layout() => new DayReportLayout(
            new[] { new DayReportSectionDefinition("section.casino", MoneyCategories.TableIncome) },
            new[] { MoneyCategories.Sync }, "section.other");

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(1500, _bus, isAuthority: true);
            _confirmed = new List<int>();
            _bus.Subscribe<DayReportConfirmed>(e => _confirmed.Add(e.DayNumber));
        }

        private DayReportFlow Flow(bool host = true) => new DayReportFlow(_bus, _treasury.CreateSnapshot, Layout(), host);

        [Test]
        public void DayEnded_OpensTheReportForThatDay()
        {
            using (var flow = Flow())
            {
                DayReport shown = null;
                flow.Shown += r => shown = r;
                _treasury.Earn(MoneyKind.Dirty, 90, MoneyCategories.TableIncome);

                _bus.Publish(new DayEnded(2));

                Assert.IsTrue(flow.IsOpen);
                Assert.AreEqual(2, shown.Day);
                Assert.AreEqual(90, shown.Sections[0].Rows[0].Income);
            }
        }

        [Test]
        public void PoliceBribeDue_ShowsTomorrowsBribe_EitherOrder()
        {
            using (var flow = Flow())
            {
                DayReport shown = null;
                flow.Shown += r => shown = r;

                // Host'ta rüşvet DayEnded'de defterden önce duyurulur; istemcide ağdan sonra gelir.
                _bus.Publish(new PoliceBribeDue(5, 375));
                _bus.Publish(new DayEnded(4));
                Assert.AreEqual(375, shown.UpcomingBribe);

                _bus.Publish(new DayStarted(5));
                _bus.Publish(new DayEnded(5));
                Assert.AreEqual(0, shown.UpcomingBribe, "Eski duyuru ertesi günün defterine taşınmaz.");

                _bus.Publish(new PoliceBribeDue(6, 260));
                Assert.AreEqual(260, shown.UpcomingBribe);
            }
        }

        [Test]
        public void DebtStatus_ShowsDaysLeftAndAmount_EitherOrder()
        {
            using (var flow = Flow())
            {
                DayReport shown = null;
                flow.Shown += r => shown = r;

                // Mafya vadesi (#144): host'ta gün sonunda defterden sonra da gelebilir.
                _bus.Publish(new DayEnded(5));
                Assert.AreEqual(0, shown.DebtDaysLeft, "haber verilmeden satır yok");

                _bus.Publish(new DebtStatusChanged(true, 10, 3000, 0));
                Assert.AreEqual(5, shown.DebtDaysLeft);
                Assert.AreEqual(3000, shown.DebtAmount);

                _bus.Publish(new DayStarted(6));
                _bus.Publish(new DayEnded(8));
                Assert.AreEqual(2, shown.DebtDaysLeft);
            }
        }

        [Test]
        public void DebtStatus_NotAnnounced_NoLine()
        {
            using (var flow = Flow())
            {
                DayReport shown = null;
                flow.Shown += r => shown = r;
                _bus.Publish(new DebtStatusChanged(false, 10, 3000, 0));

                _bus.Publish(new DayEnded(3));

                Assert.AreEqual(0, shown.DebtDaysLeft);
            }
        }

        [Test]
        public void SuspicionHidden_BeforeBarIsRevealed()
        {
            using (var flow = Flow())
            {
                DayReport shown = null;
                flow.Shown += r => shown = r;

                // 1-3. gün bar arkada sayılır ama görünmez (docs/10); defterde de görünmez.
                _bus.Publish(new SuspicionChanged(40f, 0f, isRevealed: false));
                _bus.Publish(new DayEnded(2));

                Assert.IsNull(shown.Suspicion);
            }
        }

        [Test]
        public void SuspicionShown_WhenRevealed_RoundedAndRefreshedWhileOpen()
        {
            using (var flow = Flow())
            {
                DayReport shown = null;
                flow.Shown += r => shown = r;

                _bus.Publish(new SuspicionChanged(62.5f, 0f, isRevealed: true));
                _bus.Publish(new DayEnded(4));
                Assert.AreEqual(63, shown.Suspicion);

                // İstemcide şüphe defterden sonra gelebilir: açık defter yenilenir.
                _bus.Publish(new SuspicionChanged(100f, 12f, isRevealed: true));
                Assert.AreEqual(100, shown.Suspicion);
            }
        }

        [Test]
        public void SuspicionAndBribe_BothKept()
        {
            using (var flow = Flow())
            {
                DayReport shown = null;
                flow.Shown += r => shown = r;

                _bus.Publish(new SuspicionChanged(80f, 0f, isRevealed: true));
                _bus.Publish(new PoliceBribeDue(5, 375));
                _bus.Publish(new DayEnded(4));

                Assert.AreEqual(80, shown.Suspicion);
                Assert.AreEqual(375, shown.UpcomingBribe);
            }
        }

        [Test]
        public void RepairBillAfterDayEnded_AddsRepairRowToOpenReport()
        {
            using (var flow = Flow())
            using (new RepairPayment(_bus, _treasury))
            {
                DayReport shown = null;
                flow.Shown += r => shown = r;
                _bus.Publish(new DayEnded(3));

                // Props tamir hesabını DayEnded'den sonra yayınlar; açık defter yenilenmeli.
                _bus.Publish(new RepairBillReady(3, 185, 3));

                Assert.AreEqual(3, shown.Day);
                var repair = 0;
                foreach (var section in shown.Sections)
                {
                    foreach (var row in section.Rows)
                    {
                        if (row.Category == MoneyCategories.Repair)
                        {
                            repair += row.Expense;
                        }
                    }
                }

                Assert.AreEqual(185, repair);
            }
        }

        [Test]
        public void Confirm_OnHost_PublishesDayReportConfirmedAndCloses()
        {
            using (var flow = Flow())
            {
                var closed = 0;
                flow.Closed += () => closed++;
                _bus.Publish(new DayEnded(2));

                var result = flow.Confirm();

                Assert.IsTrue(result);
                CollectionAssert.AreEqual(new[] { 2 }, _confirmed);
                Assert.IsFalse(flow.IsOpen);
                Assert.AreEqual(1, closed);
            }
        }

        [Test]
        public void Confirm_Twice_PublishesOnce()
        {
            using (var flow = Flow())
            {
                _bus.Publish(new DayEnded(1));

                flow.Confirm();
                var second = flow.Confirm();

                Assert.IsFalse(second);
                Assert.AreEqual(1, _confirmed.Count);
            }
        }

        [Test]
        public void Confirm_WhenClosed_DoesNothing()
        {
            using (var flow = Flow())
            {
                Assert.IsFalse(flow.Confirm());
                Assert.AreEqual(0, _confirmed.Count);
            }
        }

        [Test]
        public void Confirm_OnClient_Throws()
        {
            using (var flow = Flow(host: false))
            {
                _bus.Publish(new DayEnded(1));

                Assert.Throws<InvalidOperationException>(() => flow.Confirm());
                Assert.AreEqual(0, _confirmed.Count);
            }
        }

        [Test]
        public void DayStarted_ClosesTheReportOnClient()
        {
            using (var flow = Flow(host: false))
            {
                _bus.Publish(new DayEnded(1));

                _bus.Publish(new DayStarted(2));

                Assert.IsFalse(flow.IsOpen);
            }
        }

        [Test]
        public void HostConfirmation_ClosesTheReportOnClient()
        {
            using (var flow = Flow(host: false))
            {
                _bus.Publish(new DayEnded(1));

                _bus.Publish(new DayReportConfirmed(1));

                Assert.IsFalse(flow.IsOpen);
            }
        }

        [Test]
        public void MoneyChange_WhileOpen_RefreshesTheNumbers()
        {
            // İstemcide host'un anlık görüntüsü gün bittikten sonra gelebilir.
            using (var flow = Flow())
            {
                var shown = new List<DayReport>();
                flow.Shown += shown.Add;
                _bus.Publish(new DayEnded(1));

                _treasury.Earn(MoneyKind.Dirty, 40, MoneyCategories.TableIncome);

                Assert.AreEqual(2, shown.Count);
                Assert.AreEqual(40, flow.Current.Sections[0].Rows[0].Income);
            }
        }

        [Test]
        public void AfterDispose_IgnoresDayEvents()
        {
            var flow = Flow();
            flow.Dispose();

            _bus.Publish(new DayEnded(1));

            Assert.IsFalse(flow.IsOpen);
        }
    }
}
