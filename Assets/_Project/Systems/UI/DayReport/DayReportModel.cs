using System;
using System.Collections.Generic;
using System.Linq;
using MrWashee.Economy;

namespace MrWashee.UI
{
    /// <summary>
    /// Kasanın anlık görüntüsünden (<see cref="TreasurySnapshot"/>) gün sonu defterini kurar. Hesap yapmaz:
    /// her kalem satırı Economy'nin kaydı olduğu gibi, bakiyeler Economy'nin bakiyesi. Yalnızca sıralar ve gruplar.
    /// Host ve istemciler aynı anlık görüntüden aynı defteri kurar (docs/21: herkes aynı defteri okur).
    /// </summary>
    public static class DayReportModel
    {
        public static DayReport Build(int day, TreasurySnapshot snapshot, DayReportLayout layout)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            if (layout == null)
            {
                throw new ArgumentNullException(nameof(layout));
            }

            var lines = snapshot.Lines.Where(l => !layout.Hidden.Contains(l.Category)).ToList();
            var placed = new HashSet<string>(StringComparer.Ordinal);
            var sections = new List<DayReportSection>();

            foreach (var definition in layout.Sections)
            {
                var categories = definition.Categories ?? Array.Empty<string>();
                var rows = new List<DayReportRow>();
                foreach (var category in categories)
                {
                    if (!placed.Add(category))
                    {
                        continue; // Aynı kalem iki bölümde tanımlıysa ilkinde gösterilir.
                    }

                    rows.AddRange(lines.Where(l => l.Category == category).OrderBy(l => l.Kind).Select(ToRow));
                }

                if (rows.Count > 0)
                {
                    sections.Add(new DayReportSection(definition.TitleKey, rows));
                }
            }

            var others = lines.Where(l => !placed.Contains(l.Category)).Select(ToRow).ToList();
            if (others.Count > 0)
            {
                sections.Add(new DayReportSection(layout.OtherTitleKey, others));
            }

            return new DayReport(day, sections, snapshot.CleanBalance, snapshot.DirtyBalance);
        }

        private static DayReportRow ToRow(LedgerLine line) =>
            new DayReportRow(line.Category, line.Kind, line.Income, line.Expense);
    }
}
