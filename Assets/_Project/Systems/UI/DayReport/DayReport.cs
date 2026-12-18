using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.UI
{
    /// <summary>Gün sonu hesabının bir satırı: Economy'nin kalem kaydı olduğu gibi (UI toplama yapmaz).</summary>
    public readonly struct DayReportRow
    {
        /// <summary>Kalem kimliği (<c>MoneyCategories</c>); ekrandaki adı <c>Ledger</c> tablosunda <c>category.&lt;id&gt;</c>.</summary>
        public string Category { get; }

        public MoneyKind Kind { get; }

        public int Income { get; }

        public int Expense { get; }

        public DayReportRow(string category, MoneyKind kind, int income, int expense)
        {
            Category = category;
            Kind = kind;
            Income = income;
            Expense = expense;
        }
    }

    /// <summary>Defterde bir başlık ve altındaki satırlar.</summary>
    public sealed class DayReportSection
    {
        /// <summary><c>Ledger</c> tablosundaki başlık anahtarı.</summary>
        public string TitleKey { get; }

        public IReadOnlyList<DayReportRow> Rows { get; }

        public DayReportSection(string titleKey, IReadOnlyList<DayReportRow> rows)
        {
            TitleKey = titleKey;
            Rows = rows;
        }
    }

    /// <summary>Gün sonu hesabı: biten gün, bölümler ve kasanın kapanış bakiyeleri (Economy'den).</summary>
    public sealed class DayReport
    {
        public int Day { get; }

        public IReadOnlyList<DayReportSection> Sections { get; }

        public int CleanBalance { get; }

        public int DirtyBalance { get; }

        /// <summary>Ertesi gün başında polise ödenecek rüşvet (₺, Suspicion <c>PoliceBribeDue</c>). 0 = yok.</summary>
        public int UpcomingBribe { get; }

        /// <summary>
        /// Şüphe durumu (docs/03), 0-100 tam sayı (Suspicion <c>SuspicionChanged</c>). <c>null</c> = gösterilmez:
        /// bar henüz açılmadı (1-3. gün, docs/10) ya da şüphe bilgisi gelmedi.
        /// </summary>
        public int? Suspicion { get; }

        public DayReport(int day, IReadOnlyList<DayReportSection> sections, int cleanBalance, int dirtyBalance,
            int upcomingBribe = 0, int? suspicion = null)
        {
            Day = day;
            Sections = sections;
            CleanBalance = cleanBalance;
            DirtyBalance = dirtyBalance;
            UpcomingBribe = upcomingBribe < 0 ? 0 : upcomingBribe;
            Suspicion = suspicion.HasValue ? Math.Max(0, Math.Min(100, suspicion.Value)) : (int?)null;
        }

        /// <summary>Aynı defter, ertesi günün rüşvetiyle.</summary>
        public DayReport WithUpcomingBribe(int amount) =>
            new DayReport(Day, Sections, CleanBalance, DirtyBalance, amount, Suspicion);

        /// <summary>Aynı defter, şüphe durumuyla (<c>null</c> = gösterme).</summary>
        public DayReport WithSuspicion(int? suspicion) =>
            new DayReport(Day, Sections, CleanBalance, DirtyBalance, UpcomingBribe, suspicion);
    }
}
