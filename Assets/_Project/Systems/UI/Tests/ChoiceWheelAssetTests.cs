using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Localization;

namespace MrWashee.UI.Tests
{
    /// <summary>Çarkın asset bağlantıları: HUD ayarı çarkı, çark malzemelerini ve yazı tipini bulur.</summary>
    public sealed class ChoiceWheelAssetTests
    {
        [Test]
        public void HudConfig_HasAWheel_WithEveryPart()
        {
            var hud = AssetDatabase.LoadAssetAtPath<HudConfig>("Assets/_Project/Systems/UI/Data/HudConfig.asset");
            Assert.IsNotNull(hud.Wheel);
            foreach (var material in new[] { hud.Wheel.Red, hud.Wheel.Black, hud.Wheel.Wood, hud.Wheel.Dark, hud.Wheel.Gold, hud.Wheel.Ball })
            {
                Assert.IsNotNull(material);
                Assert.AreEqual("Universal Render Pipeline/Lit", material.shader.name, material.name);
            }

            Assert.IsNotNull(hud.Wheel.Font);
        }

        [TestCase("bar.moment.wants")]
        [TestCase("bar.moment.serve")]
        [TestCase("tables.moment.catch")]
        public void Moments_AreTranslated(string key)
        {
            foreach (var table in LocalizationEditorSettings.GetStringTableCollection(LocTables.UI).StringTables)
            {
                Assert.IsNotEmpty(table.GetEntry(key)?.Value, table.LocaleIdentifier.Code);
            }
        }
    }
}
