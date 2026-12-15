using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MrWashee.Save;

namespace MrWashee.UI
{
    /// <summary>
    /// Ana menünün kayda göre görünümü (docs/21 "Menüler", Ferhat'ın kararı): kayıt yoksa "Oyna"; kayıt varsa
    /// "Devam et" (oyun listesi, demo kayıtları "Demodan devam et") ve "Yeni oyun". Düz C#.
    /// </summary>
    public static class MainMenuModel
    {
        public const string PlayKey = "menu.main.play";
        public const string NewGameKey = "menu.main.new_game";
        public const string ContinueEntryKey = "menu.main.continue_entry";
        public const string DemoContinueEntryKey = "menu.main.continue_demo_entry";

        /// <summary>İlk düğmenin metni: devam edilecek oyun varsa "Yeni oyun", yoksa "Oyna".</summary>
        public static string PrimaryButtonKey(int continueCount) => continueCount > 0 ? NewGameKey : PlayKey;

        /// <summary>
        /// "Devam et" satırları, en yeni önce, en fazla <paramref name="maxEntries"/>. Tam sürümde demo kayıtları
        /// "Demodan devam et" olarak yazılır (docs/19).
        /// </summary>
        public static IReadOnlyList<ContinueEntry> BuildContinueList(IEnumerable<SaveRunInfo> runs, string gameBuild,
            int maxEntries)
        {
            if (runs == null)
            {
                throw new ArgumentNullException(nameof(runs));
            }

            var markDemo = gameBuild == SaveBuild.Full;
            return runs
                .OrderByDescending(r => r.CreatedAtUtc)
                .ThenByDescending(r => r.Day)
                .Take(Math.Max(0, maxEntries))
                .Select(r => new ContinueEntry(r.RunId,
                    markDemo && r.Build == SaveBuild.Demo ? DemoContinueEntryKey : ContinueEntryKey, r.Day,
                    r.CreatedAtUtc))
                .ToList();
        }

        /// <summary>Satır metni: tablodaki kalıba gün ve yerel saatle tarih (<c>yyyy-MM-dd HH:mm</c>) girer.</summary>
        public static string FormatEntry(string pattern, ContinueEntry entry, TimeZoneInfo zone = null)
        {
            var local = TimeZoneInfo.ConvertTimeFromUtc(entry.CreatedAtUtc, zone ?? TimeZoneInfo.Local);
            return string.Format(CultureInfo.InvariantCulture, pattern ?? string.Empty, entry.Day,
                local.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        }
    }
}
