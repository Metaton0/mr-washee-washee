using System;
using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace MrWashee.Economy.Tests
{
    public class TreasurySaveableTests
    {
        private const int Start = 1500;

        private EventBus _bus;
        private List<MoneyChanged> _changes;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _changes = new List<MoneyChanged>();
            _bus.Subscribe<MoneyChanged>(_changes.Add);
        }

        private Treasury Host(int start = Start) => new Treasury(start, _bus, isAuthority: true);

        [Test]
        public void SaveKey_IsEconomy()
        {
            Assert.AreEqual("economy", new TreasurySaveable(Host()).SaveKey);
        }

        [Test]
        public void Capture_WritesCleanAndDirtyBalances()
        {
            // Arrange
            var treasury = Host();
            treasury.Earn(MoneyKind.Dirty, 220, MoneyCategories.TableIncome);
            treasury.TrySpendClean(150, MoneyCategories.Upgrade);

            // Act
            var token = JToken.FromObject(new TreasurySaveable(treasury).Capture());

            // Assert
            Assert.AreEqual(1350, (int)token["clean"]);
            Assert.AreEqual(220, (int)token["dirty"]);
        }

        [Test]
        public void Capture_DoesNotWriteTheLedger()
        {
            // docs/19: gün içi anlık durum kaydedilmez; kalemler gün sonu hesabı içindir.
            var treasury = Host();
            treasury.Earn(MoneyKind.Dirty, 30, MoneyCategories.TableIncome);

            var token = (JObject)JToken.FromObject(new TreasurySaveable(treasury).Capture());

            CollectionAssert.AreEquivalent(new[] { "clean", "dirty" }, token.Properties().Select(p => p.Name));
        }

        [Test]
        public void CaptureThenRestore_IntoNewTreasury_RestoresBalances()
        {
            var saved = Host();
            saved.Earn(MoneyKind.Dirty, 75, MoneyCategories.Drink);
            var token = JToken.FromObject(new TreasurySaveable(saved).Capture());
            var loaded = Host();

            new TreasurySaveable(loaded).Restore(token);

            Assert.AreEqual(saved.CleanBalance, loaded.CleanBalance);
            Assert.AreEqual(75, loaded.DirtyBalance);
        }

        [Test]
        public void Restore_ClearsTheLedgerAndPublishesTheDifference()
        {
            var treasury = Host();
            treasury.Earn(MoneyKind.Dirty, 10, MoneyCategories.TableIncome);
            _changes.Clear();

            new TreasurySaveable(treasury).Restore(JObject.Parse("{\"clean\": 900, \"dirty\": 40}"));

            Assert.AreEqual(0, treasury.GetLedger().Count);
            Assert.AreEqual(2, _changes.Count);
            Assert.IsTrue(_changes.All(c => c.Category == MoneyCategories.SaveLoad));
            Assert.AreEqual(30, _changes.Single(c => c.Kind == MoneyKind.Dirty).Delta);
            Assert.AreEqual(-600, _changes.Single(c => c.Kind == MoneyKind.Clean).Delta);
        }

        [Test]
        public void Restore_RaisesSnapshotForClients()
        {
            var treasury = Host();
            TreasurySnapshot snapshot = null;
            treasury.SnapshotReady += s => snapshot = s;

            new TreasurySaveable(treasury).Restore(JObject.Parse("{\"clean\": 900, \"dirty\": 40}"));

            Assert.IsNotNull(snapshot);
            Assert.AreEqual(900, snapshot.CleanBalance);
            Assert.AreEqual(40, snapshot.DirtyBalance);
        }

        [Test]
        public void Restore_WithMissingField_UsesZero()
        {
            var treasury = Host();

            new TreasurySaveable(treasury).Restore(JObject.Parse("{\"clean\": 500}"));

            Assert.AreEqual(500, treasury.CleanBalance);
            Assert.AreEqual(0, treasury.DirtyBalance);
        }

        [Test]
        public void Restore_WithUnknownField_IgnoresIt()
        {
            var treasury = Host();

            new TreasurySaveable(treasury).Restore(JObject.Parse("{\"clean\": 5, \"dirty\": 6, \"futureField\": 1}"));

            Assert.AreEqual(5, treasury.CleanBalance);
            Assert.AreEqual(6, treasury.DirtyBalance);
        }

        [Test]
        public void Restore_WithNull_KeepsTheStartingMoney()
        {
            // Kayıtta economy yoksa (ör. sistem sonradan eklendi) yeni oyun gibi başlangıç sermayesi kalır.
            var treasury = Host();

            new TreasurySaveable(treasury).Restore(null);

            Assert.AreEqual(Start, treasury.CleanBalance);
            Assert.AreEqual(0, _changes.Count);
        }

        [Test]
        public void Restore_WithNegativeValues_ClampsToZero()
        {
            // Borç yok (docs/10); bozuk/elle düzenlenmiş kayıt negatif bakiye getiremez.
            var treasury = Host();

            new TreasurySaveable(treasury).Restore(JObject.Parse("{\"clean\": -50, \"dirty\": -1}"));

            Assert.AreEqual(0, treasury.CleanBalance);
            Assert.AreEqual(0, treasury.DirtyBalance);
        }

        [Test]
        public void Restore_WithWrongTypes_UsesZero()
        {
            var treasury = Host();

            new TreasurySaveable(treasury).Restore(JObject.Parse("{\"clean\": \"çok\", \"dirty\": 12.5}"));

            Assert.AreEqual(0, treasury.CleanBalance);
            Assert.AreEqual(0, treasury.DirtyBalance);
        }

        [Test]
        public void Restore_OnClientTreasury_Throws()
        {
            var client = new Treasury(Start, _bus, isAuthority: false);

            Assert.Throws<InvalidOperationException>(() =>
                new TreasurySaveable(client).Restore(JObject.Parse("{\"clean\": 1, \"dirty\": 1}")));
        }

        [Test]
        public void New_WithNullTreasury_Throws()
        {
            Assert.Throws<ArgumentNullException>(() => new TreasurySaveable(null));
        }
    }
}
