using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;

namespace MrWashee.UI.Tests
{
    /// <summary>Nişangâhın altındaki ipucu: hangi durumda ne yazar (#178).</summary>
    public sealed class HudPromptTests
    {
        private static readonly Dictionary<string, string> Table = new Dictionary<string, string>
        {
            ["day"] = "E \u00B7 Günü başlat", ["cabinet"] = "Dolabı çevir", ["approve"] = "Arkadaşın bitirmek istiyor\nE \u00B7 Onayla",
            [HudPrompt.GrabKey] = "Tut", [HudPrompt.DropKey] = "Bırak", [HudPrompt.ThrowKey] = "Fırlat", [HudPrompt.SwingKey] = "Vur",
            [HudPrompt.CarryKey] = "Taşı", [HudPrompt.PutDownKey] = "İçkiyi bırak", [HudPrompt.HoldFormatKey] = "{0} basılı tut", ["open"] = "E \u00B7 Paketi aç",
            ["sack"] = "Makineye at", ["launder.info"] = "Önce kasadan çuval al"
        };

        [TestCase(false, false, false, false, HudSituation.None)]
        [TestCase(false, false, false, true, HudSituation.Interact)]
        [TestCase(false, false, true, true, HudSituation.Grab)]
        [TestCase(true, false, true, true, HudSituation.Holding)]
        [TestCase(true, true, false, false, HudSituation.HoldingMelee)]
        public void Situation_FollowsTheGamesKeyPriority(bool holding, bool melee, bool grab, bool focus, HudSituation expected) =>
            Assert.AreEqual(expected, HudPrompt.Situation(holding, melee, grab, focus));

        [TestCase(false, true, true, false, false, HudSituation.UseOrCarry)]
        [TestCase(true, true, true, false, false, HudSituation.Holding)]
        [TestCase(false, false, false, true, false, HudSituation.PutDown)]
        [TestCase(false, true, false, true, false, HudSituation.Interact)]
        [TestCase(false, true, false, false, true, HudSituation.Choosing)]
        public void Situation_PackageDrinkAndChoices(bool holding, bool focus, bool carryByHold, bool putDown, bool choosing, HudSituation expected) =>
            Assert.AreEqual(expected, HudPrompt.Situation(holding, false, false, focus, carryByHold, putDown, choosing));

        [Test]
        public void Package_ShowsBothWaysToPress()
        {
            var prompt = Fill(HudSituation.UseOrCarry, "open");

            CollectionAssert.AreEqual(new[] { "E", "E basılı tut" }, prompt.Hints.Select(h => h.Key));
            CollectionAssert.AreEqual(new[] { "Paketi aç", "Taşı" }, prompt.Hints.Select(h => h.Text));
        }

        [TestCase("day", "", "Günü başlat")]
        [TestCase("cabinet", "", "Dolabı çevir")]
        [TestCase("approve", "Arkadaşın bitirmek istiyor", "Onayla")]
        public void Interact_ShowsKeyOnce_AndNoteAbove(string key, string note, string action)
        {
            var prompt = Fill(HudSituation.Interact, key);

            Assert.AreEqual(note, prompt.Note);
            Assert.AreEqual("E", prompt.Hints.Single().Key);
            Assert.AreEqual(action, prompt.Hints.Single().Text);
        }

        [Test]
        public void HeldItem_CanSayWhatDropDoes()
        {
            CollectionAssert.AreEqual(new[] { "Makineye at", "Fırlat" }, Fill(HudSituation.Holding, "sack").Hints.Select(h => h.Text));
        }

        [Test]
        public void Info_ShowsTextWithoutAKey()
        {
            var prompt = Fill(HudSituation.Interact, "launder.info");

            Assert.AreEqual("Önce kasadan çuval al", prompt.Note);
            Assert.IsEmpty(prompt.Hints);
        }

        [TestCase(HudSituation.Holding, "Fırlat")]
        [TestCase(HudSituation.HoldingMelee, "Vur")]
        public void Holding_ShowsDropAndLeftClick(HudSituation situation, string second)
        {
            var prompt = Fill(situation, null);

            CollectionAssert.AreEqual(new[] { "Bırak", second }, prompt.Hints.Select(h => h.Text));
            CollectionAssert.AreEqual(new[] { "E", "Sol tık" }, prompt.Hints.Select(h => h.Key));
        }

        [Test]
        public void Fill_Again_ForgetsTheOldHint()
        {
            var prompt = Fill(HudSituation.Interact, "approve");
            prompt.Fill(HudSituation.Grab, null, "E", "Sol tık", k => Table[k]);

            Assert.IsEmpty(prompt.Note);
            Assert.AreEqual("Tut", prompt.Hints.Single().Text);
        }

        private static HudPrompt Fill(HudSituation situation, string key)
        {
            var prompt = new HudPrompt();
            prompt.Fill(situation, key, "E", "Sol tık", k => Table[k]);
            return prompt;
        }
    }
}
