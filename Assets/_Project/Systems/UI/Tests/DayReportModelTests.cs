using System.Linq;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.UI.Tests
{
    public sealed class DayReportModelTests
    {
        private static DayReportLayout Layout() => new DayReportLayout(
            new[]
            {
                new DayReportSectionDefinition("section.laundry", MoneyCategories.LaundryFee),
                new DayReportSectionDefinition("section.casino", MoneyCategories.TableIncome, MoneyCategories.Drink),
                new DayReportSectionDefinition("section.deductions", MoneyCategories.GangProtection)
            },
            new[] { MoneyCategories.Sync, MoneyCategories.SaveLoad },
            "section.other");

        private static TreasurySnapshot Snapshot(params LedgerLine[] lines) => new TreasurySnapshot(1350, 220, lines);

        [Test]
        public void Build_KeepsLedgerNumbersAsTheyAre()
        {
            // UI hesap yapmaz: satır Economy'nin kaydıyla birebir aynı.
            var report = DayReportModel.Build(2, Snapshot(new LedgerLine(MoneyCategories.TableIncome, MoneyKind.Dirty, 180, 0)), Layout());

            var row = report.Sections.Single().Rows.Single();
            Assert.AreEqual(MoneyCategories.TableIncome, row.Category);
            Assert.AreEqual(MoneyKind.Dirty, row.Kind);
            Assert.AreEqual(180, row.Income);
            Assert.AreEqual(0, row.Expense);
            Assert.AreEqual(2, report.Day);
        }

        [Test]
        public void Build_BalancesComeFromTheSnapshot()
        {
            var report = DayReportModel.Build(1, Snapshot(), Layout());

            Assert.AreEqual(1350, report.CleanBalance);
            Assert.AreEqual(220, report.DirtyBalance);
        }

        [Test]
        public void Build_OrdersSectionsAndRowsByLayout()
        {
            var report = DayReportModel.Build(3, Snapshot(
                new LedgerLine(MoneyCategories.GangProtection, MoneyKind.Clean, 0, 100),
                new LedgerLine(MoneyCategories.Drink, MoneyKind.Dirty, 45, 0),
                new LedgerLine(MoneyCategories.LaundryFee, MoneyKind.Clean, 60, 0),
                new LedgerLine(MoneyCategories.GangProtection, MoneyKind.Dirty, 0, 500),
                new LedgerLine(MoneyCategories.TableIncome, MoneyKind.Dirty, 300, 0)), Layout());

            CollectionAssert.AreEqual(new[] { "section.laundry", "section.casino", "section.deductions" },
                report.Sections.Select(s => s.TitleKey));
            CollectionAssert.AreEqual(new[] { MoneyCategories.TableIncome, MoneyCategories.Drink },
                report.Sections[1].Rows.Select(r => r.Category));
            // Aynı kalem iki türden düştüyse iki satır (Economy kuralı), MoneyKind sırasıyla.
            CollectionAssert.AreEqual(new[] { MoneyKind.Clean, MoneyKind.Dirty }, report.Sections[2].Rows.Select(r => r.Kind));
        }

        [Test]
        public void Build_HidesSyncAndSaveLoad()
        {
            var report = DayReportModel.Build(1, Snapshot(
                new LedgerLine(MoneyCategories.Sync, MoneyKind.Dirty, 10, 0),
                new LedgerLine(MoneyCategories.SaveLoad, MoneyKind.Clean, 1500, 0)), Layout());

            Assert.AreEqual(0, report.Sections.Count);
        }

        [Test]
        public void Build_PutsUnlistedCategoryInOther()
        {
            // Düzende olmayan kalem kaybolmaz.
            var report = DayReportModel.Build(1, Snapshot(new LedgerLine(MoneyCategories.Upgrade, MoneyKind.Clean, 0, 400)), Layout());

            Assert.AreEqual("section.other", report.Sections.Single().TitleKey);
            Assert.AreEqual(400, report.Sections.Single().Rows.Single().Expense);
        }

        [Test]
        public void Build_SkipsEmptySections()
        {
            var report = DayReportModel.Build(1, Snapshot(new LedgerLine(MoneyCategories.LaundryFee, MoneyKind.Clean, 20, 0)), Layout());

            Assert.AreEqual(1, report.Sections.Count);
        }

        [Test]
        public void Build_HostAndClientSnapshots_GiveTheSameReport()
        {
            // Bitti sayılır (#10): tüm oyuncularda aynı rakamlar. İstemci host'un anlık görüntüsünü uygular.
            var bus = new EventBus();
            var host = new Treasury(1500, bus, isAuthority: true);
            var client = new Treasury(1500, new EventBus(), isAuthority: false);
            host.SnapshotReady += client.ApplySnapshot;
            host.Earn(MoneyKind.Dirty, 300, MoneyCategories.TableIncome);
            host.Earn(MoneyKind.Clean, 60, MoneyCategories.LaundryFee);
            host.Extract(350, MoneyCategories.GangProtection);

            var a = DayReportModel.Build(3, host.CreateSnapshot(), Layout());
            var b = DayReportModel.Build(3, client.CreateSnapshot(), Layout());

            Assert.AreEqual(Flatten(a), Flatten(b));
            Assert.AreEqual(a.CleanBalance, b.CleanBalance);
            Assert.AreEqual(a.DirtyBalance, b.DirtyBalance);
        }

        private static string Flatten(DayReport report) => string.Join("|",
            report.Sections.SelectMany(s => s.Rows.Select(r => $"{s.TitleKey}:{r.Category}:{r.Kind}:{r.Income}:{r.Expense}")));

        [Test]
        public void ReportAsset_ShowsLaunderedMoneyApartFromLaundryIncome()
        {
            // Oyun testi: aklanan kumarhane parası çamaşırhane geliri gibi görünüyordu.
            var layout = UnityEditor.AssetDatabase.LoadAssetAtPath<DayReportConfig>("Assets/_Project/Systems/UI/Data/DayReportConfig.asset").CreateLayout();
            var report = DayReportModel.Build(1, Snapshot(
                new LedgerLine(MoneyCategories.LaundryFee, MoneyKind.Clean, 112, 0),
                new LedgerLine(MoneyCategories.TableIncome, MoneyKind.Dirty, 300, 0),
                new LedgerLine(MoneyCategories.Laundering, MoneyKind.Clean, 300, 0),
                new LedgerLine(MoneyCategories.Laundering, MoneyKind.Dirty, 0, 300)), layout);

            Assert.AreEqual(MoneyCategories.LaundryFee, report.Sections.Single(s => s.TitleKey == "section.laundry").Rows.Single().Category);
            Assert.AreEqual(2, report.Sections.Single(s => s.TitleKey == "section.laundering").Rows.Count);
            foreach (var language in new[] { "tr", "en" })
            {
                var table = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Localization.Tables.StringTable>(
                    "Assets/_Project/Shared/Localization/Data/Tables/Ledger_" + language + ".asset");
                foreach (var section in layout.Sections)
                {
                    Assert.IsNotEmpty(table.GetEntry(section.TitleKey)?.Value ?? string.Empty, language + ": " + section.TitleKey);
                }
            }
        }
    }
}
