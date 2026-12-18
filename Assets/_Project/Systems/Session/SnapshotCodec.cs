using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;

namespace MrWashee.Session
{
    /// <summary>
    /// Kasanın anlık görüntüsü ↔ ağda giden düz diziler (RPC yalnızca basit tipler taşır). Düz C#.
    /// </summary>
    public static class SnapshotCodec
    {
        public static void Encode(TreasurySnapshot snapshot, out string[] categories, out byte[] kinds, out int[] incomes, out int[] expenses)
        {
            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            var lines = snapshot.Lines ?? Array.Empty<LedgerLine>();
            categories = new string[lines.Count];
            kinds = new byte[lines.Count];
            incomes = new int[lines.Count];
            expenses = new int[lines.Count];
            for (var i = 0; i < lines.Count; i++)
            {
                categories[i] = lines[i].Category;
                kinds[i] = (byte)lines[i].Kind;
                incomes[i] = lines[i].Income;
                expenses[i] = lines[i].Expense;
            }
        }

        public static TreasurySnapshot Decode(int clean, int dirty, string[] categories, byte[] kinds, int[] incomes, int[] expenses)
        {
            var count = categories?.Length ?? 0;
            if ((kinds?.Length ?? 0) != count || (incomes?.Length ?? 0) != count || (expenses?.Length ?? 0) != count)
            {
                throw new ArgumentException("Kalem dizilerinin uzunlukları eşit olmalı.");
            }

            var lines = new List<LedgerLine>(count);
            for (var i = 0; i < count; i++)
            {
                lines.Add(new LedgerLine(categories[i], (MoneyKind)kinds[i], incomes[i], expenses[i]));
            }

            return new TreasurySnapshot(clean, dirty, lines);
        }
    }
}
