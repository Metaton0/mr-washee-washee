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

        [Test]
        public void DeskPrefab_IsWired()
        {
            var desk = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Systems/Entry/Prefabs/EntryDesk.prefab");
            Assert.IsNotNull(desk, "EntryDesk.prefab yok.");
            Assert.IsNotNull(desk.GetComponent<FishNet.Object.NetworkObject>());
            var controller = desk.GetComponent<EntryController>();
            Assert.IsNotNull(controller);
            var so = new SerializedObject(controller);
            Assert.IsNotNull(so.FindProperty("_config").objectReferenceValue, "EntryConfig atanmamış.");
            Assert.IsNotNull(so.FindProperty("_speech").objectReferenceValue, "Balon atanmamış.");
            Assert.IsNotNull(so.FindProperty("_note").objectReferenceValue, "Şifre kağıdı atanmamış.");

            var buttons = desk.GetComponentsInChildren<RouteButton>();
            CollectionAssert.AreEquivalent(
                new[] { CustomerDestination.Machine, CustomerDestination.Casino, CustomerDestination.Outside },
                buttons.Select(b => (CustomerDestination)new SerializedObject(b).FindProperty("_destination").intValue).ToArray());
            foreach (var button in buttons)
            {
                Assert.IsNotNull(button.GetComponent<FishNet.Object.NetworkObject>(), button.name);
                Assert.IsNotNull(button.GetComponent<UnityEngine.Collider>(), button.name);
                Assert.AreSame(controller, new SerializedObject(button).FindProperty("_controller").objectReferenceValue, button.name);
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
