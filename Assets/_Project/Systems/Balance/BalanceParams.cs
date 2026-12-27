using System;

namespace MrWashee.Balance
{
    /// <summary>
    /// Simülasyonun kullandığı oyun sayıları. Burada değer yok: testte config asset'lerinden doldurulur
    /// (<c>Tests/BalanceParamsLoader</c>), dotnet aracında da aynı asset'lerden okunur. docs/10.
    /// </summary>
    public sealed class BalanceParams
    {
        // EconomyConfig
        public int StartingCleanMoney;
        public int LaundryFee;
        public int TableIncomePerSeatPer10s;
        public float AttendedTableBonus;
        public int CaughtCheaterBounty;
        public int UncaughtCheaterPenalty;

        // BarConfig
        public int DrinkPrice;
        public float DrinkMoodGain;
        public float DrinkPlayTimeBonus;
        public int MaxEffectiveDrinks;
        public int TipMin;
        public int TipMax;
        public float TipMoodThreshold;
        /// <summary>Oynayacak kimse çıkana kadar barda bekleyenin bıraktığı para ve aralığı.</summary>
        public int BarWaitIncome;
        public float BarWaitSeconds;

        // TableConfig
        public int StartingTables;
        public int MaxTables;
        public int SeatsPerTable;
        public float PayoutIntervalSeconds;

        // Müşteri türleri (CustomerTypeDefinition)
        public float RegularBaseMood;
        public float RegularPlayMin;
        public float RegularPlayMax;
        public float WaitMoodLossPer10s;
        public float CopBaseMood;
        public float CopWaitMoodLossPer10s;
        public float PersistentInsistChance;
        public float SelfServeDelaySeconds;

        // CustomerArrivalConfig: [gün-1] → sayılar
        public int[] LaundryPerDay;
        public int[] RegularsPerDay;
        public int[] PersistentPerDay;
        public float FirstArrivalSeconds;
        public float LastArrivalFraction;
        public float OpenSeconds;
        public float CopWindowStart;
        public float CopWindowEnd;

        // MachineConfig
        public int MachineCount;
        public int BrokenOnFirstDay;
        public float WashCycleSeconds;
        public float BreakChancePerCycle;
        public float RepairSeconds;

        // LaunderingConfig
        public int MaxLoadAmount;
        public int SafeConcurrentLoads;
        public float StandInSlowdown;
        public float AutoLaunderShare;
        public int CashOutCommission;
        public float CashOutTicketSeconds;

        // CheatingConfig
        public int FirstRandomCheatDay;
        public float RandomCheatChance;
        public float EmptySpotterChanceMultiplier;
        public int ScriptedCheaterDay;

        // SuspicionConfig
        public int SuspicionRevealDay;
        public float MajorBrawl;
        public float CopLedIntoCasino;
        public float CopThrownOut;
        public float LaunderingNearCop;
        public float LaunderingOverThreshold;
        public float UnauthorizedCasinoEntry;
        public float ThrownOut;
        public float FalseCheatAccusation;
        public float NightlyDecay;
        public float CopServedAsCustomer;
        public float LaundryCustomerServed;
        public float LaundryCustomerDailyCap;
        public float WatchedFrom;
        public float TailedFrom;
        public float HotFrom;

        // Polis (SuspicionConfig, #19)
        public int CopFirstDay;
        public int[] CopsPerLevel; // Calm, Watched, Tailed, Hot, Full
        public float CopPasswordChanceWhenHot;
        public int BribeBase;
        public int BribePerExcess;
        public float BribeEndsBelow;

        // GangConfig
        public int GangDay;
        public float GangArrivalSeconds;
        public int Harac;
        public int FightLossTake;

        // BasketConfig
        public int BasketDay;
        public float BasketArrivalSeconds;
        public float BasketLaundryChance;
        public int BasketMoneyMin;
        public int BasketMoneyMax;
        public int BasketLaundryFee;
        public float ExtraBasketChance;
        public float ExtraBasketDelaySeconds;

        // Upgrades
        public int Table3Price;
        public int Table3UnlockAfterDay;
        public int CctvPrice;
        public int CctvUnlockAfterDay;

        // PlayerScalingConfig: [oyuncu-1]
        public float[] FlowByPlayers;
        public float[] IncidentByPlayers;
        public float[] ExtortionByPlayers;

        public int DemoDays = 5;

        public BalanceParams Clone()
        {
            var copy = (BalanceParams)MemberwiseClone();
            copy.LaundryPerDay = (int[])LaundryPerDay.Clone();
            copy.RegularsPerDay = (int[])RegularsPerDay.Clone();
            copy.PersistentPerDay = (int[])PersistentPerDay.Clone();
            copy.CopsPerLevel = (int[])CopsPerLevel.Clone();
            copy.FlowByPlayers = (float[])FlowByPlayers.Clone();
            copy.IncidentByPlayers = (float[])IncidentByPlayers.Clone();
            copy.ExtortionByPlayers = (float[])ExtortionByPlayers.Clone();
            return copy;
        }

        internal static int ForDay(int[] perDay, int day)
        {
            if (perDay == null || perDay.Length == 0)
            {
                return 0;
            }

            return perDay[Math.Min(day, perDay.Length) - 1];
        }

        internal static float ForPlayers(float[] byPlayers, int players)
        {
            if (byPlayers == null || byPlayers.Length == 0)
            {
                return 1f;
            }

            return byPlayers[Math.Max(1, Math.Min(players, byPlayers.Length)) - 1];
        }
    }
}
