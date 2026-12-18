using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace MrWashee.Balance
{
    /// <summary>Bir senaryonun çok tohumlu özeti.</summary>
    public sealed class ScenarioSummary
    {
        public SimScenario Scenario;
        public int Runs;

        /// <summary>Baskınla biten koşuların payı (0-1).</summary>
        public float RaidRate;

        /// <summary>4. gün sonu temiz para CCTV'ye yeten koşuların payı.</summary>
        public float CctvDay4Rate;

        /// <summary>Demo içinde (5. gün sonuna kadar) CCTV alınabilen koşuların payı.</summary>
        public float CctvAnyRate;

        public float Table3Rate;
        public float BribeRate;

        /// <summary>[gün-1] ortalamaları.</summary>
        public float[] Total;
        public float[] Clean;
        public float[] Income;
        public float[] Suspicion;
        public float[] Penalty;
        public float[] Lost;
        public float MinTotalEnd;
        public float PeakSuspicion;
    }

    public static class BalanceReport
    {
        public static ScenarioSummary Summarize(BalanceParams p, SimScenario scenario, int runs, int seed = 1)
        {
            var days = p.DemoDays;
            var s = new ScenarioSummary
            {
                Scenario = scenario,
                Runs = runs,
                Total = new float[days],
                Clean = new float[days],
                Income = new float[days],
                Suspicion = new float[days],
                Penalty = new float[days],
                Lost = new float[days],
                MinTotalEnd = float.MaxValue,
            };
            var counts = new int[days];
            var raids = 0;
            var cctv4 = 0;
            var cctvAny = 0;
            var table3 = 0;
            var bribes = 0;
            for (var i = 0; i < runs; i++)
            {
                var r = DemoSimulator.Run(p, scenario, seed + i * 7919);
                if (r.Raided)
                {
                    raids++;
                }

                if (r.BoughtTable3)
                {
                    table3++;
                }

                if (r.BribeDays > 0)
                {
                    bribes++;
                }

                var any = false;
                foreach (var d in r.Days)
                {
                    var k = d.Day - 1;
                    counts[k]++;
                    s.Total[k] += d.Total;
                    s.Clean[k] += d.CleanEnd;
                    s.Income[k] += d.Income;
                    s.Suspicion[k] += d.SuspicionEnd + d.ExcessEnd;
                    s.Penalty[k] += d.UncaughtPenalty + d.GangTaken + d.RepairBill + d.BribePaid;
                    s.Lost[k] += d.CustomersLost;
                    s.PeakSuspicion = Math.Max(s.PeakSuspicion, d.SuspicionPeak);
                    if (d.Day == p.CctvUnlockAfterDay && d.CctvAffordable)
                    {
                        cctv4++;
                    }

                    any |= d.CctvAffordable;
                }

                if (any)
                {
                    cctvAny++;
                }

                var last = r.Last;
                if (last != null && !r.Raided)
                {
                    s.MinTotalEnd = Math.Min(s.MinTotalEnd, last.Total);
                }
            }

            for (var k = 0; k < days; k++)
            {
                var n = Math.Max(1, counts[k]);
                s.Total[k] /= n;
                s.Clean[k] /= n;
                s.Income[k] /= n;
                s.Suspicion[k] /= n;
                s.Penalty[k] /= n;
                s.Lost[k] /= n;
            }

            s.RaidRate = raids / (float)runs;
            s.CctvDay4Rate = cctv4 / (float)runs;
            s.CctvAnyRate = cctvAny / (float)runs;
            s.Table3Rate = table3 / (float)runs;
            s.BribeRate = bribes / (float)runs;
            if (s.MinTotalEnd == float.MaxValue)
            {
                s.MinTotalEnd = 0f;
            }

            return s;
        }

        /// <summary>Standart senaryo tablosu: 1-5 oyuncu × iyi/orta/kötü × öde/dövüş.</summary>
        public static List<SimScenario> StandardScenarios()
        {
            var list = new List<SimScenario>();
            var styles = new[] { PlayStyle.Good(), PlayStyle.Average(), PlayStyle.Bad() };
            foreach (var style in styles)
            {
                foreach (GangChoice gang in Enum.GetValues(typeof(GangChoice)))
                {
                    for (var players = 1; players <= 5; players++)
                    {
                        list.Add(new SimScenario { Players = players, Style = style, Gang = gang });
                    }

                    list.Add(new SimScenario { Players = 1, Style = style, Gang = gang, SoloRole = SimRole.Bartender });
                }
            }

            return list;
        }

        public static string ToMarkdown(IEnumerable<ScenarioSummary> summaries)
        {
            var ci = CultureInfo.InvariantCulture;
            var sb = new StringBuilder();
            sb.AppendLine("| Senaryo | Baskın | CCTV 4. gün | 3. masa | Rüşvet | 1. gün | 2. gün | 3. gün | 4. gün | 5. gün | En düşük kasa | Şüphe (5. gün / tepe) |");
            sb.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|");
            foreach (var s in summaries)
            {
                sb.Append("| ").Append(s.Scenario.Label);
                sb.Append(" | ").Append(Pct(s.RaidRate));
                sb.Append(" | ").Append(Pct(s.CctvDay4Rate));
                sb.Append(" | ").Append(Pct(s.Table3Rate));
                sb.Append(" | ").Append(Pct(s.BribeRate));
                for (var k = 0; k < s.Total.Length; k++)
                {
                    sb.Append(" | ").Append(s.Total[k].ToString("0", ci)).Append(" (").Append(s.Clean[k].ToString("0", ci)).Append(')');
                }

                sb.Append(" | ").Append(s.MinTotalEnd.ToString("0", ci));
                sb.Append(" | ").Append(s.Suspicion[s.Suspicion.Length - 1].ToString("0", ci)).Append(" / ").Append(s.PeakSuspicion.ToString("0", ci));
                sb.AppendLine(" |");
            }

            return sb.ToString();
        }

        private static string Pct(float v) => (v * 100f).ToString("0", CultureInfo.InvariantCulture) + "%";
    }
}
