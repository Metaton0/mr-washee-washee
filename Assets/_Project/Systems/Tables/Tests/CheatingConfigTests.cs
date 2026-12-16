using System.Linq;
using MrWashee.Economy;
using NUnit.Framework;
using UnityEditor;

namespace MrWashee.Tables.Tests
{
    public class CheatingConfigTests
    {
        private const string ConfigPath = "Assets/_Project/Systems/Tables/Data/CheatingConfig.asset";
        private const string EconomyPath = "Assets/_Project/Systems/Economy/Data/EconomyConfig.asset";

        [Test]
        public void Asset_HasFiveMethods_DocsValues()
        {
            var config = AssetDatabase.LoadAssetAtPath<CheatingConfig>(ConfigPath);
            var economy = AssetDatabase.LoadAssetAtPath<EconomyConfig>(EconomyPath);
            Assert.IsNotNull(config);
            Assert.IsNotNull(economy);

            var rules = config.CreateRules(economy);

            CollectionAssert.AreEquivalent(
                new[] { "sleeve_card", "marked_cards", "partner_signal", "chip_theft", "under_table_phone" },
                rules.MethodPool.Select(m => m.Id));
            Assert.AreEqual(1, rules.MethodPool.Count(m => m.Partnered));
            Assert.AreEqual(3, rules.MethodsPerRun);
            Assert.AreEqual(3, rules.FirstRandomDay);
            Assert.AreEqual(0.1f, rules.RandomChance, 1e-5f);
            Assert.AreEqual(8f, rules.SignIntervalMin);
            Assert.AreEqual(15f, rules.SignIntervalMax);
            Assert.AreEqual(1.5f, rules.SignDuration);
            Assert.AreEqual(4f, rules.CatchWindowSeconds);
            Assert.AreEqual(6f, rules.SightRange);
            Assert.AreEqual(economy.CaughtCheaterBounty, rules.CaughtBounty);
            Assert.AreEqual(economy.UncaughtCheaterPenalty, rules.UncaughtPenalty);
            Assert.AreEqual(150, rules.UncaughtPenalty);
            Assert.AreEqual("cheater_arrives", rules.ScriptedEventId);
        }

        [Test]
        public void MethodIds_AreStableLowercase()
        {
            var config = AssetDatabase.LoadAssetAtPath<CheatingConfig>(ConfigPath);
            foreach (var definition in config.MethodPool)
            {
                Assert.IsNotNull(definition);
                Assert.AreEqual(definition.Id.ToLowerInvariant(), definition.Id);
                Assert.IsFalse(definition.Id.Contains(" "));
            }
        }
    }
}
