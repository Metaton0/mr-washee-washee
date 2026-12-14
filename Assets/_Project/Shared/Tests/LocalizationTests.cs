using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public class LocalizationTests
    {
        private sealed class FakeStore : ILanguageStore
        {
            public string Saved;
            public string Load() => Saved;
            public void Save(string code) => Saved = code;
        }

        private sealed class FakeProvider : ITextProvider
        {
            public readonly Dictionary<string, string> Texts = new Dictionary<string, string>();
            public string Get(string table, string key) =>
                Texts.TryGetValue(table + "/" + key, out var text) ? text : null;
        }

        private CultureInfo _previous;

        [SetUp]
        public void SetUp()
        {
            _previous = CultureInfo.CurrentCulture;
            Loc.Provider = null;
        }

        [TearDown]
        public void TearDown()
        {
            CultureInfo.CurrentCulture = _previous;
            Loc.Provider = null;
        }

        [TestCase("turkish", LanguageCodes.Turkish)]
        [TestCase("english", LanguageCodes.English)]
        [TestCase("german", LanguageCodes.English)]
        [TestCase("", LanguageCodes.English)]
        [TestCase(null, LanguageCodes.English)]
        public void ResolveDefault_FollowsSteamLanguage(string steam, string expected)
        {
            Assert.AreEqual(expected, LanguageResolver.ResolveDefault(steam));
        }

        [Test]
        public void ResolveDefault_IsCaseInsensitiveOnTurkishCulture()
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            Assert.AreEqual(LanguageCodes.Turkish, LanguageResolver.ResolveDefault("TURKISH"));
            Assert.AreEqual(LanguageCodes.English, LanguageResolver.ResolveDefault("ENGLISH"));
        }

        [Test]
        public void Resolve_PrefersSavedChoiceOverSteam()
        {
            var store = new FakeStore { Saved = LanguageCodes.English };

            Assert.AreEqual(LanguageCodes.English, LanguageResolver.Resolve(store, "turkish"));
        }

        [Test]
        public void Resolve_IgnoresUnknownSavedCode()
        {
            var store = new FakeStore { Saved = "xx" };

            Assert.AreEqual(LanguageCodes.Turkish, LanguageResolver.Resolve(store, "turkish"));
        }

        [Test]
        public void Resolve_WithoutSavedChoice_UsesSteam()
        {
            Assert.AreEqual(LanguageCodes.Turkish, LanguageResolver.Resolve(new FakeStore(), "turkish"));
        }

        [Test]
        public void SetLanguage_PersistsValidCodeOnly()
        {
            var store = new FakeStore();

            Assert.IsTrue(LanguageResolver.TrySet(store, LanguageCodes.Turkish));
            Assert.AreEqual(LanguageCodes.Turkish, store.Saved);
            Assert.IsFalse(LanguageResolver.TrySet(store, "xx"));
            Assert.AreEqual(LanguageCodes.Turkish, store.Saved);
        }

        [TestCase("entry.password.prompt", true)]
        [TestCase("ledger.day_end.title", true)]
        [TestCase("Entry.Password.Prompt", false)]
        [TestCase("entry.password", false)]
        [TestCase("entry..prompt", false)]
        [TestCase("entry.password.prompt.extra", false)]
        [TestCase("", false)]
        [TestCase(null, false)]
        public void TextKey_IsValid_FollowsSystemPlaceMeaningFormat(string key, bool expected)
        {
            Assert.AreEqual(expected, TextKey.IsValid(key));
        }

        [Test]
        public void UpperAndLowerInvariant_AreStableOnTurkishCulture()
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            Assert.AreEqual("I", "i".ToUpperInvariant());
            Assert.AreEqual("i", "I".ToLowerInvariant());
            Assert.AreEqual("TITLE", "title".ToUpperInvariant());
        }

        [Test]
        public void TextKey_Normalize_IsCultureIndependent()
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            Assert.AreEqual("ui.title.main", TextKey.Normalize(" UI.TITLE.MAIN "));
        }

        [Test]
        public void TextKey_Equals_ComparesOrdinal_OnTurkishCulture()
        {
            CultureInfo.CurrentCulture = new CultureInfo("tr-TR");

            Assert.IsTrue(TextKey.Equals("ui.title.id", "ui.title.id"));
            Assert.IsFalse(TextKey.Equals("ui.title.id", "ui.title.İd"));
            Assert.IsFalse(TextKey.Equals("ui.title.ı", "ui.title.i"));
        }

        [Test]
        public void Get_ReturnsProviderText()
        {
            var provider = new FakeProvider();
            provider.Texts["UI/menu.title.main"] = "Çamaşırhane";
            Loc.Provider = provider;

            Assert.AreEqual("Çamaşırhane", Loc.Get("UI", "menu.title.main"));
        }

        [Test]
        public void Get_WhenTextMissing_ReturnsKeyNotEmpty()
        {
            Loc.Provider = new FakeProvider();

            Assert.AreEqual("menu.title.main", Loc.Get("UI", "menu.title.main"));
        }

        [Test]
        public void Get_WithoutProvider_ReturnsKey()
        {
            Assert.AreEqual("menu.title.main", Loc.Get("UI", "menu.title.main"));
        }

        [Test]
        public void Tables_ListsTheSixTablesFromTheDesign()
        {
            CollectionAssert.AreEquivalent(
                new[] { "UI", "Dialogue", "Customers", "OldMan", "Ledger", "Tutorial" },
                LocTables.All);
        }
    }
}
