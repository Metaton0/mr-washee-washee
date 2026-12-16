using System;
using System.Globalization;
using MrWashee.Shared;

namespace MrWashee.Entry
{
    /// <summary>Kapı metinleri tablodan (docs/20: ekrana düz metin yazılmaz).</summary>
    public static class EntryText
    {
        /// <summary>Tezgah altındaki kağıdın metni, <c>UI</c> tablosunda; <c>{0}</c> = şifre.</summary>
        public const string NoteKey = "entry.note.text";

        /// <summary>Cümle: <c>Customers</c> tablosundan, <c>{0}</c> yerine kelime (o da <c>Customers</c> tablosundan).</summary>
        public static string Line(string lineKey, string wordKey)
        {
            if (string.IsNullOrEmpty(lineKey))
            {
                return string.Empty;
            }

            var line = Loc.Get(LocTables.Customers, lineKey);
            return string.IsNullOrEmpty(wordKey) ? line : SafeFormat(line, Loc.Get(LocTables.Customers, wordKey));
        }

        public static string Note(string wordKey) =>
            string.IsNullOrEmpty(wordKey) ? string.Empty : SafeFormat(Loc.Get(LocTables.UI, NoteKey), Loc.Get(LocTables.Customers, wordKey));

        private static string SafeFormat(string format, string word)
        {
            try
            {
                return string.Format(CultureInfo.InvariantCulture, format, word);
            }
            catch (FormatException)
            {
                return format;
            }
        }
    }
}
