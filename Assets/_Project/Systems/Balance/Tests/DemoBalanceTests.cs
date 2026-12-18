using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Balance.Tests
{
    /// <summary>
    /// Demo dengesinin hedefleri (docs/10-denge.md#simülasyon). Simülasyon gerçek config asset'lerindeki sayılarla
    /// 5 günü oynatır. Bir sayı değişip hedef bozulursa burası kırmızı olur: sayıyı düzelt ya da hedefi
    /// docs/10'da bilerek değiştir.
    /// </summary>
    public class DemoBalanceTests
    {
        private const int Runs = 100;
        private BalanceParams _p;

        [OneTimeSetUp]
        public void Load() => _p = BalanceParamsLoader.Load();

        [Test]
        public void Params_AreLoadedFromTheConfigAssets()
        {
            Assert.Greater(_p.StartingCleanMoney, 0);
            Assert.Greater(_p.CctvPrice, 0);
            Assert.AreEqual(5, _p.FlowByPlayers.Length);
            Assert.GreaterOrEqual(_p.RegularsPerDay.Length, _p.DemoDays);
            Assert.AreEqual(5, _p.CopsPerLevel.Length);
        }

        [Test]
        public void SameSeed_GivesTheSameRun()
        {
            var scenario = new SimScenario { Players = 3, Style = PlayStyle.Average(), Gang = GangChoice.Fight };
            var a = DemoSimulator.Run(_p, scenario, 123);
            var b = DemoSimulator.Run(_p, scenario, 123);
            CollectionAssert.AreEqual(a.Days.Select(d => d.Total), b.Days.Select(d => d.Total));
            CollectionAssert.AreEqual(a.Days.Select(d => d.SuspicionEnd), b.Days.Select(d => d.SuspicionEnd));
        }

        [TestCase(1, GangChoice.Pay)]
        [TestCase(2, GangChoice.Pay)]
        [TestCase(3, GangChoice.Pay)]
        [TestCase(4, GangChoice.Pay)]
        [TestCase(5, GangChoice.Pay)]
        [TestCase(2, GangChoice.Fight)]
        [TestCase(3, GangChoice.Fight)]
        [TestCase(4, GangChoice.Fight)]
        [TestCase(5, GangChoice.Fight)]
        public void GoodTeam_CanBuyCctv_AtTheEndOfDay4(int players, GangChoice gang)
        {
            var s = BalanceReport.Summarize(_p, new SimScenario { Players = players, Style = PlayStyle.Good(), Gang = gang }, Runs);
            Assert.GreaterOrEqual(s.CctvDay4Rate, 0.8f, $"{s.Scenario.Label}: 4. gün sonu CCTV alınabilme oranı");
        }

        [Test]
        public void NoStyle_GetsRaidedInTheDemo()
        {
            var failures = new List<string>();
            foreach (var scenario in BalanceReport.StandardScenarios())
            {
                var s = BalanceReport.Summarize(_p, scenario, Runs);
                if (s.RaidRate > 0.05f)
                {
                    failures.Add($"{scenario.Label}: baskın %{s.RaidRate * 100f:0}");
                }
            }

            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        public void BadTeam_EndsDay4_ClearlyBehindAGoodTeam(int players)
        {
            var good = Day4Clean(new SimScenario { Players = players, Style = PlayStyle.Good(), Gang = GangChoice.Pay });
            var bad = Day4Clean(new SimScenario { Players = players, Style = PlayStyle.Bad(), Gang = GangChoice.Fight });
            Assert.LessOrEqual(bad, good * 0.8f, $"{players} oyuncu: kötü oyun {bad:0}, iyi oyun {good:0}");
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void SmallBadTeam_OftenCannotAffordCctvOnDay4(int players)
        {
            var s = BalanceReport.Summarize(_p, new SimScenario { Players = players, Style = PlayStyle.Bad(), Gang = GangChoice.Fight }, Runs);
            Assert.LessOrEqual(s.CctvDay4Rate, 0.75f, $"{s.Scenario.Label}: 4. gün sonu CCTV alınabilme oranı");
        }

        [Test, Explicit("Denge tablosunu Console'a yazar (docs/10'a kopyalamak için).")]
        public void PrintReport()
        {
            var summaries = BalanceReport.StandardScenarios().Select(s => BalanceReport.Summarize(_p, s, 200)).ToList();
            Debug.Log(BalanceReport.ToMarkdown(summaries));
        }

        private float Day4Clean(SimScenario scenario)
        {
            var total = 0f;
            for (var i = 0; i < Runs; i++)
            {
                var run = DemoSimulator.Run(_p, scenario, 1 + i * 7919);
                total += run.Days.Count >= 4 ? run.Days[3].CleanBeforeUpgrades : 0;
            }

            return total / Runs;
        }
    }
}
