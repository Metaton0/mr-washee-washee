namespace MrWashee.Shared
{
    /// <summary>
    /// Kasiyer bir makineye aklama yükü koydu. Yayıncı: <c>Laundering</c> (yalnızca host). Eşik üstüyse ayrıca
    /// <see cref="SuspicionIncident"/> (<see cref="SuspicionIncidentKind.LaunderingOverThreshold"/>) yayınlanır.
    /// </summary>
    public readonly struct LaunderLoadStarted : IGameEvent
    {
        public int MachineIndex { get; }

        /// <summary>Yükteki kirli para (₺).</summary>
        public int Amount { get; }

        /// <summary>Güvenli eşiğin üstünde mi başladı (şüphe getirdi mi)?</summary>
        public bool OverThreshold { get; }

        /// <summary>Yükün geldiği para çuvalı; çuvalsız yükte 0.</summary>
        public int SackId { get; }

        public LaunderLoadStarted(int machineIndex, int amount, bool overThreshold, int sackId = 0)
        {
            MachineIndex = machineIndex;
            Amount = amount;
            OverThreshold = overThreshold;
            SackId = sackId;
        }
    }

    /// <summary>
    /// Kirli para temize geçti. Yayıncı: <c>Laundering</c> (yalnızca host). Makine yükü bitince ya da kasiyer yokken gün
    /// sonunda kendiliğinden (<see cref="MachineIndex"/> = <see cref="NoMachine"/>).
    /// </summary>
    public readonly struct MoneyLaundered : IGameEvent
    {
        public const int NoMachine = -1;

        public int MachineIndex { get; }

        /// <summary>Kasaya giren temiz para (₺).</summary>
        public int CleanAmount { get; }

        public MoneyLaundered(int machineIndex, int cleanAmount)
        {
            MachineIndex = machineIndex < 0 ? NoMachine : machineIndex;
            CleanAmount = cleanAmount;
        }
    }

    /// <summary>
    /// Kasada bekleyen fiş sayısı değişti (gazinodan çıkan müşteri geldi, nakite çevrildi ya da süresi doldu).
    /// Yayıncı: <c>Laundering</c> (yalnızca host). Kasanın ekranı bunu gösterir (docs/21).
    /// </summary>
    public readonly struct CashOutQueueChanged : IGameEvent
    {
        public int PendingTickets { get; }

        public CashOutQueueChanged(int pendingTickets)
        {
            PendingTickets = pendingTickets;
        }
    }
}
