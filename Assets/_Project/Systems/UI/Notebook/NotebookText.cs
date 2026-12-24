using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using MrWashee.Shared;

namespace MrWashee.UI
{
    public enum NotebookPage
    {
        Today,
        Notes,
        Yesterday
    }

    /// <summary>Defterin o an gösterdiği bilgi.</summary>
    public struct NotebookState
    {
        /// <summary>Süren ya da son biten gün; henüz gün başlamadıysa 0.</summary>
        public int Day;

        public bool DayRunning;

        /// <summary>Kapanışa kalan süre (sn).</summary>
        public float SecondsLeft;

        /// <summary>Oyuncunun rolü; ipucu buna göre yazılır.</summary>
        public RoleId Role;

        public int Clean;

        public int Dirty;

        /// <summary>Yaşlı adamın notları (<c>OldMan</c> tablosu anahtarları), eskiden yeniye.</summary>
        public IReadOnlyList<string> Notes;

        /// <summary>Son kapanan günün hesabı; yoksa <c>null</c>.</summary>
        public DayReport Yesterday;
    }

    /// <summary>
    /// Oyuncunun defterinin (Tab, docs/21) sayfa metinleri. Şifre bilerek yazılmaz (docs/21). Düz C#.
    /// </summary>
    public sealed class NotebookText
    {
        public const int PageCount = 3;

        private readonly Func<string, string, string> _loc;

        /// <param name="loc">(tablo, anahtar) → metin; genelde <c>Loc.Get</c>.</param>
        public NotebookText(Func<string, string, string> loc) => _loc = loc ?? throw new ArgumentNullException(nameof(loc));

        public static NotebookPage Turn(NotebookPage page, int step) =>
            (NotebookPage)((((int)page + step) % PageCount + PageCount) % PageCount);

        public string Title(NotebookPage page) => Ui("notebook.title." + page.ToString().ToLowerInvariant());

        public string Body(NotebookPage page, NotebookState state)
        {
            switch (page)
            {
                case NotebookPage.Notes: return Notes(state);
                case NotebookPage.Yesterday: return Yesterday(state.Yesterday);
                default: return Today(state);
            }
        }

        private string Today(NotebookState state)
        {
            var text = new StringBuilder();
            text.AppendLine(state.Day > 0 ? Format("notebook.day", state.Day) : Ui("notebook.day.none"));
            if (state.DayRunning)
            {
                var left = TimeSpan.FromSeconds(Math.Max(0f, state.SecondsLeft));
                text.AppendLine(state.SecondsLeft > 0f
                    ? Format("notebook.closing", left.ToString("mm\\:ss", CultureInfo.InvariantCulture))
                    : Ui("notebook.closed"));
            }

            text.AppendLine(Format("report.balance.clean", state.Clean));
            text.AppendLine(Format("report.balance.dirty", state.Dirty));
            if (state.Notes != null && state.Notes.Count > 0)
            {
                text.AppendLine();
                text.Append(Note(state.Notes[state.Notes.Count - 1]));
            }

            text.AppendLine().AppendLine();
            text.Append(Ui(RoleKey(state.Role)));
            return text.ToString().TrimEnd();
        }

        /// <summary>Rolün kısa ipucu; rol seçilmediyse genel söz.</summary>
        public static string RoleKey(RoleId role)
        {
            switch (role)
            {
                case RoleId.Laundromat: return "roles.desc.laundromat";
                case RoleId.Brawler: return "roles.desc.brawler";
                case RoleId.CheatSpotter: return "roles.desc.cheat_spotter";
                case RoleId.Cashier: return "roles.desc.cashier";
                case RoleId.Bartender: return "roles.desc.bartender";
                default: return "notebook.role.none";
            }
        }

        private string Notes(NotebookState state)
        {
            if (state.Notes == null || state.Notes.Count == 0)
            {
                return Ui("notebook.notes.none");
            }

            // En yeni not üstte: sayfa dolunca eskiler aşağıda kalır.
            var lines = new List<string>(state.Notes.Count);
            for (var i = state.Notes.Count - 1; i >= 0; i--)
            {
                lines.Add(Note(state.Notes[i]));
            }

            return string.Join("\n\n", lines);
        }

        private string Yesterday(DayReport report)
        {
            if (report == null)
            {
                return Ui("notebook.yesterday.none");
            }

            var text = new StringBuilder();
            text.AppendLine(Format("report.title", report.Day));
            foreach (var section in report.Sections)
            {
                foreach (var row in section.Rows)
                {
                    text.AppendLine(string.Format(CultureInfo.InvariantCulture, "{0}: {1}",
                        _loc(LocTables.Ledger, "category." + row.Category), Net(row)));
                }
            }

            text.AppendLine(Format("report.balance.clean", report.CleanBalance));
            text.Append(Format("report.balance.dirty", report.DirtyBalance));
            return text.ToString();
        }

        private string Net(DayReportRow row)
        {
            var net = row.Income - row.Expense;
            return Format(net >= 0 ? "report.amount.income" : "report.amount.expense", Math.Abs(net));
        }

        private string Note(string key) => "• " + _loc(LocTables.OldMan, key);

        private string Ui(string key) => _loc(LocTables.UI, key);

        private string Format(string key, object value) => string.Format(CultureInfo.InvariantCulture, Ui(key), value);
    }
}
