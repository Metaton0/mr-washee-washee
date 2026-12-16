using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Machines.Tests
{
    public class MachineConfigTests
    {
        private const string AssetPath = "Assets/_Project/Systems/Machines/Data/MachineConfig.asset";

        [Test]
        public void Defaults_MatchDocs()
        {
            var config = ScriptableObject.CreateInstance<MachineConfig>();
            try
            {
                var rules = config.CreateRules(null);

                Assert.AreEqual(3, rules.MachineCount);
                Assert.AreEqual(2, rules.BrokenOnFirstDay);
                Assert.AreEqual(60f, rules.WashCycleSeconds);
                Assert.AreEqual(0.08f, rules.BreakChancePerCycle, 0.0001f);
                Assert.AreEqual(8f, rules.RepairSeconds);
            }
            finally
            {
                Object.DestroyImmediate(config);
            }
        }

        [Test]
        public void Asset_Exists()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<MachineConfig>(AssetPath), AssetPath);
        }
    }
}
