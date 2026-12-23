using NUnit.Framework;
using UnityEditor;
using UnityEngine.Localization.Tables;

namespace MrWashee.Gang.Tests
{
    public sealed class GangAssetsTests
    {
        private const string ConfigPath = "Assets/_Project/Systems/Gang/Data/GangConfig.asset";
        private const string TablesFolder = "Assets/_Project/Shared/Localization/Data/Tables/";

        [Test]
        public void Config_MatchesDocs10()
        {
            var config = AssetDatabase.LoadAssetAtPath<GangConfig>(ConfigPath);
            Assert.IsNotNull(config);
            Assert.IsNotNull(config.PlayerScaling, "PlayerScalingConfig bağlı olmalı.");

            var s = config.Settings;
            Assert.AreEqual(3, s.Day);
            Assert.AreEqual("gang_arrives", s.ArrivalEventId);
            Assert.AreEqual(800, s.Harac);
            Assert.AreEqual(1200, s.FightLossTake);
            Assert.AreEqual(30f, s.DecisionSeconds);
            Assert.AreEqual(90f, s.FightTimeLimitSeconds);
            Assert.AreEqual(3f, s.PlayerDownSeconds);

            var five = config.ScaleFor(5);
            Assert.AreEqual(3, five.Members);
            Assert.AreEqual(800, five.Scale(s.Harac));
            Assert.AreEqual(1, config.ScaleFor(1).Members);
        }

        [Test]
        public void Config_MachineIsWithinArmsReach()
        {
            var config = AssetDatabase.LoadAssetAtPath<GangConfig>(ConfigPath);
            Assert.That(config.MachineStand - config.MachineFront.x, Is.InRange(0.4f, 0.6f), "kol tam uzanır, çeteci makineye girmez");
            var beside = new UnityEngine.Vector2(config.MachineStand, config.MachineSide).magnitude;
            Assert.Greater(config.KnockRange, beside, "önü doluysa yanından da vurur");
        }

        [TestCase("Dialogue", GangController.LineDemand)]
        [TestCase("Dialogue", GangController.LineFight)]
        [TestCase("Dialogue", GangController.LinePaid)]
        [TestCase("Dialogue", GangController.LineTook)]
        [TestCase("Dialogue", GangController.LineBeaten)]
        [TestCase("UI", "gang.prompt.pay")]
        [TestCase("UI", "gang.prompt.refuse")]
        public void Text_ExistsInBothLanguages(string table, string key)
        {
            foreach (var lang in new[] { "tr", "en" })
            {
                var t = AssetDatabase.LoadAssetAtPath<StringTable>(TablesFolder + table + "_" + lang + ".asset");
                Assert.IsNotNull(t, table + "_" + lang);
                Assert.IsFalse(string.IsNullOrEmpty(t.GetEntry(key)?.Value), $"{lang}: '{key}' yok.");
            }
        }
    }
}
