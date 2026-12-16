using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Localization.Tables;

namespace MrWashee.Entry.Tests
{
    public sealed class EntryAssetsTests
    {
        private const string ConfigPath = "Assets/_Project/Systems/Entry/Data/EntryConfig.asset";
        private const string TablesFolder = "Assets/_Project/Shared/Localization/Data/Tables/";

        private static EntryConfig Config() => AssetDatabase.LoadAssetAtPath<EntryConfig>(ConfigPath);

        private static StringTable Table(string name) => AssetDatabase.LoadAssetAtPath<StringTable>(TablesFolder + name + ".asset");

        [Test]
        public void Config_Exists_WithPasswordsAndBothDemoTypes()
        {
            var config = Config();
            Assert.IsNotNull(config);

            var spec = config.CreateSpec();
            Assert.Greater(spec.PasswordWordKeys.Count, 1, "Her oyunda farklı şifre çıkabilmeli.");
            Assert.AreEqual(WordSource.None, spec.LinesFor("laundry")?.Words, "Çamaşır müşterisi şifre söylemez.");
            Assert.AreEqual(WordSource.Password, spec.LinesFor("regular")?.Words, "Eski müşteri şifreyi söyler (docs/11).");
        }

        [Test]
        public void Config_PasswordIsRabbitCapable()
        {
            // docs/04 örneği: "tavşan".
            CollectionAssert.Contains(Config().PasswordWordKeys.ToList(), "entry.word.rabbit");
        }

        [Test]
        public void EveryKey_HasValidFormat_AndExistsInBothLanguages()
        {
            var spec = Config().CreateSpec();
            var keys = new List<string>();
            keys.AddRange(spec.PasswordWordKeys);
            keys.AddRange(spec.DecoyWordKeys);
            keys.AddRange(spec.LineSets.SelectMany(s => s.LineKeys));

            Check(keys, "Customers");
            Check(new[] { EntryText.NoteKey, "entry.prompt.machine", "entry.prompt.casino", "entry.prompt.refuse" }, "UI");
        }

        [Test]
        public void LinesWithWord_HavePlaceholder()
        {
            var tr = Table("Customers_tr");
            var en = Table("Customers_en");
            foreach (var set in Config().CreateSpec().LineSets.Where(s => s.Words != WordSource.None))
            {
                foreach (var key in set.LineKeys)
                {
                    StringAssert.Contains("{0}", tr.GetEntry(key).Value, $"tr: '{key}'");
                    StringAssert.Contains("{0}", en.GetEntry(key).Value, $"en: '{key}'");
                }
            }
        }

        private static void Check(IEnumerable<string> keys, string table)
        {
            var tr = Table(table + "_tr");
            var en = Table(table + "_en");
            Assert.IsNotNull(tr);
            Assert.IsNotNull(en);
            foreach (var key in keys)
            {
                Assert.IsTrue(TextKey.IsValid(key), $"Anahtar biçimi: '{key}'");
                Assert.IsFalse(string.IsNullOrEmpty(tr.GetEntry(key)?.Value), $"tr: '{key}' yok.");
                Assert.IsFalse(string.IsNullOrEmpty(en.GetEntry(key)?.Value), $"en: '{key}' yok.");
            }
        }
    }
}
