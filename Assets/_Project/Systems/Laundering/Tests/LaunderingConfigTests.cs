using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Laundering.Tests
{
    public class LaunderingConfigTests
    {
        private const string AssetPath = "Assets/_Project/Systems/Laundering/Data/LaunderingConfig.asset";

        [Test]
        public void Asset_Exists_AndMatchesDocs()
        {
            var config = AssetDatabase.LoadAssetAtPath<LaunderingConfig>(AssetPath);
            Assert.IsNotNull(config, AssetPath);

            var rules = config.CreateRules();
            Assert.AreEqual(150, rules.MaxLoadAmount);
            Assert.AreEqual(2, rules.SafeConcurrentLoads);
            Assert.AreEqual(1.5f, rules.StandInSlowdown, 0.0001f);
            Assert.AreEqual(0.85f, rules.AutoLaunderShare, 0.0001f);
        }

        [Test]
        public void Defaults_MatchTheAsset()
        {
            var config = ScriptableObject.CreateInstance<LaunderingConfig>();
            try
            {
                var rules = config.CreateRules();
                Assert.AreEqual(150, rules.MaxLoadAmount);
                Assert.AreEqual(10, rules.CashOutCommission);
                Assert.AreEqual(30f, rules.CashOutTicketSeconds);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }
    }
}
