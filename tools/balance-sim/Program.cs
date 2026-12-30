// Denge simülasyonu, Unity'siz (dotnet). Ayrıntı: Assets/_Project/Systems/Balance/README.md
// Kullanım: dotnet run --project tools/balance-sim -- <koşu> [check|pct|compact|detail] [Alan=değer ...]
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using MrWashee.Balance;

static class Program
{
    static string Root = FindRoot();
    static string FindRoot()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "Assets/_Project"))) dir = dir.Parent;
        if (dir == null) throw new Exception("Repo kökü bulunamadı (Assets/_Project).");
        return Path.Combine(dir.FullName, "Assets/_Project") + "/";
    }
    static Dictionary<string,string> Y(string rel)
    {
        var d = new Dictionary<string,string>();
        foreach (var line in File.ReadAllLines(Root + rel))
        {
            var m = Regex.Match(line, @"^  (_\w+): (.*)$");
            if (m.Success) d[m.Groups[1].Value] = m.Groups[2].Value.Trim();
        }
        return d;
    }
    static float F(Dictionary<string,string> d, string k, float? def = null) { if (d.TryGetValue(k, out var v)) return float.Parse(v, CultureInfo.InvariantCulture); if (def.HasValue) return def.Value; throw new Exception("missing " + k); }
    static int I(Dictionary<string,string> d, string k, int? def = null) => (int)F(d, k, def);

    static BalanceParams Load()
    {
        var eco = Y("Systems/Economy/Data/EconomyConfig.asset");
        var bar = Y("Systems/Bar/Data/BarConfig.asset");
        var tab = Y("Systems/Tables/Data/TableConfig.asset");
        var reg = Y("Systems/Customers/Data/RegularCustomer.asset");
        var cop = Y("Systems/Customers/Data/CopCustomer.asset");
        var per = Y("Systems/Customers/Data/PersistentCustomer.asset");
        var flow = Y("Systems/Customers/Data/CustomerFlowConfig.asset");
        var arr = Y("Systems/Customers/Data/CustomerArrivalConfig.asset");
        var mac = Y("Systems/Machines/Data/MachineConfig.asset");
        var lau = Y("Systems/Laundering/Data/LaunderingConfig.asset");
        var che = Y("Systems/Tables/Data/CheatingConfig.asset");
        var sus = Y("Systems/Suspicion/Data/SuspicionConfig.asset");
        var gang = Y("Systems/Gang/Data/GangConfig.asset");
        var bas = Y("Systems/Baskets/Data/BasketConfig.asset");
        var t3 = Y("Systems/Upgrades/Data/Upgrade_Table3.asset");
        var cc = Y("Systems/Upgrades/Data/Upgrade_Cctv.asset");
        var day3 = File.ReadAllText(Root + "Systems/DayCycle/Data/Day3.asset");
        var day5 = File.ReadAllText(Root + "Systems/DayCycle/Data/Day5.asset");
        // arrivals
        var arrText = File.ReadAllText(Root + "Systems/Customers/Data/CustomerArrivalConfig.asset");
        var laundry = new List<int>(); var regs = new List<int>(); var pers = new List<int>();
        foreach (var block in arrText.Split("- DayNumber:").Skip(1))
        {
            int Get(string guid) { var m = Regex.Match(block, guid + @", type: 2}\s*\n\s*Count: (\d+)"); return m.Success ? int.Parse(m.Groups[1].Value) : 0; }
            laundry.Add(Get("8fd918cfbea3b004a8264425e5b1d9bc")); regs.Add(Get("d253e5edfc2e22142bfe662f0bdac0c8")); pers.Add(Get("3627dc9b2d6a6044dbf112483f08f82f"));
        }
        var scaleText = File.ReadAllText(Root + "Systems/Roles/Data/PlayerScalingConfig.asset");
        float[] Col(string n) => Regex.Matches(scaleText, n + @": ([\d.]+)").Select(m => float.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture)).ToArray();
        int[] copsPerLevel = new[]{0,1,2,3,3};
        if (sus.TryGetValue("_copsPerLevel", out var hex)) { copsPerLevel = Enumerable.Range(0, hex.Length/8).Select(i => BitConverter.ToInt32(Convert.FromHexString(hex.Substring(i*8,8)),0)).ToArray(); }
        return new BalanceParams {
            StartingCleanMoney = I(eco,"_startingCleanMoney"), LaundryFee = I(eco,"_laundryFee"),
            TableIncomePerSeatPer10s = I(eco,"_tableIncomePerSeatPer10s"), AttendedTableBonus = F(eco,"_attendedTableBonus"),
            CaughtCheaterBounty = I(eco,"_caughtCheaterBounty"), UncaughtCheaterPenalty = I(eco,"_uncaughtCheaterPenalty"),
            DrinkPrice = I(bar,"_drinkPrice"), DrinkMoodGain = F(bar,"_drinkMoodGain"), DrinkPlayTimeBonus = F(bar,"_drinkPlayTimeBonus"),
            MaxEffectiveDrinks = I(bar,"_maxEffectiveDrinks"), TipMin = I(bar,"_tipMin"), TipMax = I(bar,"_tipMax"), TipMoodThreshold = F(bar,"_tipMoodThreshold"), BarWaitIncome = I(bar,"_barWaitIncome",2), BarWaitSeconds = F(bar,"_barWaitSeconds",10f),
            StartingTables = I(tab,"_startingTables"), MaxTables = I(tab,"_maxTables"), SeatsPerTable = I(tab,"_seatsPerTable"), PayoutIntervalSeconds = F(tab,"_payoutIntervalSeconds"),
            RegularBaseMood = F(reg,"_baseMood"), RegularPlayMin = F(reg,"_serviceSecondsMin"), RegularPlayMax = F(reg,"_serviceSecondsMax"), WaitMoodLossPer10s = F(reg,"_waitMoodLossPer10s"),
            CopBaseMood = F(cop,"_baseMood"), CopWaitMoodLossPer10s = F(cop,"_waitMoodLossPer10s"), PersistentInsistChance = F(per,"_insistChance"),
            SelfServeDelaySeconds = F(flow,"_selfServeDelaySeconds"),
            LaundryPerDay = laundry.ToArray(), RegularsPerDay = regs.ToArray(), PersistentPerDay = pers.ToArray(),
            FirstArrivalSeconds = F(arr,"_firstArrivalSeconds"), LastArrivalFraction = F(arr,"_lastArrivalFraction"), OpenSeconds = float.Parse(Regex.Match(day3, @"_openDurationSeconds: ([\d.]+)").Groups[1].Value, CultureInfo.InvariantCulture),
            // CustomerFlowConfig._copArrivalWindow asset'te yoksa sınıftaki varsayılan (0.15, 0.7).
            CopWindowStart = 0.15f, CopWindowEnd = 0.7f,
            MachineCount = I(mac,"_machineCount"), BrokenOnFirstDay = I(mac,"_brokenOnFirstDay"), WashCycleSeconds = F(mac,"_washCycleSeconds"), BreakChancePerCycle = F(mac,"_breakChancePerCycle"), RepairSeconds = F(mac,"_repairSeconds"),
            MaxLoadAmount = I(lau,"_maxLoadAmount"), SafeConcurrentLoads = I(lau,"_safeConcurrentLoads"), StandInSlowdown = F(lau,"_standInSlowdown"), AutoLaunderShare = F(lau,"_autoLaunderShare"), CashOutCommission = I(lau,"_cashOutCommission"), CashOutTicketSeconds = F(lau,"_cashOutTicketSeconds"),
            FirstRandomCheatDay = I(che,"_firstRandomDay"), RandomCheatChance = F(che,"_randomChance"), EmptySpotterChanceMultiplier = F(che,"_emptySpotterChanceMultiplier"), ScriptedCheaterDay = 2,
            SuspicionRevealDay = I(sus,"_revealDay"), MajorBrawl = F(sus,"_majorBrawl"), CopLedIntoCasino = F(sus,"_copLedIntoCasino"), CopThrownOut = F(sus,"_copThrownOut"), LaunderingNearCop = F(sus,"_launderingNearCop"),
            LaunderingOverThreshold = F(sus,"_launderingOverThreshold"), UnauthorizedCasinoEntry = F(sus,"_unauthorizedCasinoEntry"), ThrownOut = F(sus,"_thrownOut"), FalseCheatAccusation = F(sus,"_falseCheatAccusation"),
            NightlyDecay = F(sus,"_nightlyDecay"), CopServedAsCustomer = F(sus,"_copServedAsCustomer"), LaundryCustomerServed = F(sus,"_laundryCustomerServed"), LaundryCustomerDailyCap = F(sus,"_laundryCustomerDailyCap"),
            WatchedFrom = F(sus,"_watchedFrom"), TailedFrom = F(sus,"_tailedFrom"), HotFrom = F(sus,"_hotFrom"),
            CopFirstDay = I(sus,"_revealDay"), CopsPerLevel = copsPerLevel, CopPasswordChanceWhenHot = F(sus,"_copPasswordChanceWhenHot", 0.5f),
            BribeBase = I(sus,"_bribeBase", 250), BribePerExcess = I(sus,"_bribePerExcess", 5), BribeEndsBelow = F(sus,"_bribeEndsBelow", 80),
            GangDay = I(gang,"_day"), GangArrivalSeconds = float.Parse(Regex.Match(day3, @"_timeSeconds: ([\d.]+)").Groups[1].Value, CultureInfo.InvariantCulture), Harac = I(gang,"_harac"), FightLossTake = I(gang,"_fightLossTake"),
            BasketDay = 5, BasketArrivalSeconds = float.Parse(Regex.Match(day5, @"_timeSeconds: ([\d.]+)").Groups[1].Value, CultureInfo.InvariantCulture),
            BasketLaundryChance = F(bas,"_earlyLaundryChance"), BasketMoneyMin = I(bas,"_moneyMin"), BasketMoneyMax = I(bas,"_moneyMax"), BasketLaundryFee = I(bas,"_laundryFee"), ExtraBasketChance = F(bas,"_extraBasketChance"), ExtraBasketDelaySeconds = F(bas,"_extraBasketDelaySeconds"),
            Table3Price = I(t3,"_price"), Table3UnlockAfterDay = I(t3,"_unlockAfterDay"), CctvPrice = I(cc,"_price"), CctvUnlockAfterDay = I(cc,"_unlockAfterDay"),
            FlowByPlayers = Col("CustomerFlow"), IncidentByPlayers = Col("IncidentFrequency"), ExtortionByPlayers = Col("ExtortionBase"),
        };
    }

    static void Detail(BalanceParams p)
    {
        foreach (var sc in new[]{ new SimScenario{Players=5,Style=PlayStyle.Good()}, new SimScenario{Players=5,Style=PlayStyle.Bad(),Gang=GangChoice.Fight}, new SimScenario{Players=1,Style=PlayStyle.Good()}, new SimScenario{Players=3,Style=PlayStyle.Average()} })
        {
            Console.WriteLine(sc.Label);
            var acc = new double[5,12]; int N=200;
            for (int i=0;i<N;i++){ var r = DemoSimulator.Run(p, sc, 1+i*7919); foreach(var d in r.Days){ var k=d.Day-1; var v=new double[]{d.TableIncome,d.Drinks,d.Tips,d.CashOut,d.Bounty,d.LaundryIncome,d.BasketMoney,d.UncaughtPenalty,d.GangTaken,d.RepairBill,d.LaunderLoss,d.RegularsServed}; for(int j=0;j<12;j++) acc[k,j]+=v[j]/N; } }
            Console.WriteLine("day table drinks tips cash bounty laundry basket | uncaught gang repair launderLoss | regulars");
            for(int k=0;k<5;k++){ Console.Write(k+1); for(int j=0;j<12;j++) Console.Write("\t"+acc[k,j].ToString("0")); Console.WriteLine(); }
        }
    }

    static void Main(string[] args)
    {
        var p = Load();
        foreach (var a in args.Where(x => x.Contains("=")))
        {
            var kv = a.Split('='); var f = typeof(BalanceParams).GetField(kv[0]);
            if (f.FieldType == typeof(int)) f.SetValue(p, int.Parse(kv[1])); else if (f.FieldType == typeof(float)) f.SetValue(p, float.Parse(kv[1], CultureInfo.InvariantCulture));
            else if (f.FieldType == typeof(int[])) f.SetValue(p, kv[1].Split(',').Select(int.Parse).ToArray());
            else if (f.FieldType == typeof(float[])) f.SetValue(p, kv[1].Split(",").Select(x => float.Parse(x, CultureInfo.InvariantCulture)).ToArray());
        }
        args = args.Where(x => !x.Contains("=")).ToArray();
        if (args.Length > 1 && args[1] == "detail") { Detail(p); return; }
        if (args.Length > 1 && args[1] == "check") {
            int R = 100;
            foreach (var (pl, g) in new[]{(1,GangChoice.Pay),(2,GangChoice.Pay),(3,GangChoice.Pay),(4,GangChoice.Pay),(5,GangChoice.Pay),(2,GangChoice.Fight),(3,GangChoice.Fight),(4,GangChoice.Fight),(5,GangChoice.Fight)})
            { var s = BalanceReport.Summarize(p, new SimScenario{Players=pl,Style=PlayStyle.Good(),Gang=g}, R); Console.WriteLine($"good {s.Scenario.Label} cctv4 {s.CctvDay4Rate} {(s.CctvDay4Rate>=0.8f?"OK":"FAIL")}"); }
            foreach (var sc in BalanceReport.StandardScenarios()) { var s = BalanceReport.Summarize(p, sc, R); if (s.RaidRate > 0.05f) Console.WriteLine("RAID FAIL " + sc.Label); }
            float D4(SimScenario sc){ float t=0; for(int i=0;i<R;i++){ var r=DemoSimulator.Run(p,sc,1+i*7919); t+= r.Days.Count>=4? r.Days[3].CleanBeforeUpgrades:0;} return t/R; }
            for (int pl=1;pl<=5;pl++){ var g=D4(new SimScenario{Players=pl,Style=PlayStyle.Good()}); var b=D4(new SimScenario{Players=pl,Style=PlayStyle.Bad(),Gang=GangChoice.Fight}); Console.WriteLine($"{pl}p good {g:0} bad {b:0} ratio {b/g:0.00} {(b<=g*0.8f?"OK":"FAIL")}"); }
            for (int pl=1;pl<=3;pl++){ var s = BalanceReport.Summarize(p, new SimScenario{Players=pl,Style=PlayStyle.Bad(),Gang=GangChoice.Fight}, R); Console.WriteLine($"bad {pl}p cctv4 {s.CctvDay4Rate} {(s.CctvDay4Rate<=0.75f?"OK":"FAIL")}"); }
            return; }
        if (args.Length > 1 && args[1] == "pct") {
            foreach (var sc in BalanceReport.StandardScenarios()) {
                var v = Enumerable.Range(0, int.Parse(args[0])).Select(i => DemoSimulator.Run(p, sc, 1 + i * 7919)).Where(r => r.Days.Count >= 4).Select(r => r.Days[3].CleanBeforeUpgrades).OrderBy(x => x).ToList();
                int P(double q) => v[(int)Math.Min(v.Count - 1, q * v.Count)];
                Console.WriteLine($"{sc.Label,-32} day4 clean p10 {P(0.1),5} p50 {P(0.5),5} p90 {P(0.9),5}");
            }
            return; }
        if (args.Length > 1 && args[1] == "compact") {
            var all = BalanceReport.StandardScenarios().Select(s => BalanceReport.Summarize(p, s, int.Parse(args[0]))).ToList();
            foreach (var g in all.GroupBy(x => x.Scenario.Style.Name + " " + x.Scenario.Gang))
                Console.WriteLine(g.Key.PadRight(12) + string.Join("  ", g.Select(x => $"{x.Scenario.Players}{(x.Scenario.Players==1? x.Scenario.SoloRole.ToString().Substring(0,1):" ")}: cctv4 {x.CctvDay4Rate*100,3:0}% any {x.CctvAnyRate*100,3:0}% raid {x.RaidRate*100,2:0}% end {x.Total[4],5:0} min {x.MinTotalEnd,5:0}")));
            return; }
        var runs = args.Length > 0 ? int.Parse(args[0]) : 300;
        var sums = BalanceReport.StandardScenarios().Select(s => BalanceReport.Summarize(p, s, runs)).ToList();
        Console.WriteLine(BalanceReport.ToMarkdown(sums));
        // detail
        foreach (var s in sums.Where(x => x.Scenario.Players==5 || x.Scenario.Players==1))
        {
            Console.WriteLine($"{s.Scenario.Label}: income/day " + string.Join(", ", s.Income.Select(v=>v.ToString("0"))) + " | penalty " + string.Join(", ", s.Penalty.Select(v=>v.ToString("0"))) + " | lost " + string.Join(", ", s.Lost.Select(v=>v.ToString("0.0"))) + " | susp " + string.Join(", ", s.Suspicion.Select(v=>v.ToString("0"))));
        }
    }
}
