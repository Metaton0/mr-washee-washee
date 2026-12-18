using NUnit.Framework;
using UnityEditor;

namespace MrWashee.Bar.Tests
{
    public sealed class BarConfigTests
    {
        private const string AssetPath = "Assets/_Project/Systems/Bar/Data/BarConfig.asset";

        [Test]
        public void Asset_Exists_AndMatchesDocs()
        {
            var config = AssetDatabase.LoadAssetAtPath<BarConfig>(AssetPath);
            Assert.IsNotNull(config, AssetPath);

            var rules = config.CreateRules();
            Assert.AreEqual(15, rules.DrinkPrice);
            Assert.AreEqual(30f, rules.DrinkMoodGain);
            Assert.AreEqual(0.3f, rules.DrinkPlayTimeBonus, 0.0001f);
            Assert.AreEqual(2, rules.MaxEffectiveDrinks);
            Assert.AreEqual(10, rules.TipMin);
            Assert.AreEqual(25, rules.TipMax);
            Assert.AreEqual(70f, rules.TipMoodThreshold);
            Assert.AreEqual(4, rules.SeatsPerTable);
        }
    }
}
