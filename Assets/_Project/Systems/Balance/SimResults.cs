using System.Collections.Generic;

namespace MrWashee.Balance
{
    /// <summary>Bir günün sonu (gün sonu hesabı + geliştirme ekranı sonrası).</summary>
    public sealed class DayResult
    {
        public int Day;

        // Gelirler
        public int TableIncome;
        public int Drinks;
        public int Tips;
        public int CashOut;
        public int Bounty;
        public int LaundryIncome;
        public int BasketMoney;

        // Giderler
        public int UncaughtPenalty;
        public int GangTaken;
        public int RepairBill;
        public int BribePaid;
        public int LaunderLoss;
        public int UpgradesSpent;

        public int Laundered;
        public int OverThresholdLoads;

        public int CleanEnd;
        public int DirtyEnd;
        public float SuspicionEnd;
        public float ExcessEnd;
        public float SuspicionPeak;

        public int RegularsServed;
        public int CustomersLost;
        public int CheatersCaught;
        public int CheatersUncaught;
        public int Cops;
        public int CopsIntoCasino;

        /// <summary>Gün sonu hesabından sonra, geliştirme ekranından önceki temiz para.</summary>
        public int CleanBeforeUpgrades;

        /// <summary>Gün sonu temiz para CCTV'ye yetiyor muydu (satın almadan önce).</summary>
        public bool CctvAffordable;

        public int Income => TableIncome + Drinks + Tips + CashOut + Bounty + LaundryIncome + BasketMoney;
        public int Total => CleanEnd + DirtyEnd;
    }

    public sealed class RunResult
    {
        public readonly List<DayResult> Days = new List<DayResult>();
        public bool Raided;
        public int RaidDay;
        public bool BoughtTable3;
        public int Table3Day;
        public bool BoughtCctv;
        public int CctvDay;
        public int BribeDays;

        public DayResult Last => Days.Count > 0 ? Days[Days.Count - 1] : null;
    }
}
