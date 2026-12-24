using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.UI.Tests
{
    public sealed class NotebookTextTests
    {
        // Metin yerine anahtar döner; {0} olan anahtarlar değeri de göstersin.
        private readonly NotebookText _text = new NotebookText((table, key) => key + "={0}");

        [Test]
        public void Pages_WrapBothWays()
        {
            Assert.AreEqual(NotebookPage.Notes, NotebookText.Turn(NotebookPage.Today, 1));
            Assert.AreEqual(NotebookPage.Yesterday, NotebookText.Turn(NotebookPage.Today, -1));
            Assert.AreEqual(NotebookPage.Today, NotebookText.Turn(NotebookPage.Yesterday, 1));
        }

        [Test]
        public void Today_ShowsDayTimeMoneyNewestNoteAndRole()
        {
            var body = _text.Body(NotebookPage.Today, new NotebookState
            {
                Day = 3, DayRunning = true, SecondsLeft = 125f, Clean = 400, Dirty = 90, Role = RoleId.Cashier,
                Notes = new[] { "oldman.note.day1", "oldman.note.day3" }
            });
            StringAssert.Contains("notebook.day=3", body);
            StringAssert.Contains("notebook.closing=02:05", body);
            StringAssert.Contains("report.balance.clean=400", body);
            StringAssert.Contains("report.balance.dirty=90", body);
            StringAssert.Contains("oldman.note.day3", body);
            StringAssert.DoesNotContain("oldman.note.day1", body);
            StringAssert.Contains("roles.desc.cashier", body);
        }

        [Test]
        public void Today_BeforeFirstDay_AndAfterClosing()
        {
            StringAssert.Contains("notebook.day.none", _text.Body(NotebookPage.Today, default));
            var late = _text.Body(NotebookPage.Today, new NotebookState { Day = 1, DayRunning = true, SecondsLeft = -4f });
            StringAssert.Contains("notebook.closed", late);
        }

        [Test]
        public void Notes_NewestFirst()
        {
            var body = _text.Body(NotebookPage.Notes, new NotebookState { Notes = new[] { "a", "b" } });
            Assert.Less(body.IndexOf("• b", System.StringComparison.Ordinal), body.IndexOf("• a", System.StringComparison.Ordinal));
            StringAssert.Contains("notebook.notes.none", _text.Body(NotebookPage.Notes, default));
        }

        [Test]
        public void Yesterday_ListsNetPerRow()
        {
            var section = new DayReportSection("s", new[]
            {
                new DayReportRow("laundry", MoneyKind.Clean, 100, 30), new DayReportRow("bribe", MoneyKind.Clean, 0, 50)
            });
            var report = new DayReport(2, new[] { section }, 320, 80);
            var body = _text.Body(NotebookPage.Yesterday, new NotebookState { Yesterday = report });
            StringAssert.Contains("report.title=2", body);
            StringAssert.Contains("report.amount.income=70", body);
            StringAssert.Contains("report.amount.expense=50", body);
            StringAssert.Contains("report.balance.clean=320", body);
            StringAssert.Contains("notebook.yesterday.none", _text.Body(NotebookPage.Yesterday, default));
        }

        [Test]
        public void EveryRole_HasItsOwnTip()
        {
            var keys = new System.Collections.Generic.HashSet<string>();
            foreach (RoleId role in System.Enum.GetValues(typeof(RoleId)))
            {
                Assert.IsTrue(keys.Add(NotebookText.RoleKey(role)), role.ToString());
            }
        }
    }
}
