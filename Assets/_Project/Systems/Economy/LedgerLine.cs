using MrWashee.Shared;

namespace MrWashee.Economy
{
    /// <summary>Gün sonu hesabının bir satırı: bir kalemin, bir para türündeki toplam geliri ve gideri.</summary>
    public readonly struct LedgerLine
    {
        public string Category { get; }
        public MoneyKind Kind { get; }

        /// <summary>Toplam gelir (pozitif).</summary>
        public int Income { get; }

        /// <summary>Toplam gider (pozitif sayı olarak).</summary>
        public int Expense { get; }

        public LedgerLine(string category, MoneyKind kind, int income, int expense)
        {
            Category = category;
            Kind = kind;
            Income = income;
            Expense = expense;
        }
    }
}
