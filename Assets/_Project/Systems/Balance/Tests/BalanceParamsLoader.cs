using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Balance.Tests
{
    /// <summary>
    /// <see cref="BalanceParams"/>'ı oyunun gerçek config asset'lerinden doldurur. Alanları adıyla okur
    /// (<see cref="SerializedObject"/>), böylece Balance hiçbir sisteme bağımlı olmaz. Bir alan adı değişirse
    /// test kırmızı olur: o zaman burayı güncelle.
    /// </summary>
    internal static class BalanceParamsLoader
    {
        private const string Root = "Assets/_Project/Systems/";

        public static BalanceParams Load()
        {
            var eco = Open("Economy/Data/EconomyConfig.asset");
            var bar = Open("Bar/Data/BarConfig.asset");
            var tab = Open("Tables/Data/TableConfig.asset");
            var reg = Open("Customers/Data/RegularCustomer.asset");
            var cop = Open("Customers/Data/CopCustomer.asset");
            var per = Open("Customers/Data/PersistentCustomer.asset");
            var flow = Open("Customers/Data/CustomerFlowConfig.asset");
            var arr = Open("Customers/Data/CustomerArrivalConfig.asset");
            var mac = Open("Machines/Data/MachineConfig.asset");
            var lau = Open("Laundering/Data/LaunderingConfig.asset");
            var che = Open("Tables/Data/CheatingConfig.asset");
            var sus = Open("Suspicion/Data/SuspicionConfig.asset");
            var gang = Open("Gang/Data/GangConfig.asset");
            var bas = Open("Baskets/Data/BasketConfig.asset");
            var t3 = Open("Upgrades/Data/Upgrade_Table3.asset");
            var cctv = Open("Upgrades/Data/Upgrade_Cctv.asset");
            var day3 = Open("DayCycle/Data/Day3.asset");
            var day5 = Open("DayCycle/Data/Day5.asset");
            var scaling = Open("Roles/Data/PlayerScalingConfig.asset");

            ReadArrivals(arr, out var laundry, out var regulars, out var persistent);
            ReadScaling(scaling, out var flowBy, out var incidentBy, out var extortionBy);
            var copWindow = Prop(flow, "_copArrivalWindow").vector2Value;

            return new BalanceParams
            {
                StartingCleanMoney = Int(eco, "_startingCleanMoney"),
                LaundryFee = Int(eco, "_laundryFee"),
                TableIncomePerSeatPer10s = Int(eco, "_tableIncomePerSeatPer10s"),
                AttendedTableBonus = Float(eco, "_attendedTableBonus"),
                CaughtCheaterBounty = Int(eco, "_caughtCheaterBounty"),
                UncaughtCheaterPenalty = Int(eco, "_uncaughtCheaterPenalty"),

                DrinkPrice = Int(bar, "_drinkPrice"),
                DrinkMoodGain = Float(bar, "_drinkMoodGain"),
                DrinkPlayTimeBonus = Float(bar, "_drinkPlayTimeBonus"),
                MaxEffectiveDrinks = Int(bar, "_maxEffectiveDrinks"),
                TipMin = Int(bar, "_tipMin"),
                TipMax = Int(bar, "_tipMax"),
                TipMoodThreshold = Float(bar, "_tipMoodThreshold"),
                BarWaitIncome = Int(bar, "_barWaitIncome"),
                BarWaitSeconds = Float(bar, "_barWaitSeconds"),

                StartingTables = Int(tab, "_startingTables"),
                MaxTables = Int(tab, "_maxTables"),
                SeatsPerTable = Int(tab, "_seatsPerTable"),
                PayoutIntervalSeconds = Float(tab, "_payoutIntervalSeconds"),

                RegularBaseMood = Float(reg, "_baseMood"),
                RegularPlayMin = Float(reg, "_serviceSecondsMin"),
                RegularPlayMax = Float(reg, "_serviceSecondsMax"),
                WaitMoodLossPer10s = Float(reg, "_waitMoodLossPer10s"),
                CopBaseMood = Float(cop, "_baseMood"),
                CopWaitMoodLossPer10s = Float(cop, "_waitMoodLossPer10s"),
                PersistentInsistChance = Float(per, "_insistChance"),
                SelfServeDelaySeconds = Float(flow, "_selfServeDelaySeconds"),

                LaundryPerDay = laundry,
                RegularsPerDay = regulars,
                PersistentPerDay = persistent,
                FirstArrivalSeconds = Float(arr, "_firstArrivalSeconds"),
                LastArrivalFraction = Float(arr, "_lastArrivalFraction"),
                OpenSeconds = Float(day3, "_openDurationSeconds"),
                CopWindowStart = copWindow.x,
                CopWindowEnd = copWindow.y,

                MachineCount = Int(mac, "_machineCount"),
                BrokenOnFirstDay = Int(mac, "_brokenOnFirstDay"),
                WashCycleSeconds = Float(mac, "_washCycleSeconds"),
                BreakChancePerCycle = Float(mac, "_breakChancePerCycle"),
                RepairSeconds = Float(mac, "_repairSeconds"),

                MaxLoadAmount = Int(lau, "_maxLoadAmount"),
                SafeConcurrentLoads = Int(lau, "_safeConcurrentLoads"),
                StandInSlowdown = Float(lau, "_standInSlowdown"),
                AutoLaunderShare = Float(lau, "_autoLaunderShare"),
                CashOutCommission = Int(lau, "_cashOutCommission"),
                CashOutTicketSeconds = Float(lau, "_cashOutTicketSeconds"),

                FirstRandomCheatDay = Int(che, "_firstRandomDay"),
                RandomCheatChance = Float(che, "_randomChance"),
                EmptySpotterChanceMultiplier = Float(che, "_emptySpotterChanceMultiplier"),
                // docs/05: ilk hileci 2. gün senaryolu gelir.
                ScriptedCheaterDay = 2,

                SuspicionRevealDay = Int(sus, "_revealDay"),
                MajorBrawl = Float(sus, "_majorBrawl"),
                CopLedIntoCasino = Float(sus, "_copLedIntoCasino"),
                CopThrownOut = Float(sus, "_copThrownOut"),
                LaunderingNearCop = Float(sus, "_launderingNearCop"),
                LaunderingOverThreshold = Float(sus, "_launderingOverThreshold"),
                UnauthorizedCasinoEntry = Float(sus, "_unauthorizedCasinoEntry"),
                ThrownOut = Float(sus, "_thrownOut"),
                FalseCheatAccusation = Float(sus, "_falseCheatAccusation"),
                NightlyDecay = Float(sus, "_nightlyDecay"),
                CopServedAsCustomer = Float(sus, "_copServedAsCustomer"),
                LaundryCustomerServed = Float(sus, "_laundryCustomerServed"),
                LaundryCustomerDailyCap = Float(sus, "_laundryCustomerDailyCap"),
                WatchedFrom = Float(sus, "_watchedFrom"),
                TailedFrom = Float(sus, "_tailedFrom"),
                HotFrom = Float(sus, "_hotFrom"),

                // Sivil polis ilk kez şüphe barının açıldığı gün gelir (docs/10).
                CopFirstDay = Int(sus, "_revealDay"),
                CopsPerLevel = CopsPerLevel(sus),
                CopPasswordChanceWhenHot = OptionalFloat(sus, "_copPasswordChanceWhenHot", PoliceFallback.PasswordChanceWhenHot),
                BribeBase = OptionalInt(sus, "_bribeBase", PoliceFallback.BribeBase),
                BribePerExcess = OptionalInt(sus, "_bribePerExcess", PoliceFallback.BribePerExcess),
                BribeEndsBelow = OptionalFloat(sus, "_bribeEndsBelow", PoliceFallback.BribeEndsBelow),

                GangDay = Int(gang, "_day"),
                GangArrivalSeconds = EventTime(day3, Str(gang, "_arrivalEventId")),
                Harac = Int(gang, "_harac"),
                FightLossTake = Int(gang, "_fightLossTake"),

                BasketDay = Int(day5, "_dayNumber"),
                BasketArrivalSeconds = EventTime(day5, "basket_carrier"),
                BasketLaundryChance = Float(bas, "_earlyLaundryChance"),
                BasketMoneyMin = Int(bas, "_moneyMin"),
                BasketMoneyMax = Int(bas, "_moneyMax"),
                BasketLaundryFee = Int(bas, "_laundryFee"),
                ExtraBasketChance = Float(bas, "_extraBasketChance"),
                ExtraBasketDelaySeconds = Float(bas, "_extraBasketDelaySeconds"),

                Table3Price = Int(t3, "_price"),
                Table3UnlockAfterDay = Int(t3, "_unlockAfterDay"),
                CctvPrice = Int(cctv, "_price"),
                CctvUnlockAfterDay = Int(cctv, "_unlockAfterDay"),

                FlowByPlayers = flowBy,
                IncidentByPlayers = incidentBy,
                ExtortionByPlayers = extortionBy,
            };
        }

        /// <summary>
        /// #19 (polis rüşveti) birleşene kadar SuspicionConfig'te polis/rüşvet alanları yok; o PR'daki değerler.
        /// Alanlar gelince asset'ten okunur, bunlar kullanılmaz.
        /// </summary>
        private static class PoliceFallback
        {
            public static readonly int[] CopsPerLevel = { 0, 1, 2, 3, 3 };
            public const float PasswordChanceWhenHot = 0.5f;
            public const int BribeBase = 250;
            public const int BribePerExcess = 5;
            public const float BribeEndsBelow = 80f;
        }

        private static SerializedObject Open(string relativePath)
        {
            var path = Root + relativePath;
            var asset = AssetDatabase.LoadMainAssetAtPath(path);
            Assert.IsNotNull(asset, "Denge simülasyonu için asset yok: " + path);
            return new SerializedObject(asset);
        }

        private static SerializedProperty Prop(SerializedObject so, string name)
        {
            var p = so.FindProperty(name);
            Assert.IsNotNull(p, $"{so.targetObject.name}: '{name}' alanı yok (adı değiştiyse BalanceParamsLoader'ı güncelle).");
            return p;
        }

        private static int Int(SerializedObject so, string name) => Prop(so, name).intValue;

        private static float Float(SerializedObject so, string name) => Prop(so, name).floatValue;

        private static string Str(SerializedObject so, string name) => Prop(so, name).stringValue;

        private static int OptionalInt(SerializedObject so, string name, int fallback)
        {
            var p = so.FindProperty(name);
            return p != null ? p.intValue : fallback;
        }

        private static float OptionalFloat(SerializedObject so, string name, float fallback)
        {
            var p = so.FindProperty(name);
            return p != null ? p.floatValue : fallback;
        }

        private static int[] CopsPerLevel(SerializedObject sus)
        {
            var p = sus.FindProperty("_copsPerLevel");
            if (p == null || !p.isArray || p.arraySize == 0)
            {
                return (int[])PoliceFallback.CopsPerLevel.Clone();
            }

            var values = new int[p.arraySize];
            for (var i = 0; i < values.Length; i++)
            {
                values[i] = p.GetArrayElementAtIndex(i).intValue;
            }

            return values;
        }

        private static float EventTime(SerializedObject day, string eventId)
        {
            var events = Prop(day, "_events");
            for (var i = 0; i < events.arraySize; i++)
            {
                var e = events.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("_eventId").stringValue == eventId)
                {
                    return e.FindPropertyRelative("_timeSeconds").floatValue;
                }
            }

            Assert.Fail($"{day.targetObject.name}: '{eventId}' olayı yok.");
            return 0f;
        }

        private static void ReadArrivals(SerializedObject arr, out int[] laundry, out int[] regulars, out int[] persistent)
        {
            var days = Prop(arr, "_days");
            var l = new List<int>();
            var r = new List<int>();
            var p = new List<int>();
            for (var i = 0; i < days.arraySize; i++)
            {
                var day = days.GetArrayElementAtIndex(i);
                Assert.AreEqual(i + 1, day.FindPropertyRelative("DayNumber").intValue, "Varış günleri 1'den sırayla olmalı.");
                var counts = day.FindPropertyRelative("Counts");
                int laundryCount = 0, regularCount = 0, persistentCount = 0;
                for (var j = 0; j < counts.arraySize; j++)
                {
                    var entry = counts.GetArrayElementAtIndex(j);
                    var type = entry.FindPropertyRelative("Type").objectReferenceValue;
                    var count = entry.FindPropertyRelative("Count").intValue;
                    if (type == null)
                    {
                        continue;
                    }

                    var id = new SerializedObject(type).FindProperty("_id").stringValue;
                    switch (id)
                    {
                        case "laundry":
                            laundryCount += count;
                            break;
                        case "regular":
                            regularCount += count;
                            break;
                        case "persistent":
                            persistentCount += count;
                            break;
                    }
                }

                l.Add(laundryCount);
                r.Add(regularCount);
                p.Add(persistentCount);
            }

            laundry = l.ToArray();
            regulars = r.ToArray();
            persistent = p.ToArray();
        }

        private static void ReadScaling(SerializedObject scaling, out float[] flow, out float[] incident, out float[] extortion)
        {
            var rows = Prop(scaling, "_byPlayerCount");
            flow = new float[rows.arraySize];
            incident = new float[rows.arraySize];
            extortion = new float[rows.arraySize];
            for (var i = 0; i < rows.arraySize; i++)
            {
                var row = rows.GetArrayElementAtIndex(i);
                flow[i] = row.FindPropertyRelative("CustomerFlow").floatValue;
                incident[i] = row.FindPropertyRelative("IncidentFrequency").floatValue;
                extortion[i] = row.FindPropertyRelative("ExtortionBase").floatValue;
            }
        }
    }
}
