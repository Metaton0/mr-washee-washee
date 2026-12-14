using System.Collections.Generic;

namespace MrWashee.Economy
{
    /// <summary>Kasanın değişmez bir kopyası: host'tan istemcilere giden durum.</summary>
    public sealed class TreasurySnapshot
    {
        public int CleanBalance { get; }
        public int DirtyBalance { get; }
        public IReadOnlyList<LedgerLine> Lines { get; }

        public TreasurySnapshot(int cleanBalance, int dirtyBalance, IReadOnlyList<LedgerLine> lines)
        {
            CleanBalance = cleanBalance;
            DirtyBalance = dirtyBalance;
            Lines = new List<LedgerLine>(lines ?? new List<LedgerLine>()).AsReadOnly();
        }
    }
}
