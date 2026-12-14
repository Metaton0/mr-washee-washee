using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Economy.Tests
{
    public class EconomyConfigTests
    {
        private EconomyConfig _config;

        [SetUp]
        public void SetUp() => _config = ScriptableObject.CreateInstance<EconomyConfig>();

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_config);

        [Test]
        public void Defaults_MatchTheBalanceDocument()
        {
            // docs/10-denge.md#para (öneri değerleri)
            Assert.AreEqual(1500, _config.StartingCleanMoney);
            Assert.AreEqual(20, _config.LaundryFee);
            Assert.AreEqual(5, _config.TableIncomePerSeatPer10s);
            Assert.AreEqual(0.5f, _config.AttendedTableBonus);
            Assert.AreEqual(15, _config.DrinkPrice);
            Assert.AreEqual(10, _config.TipMin);
            Assert.AreEqual(25, _config.TipMax);
            Assert.AreEqual(70, _config.TipMoodThreshold);
            Assert.AreEqual(50, _config.CaughtCheaterBounty);
            Assert.AreEqual(150, _config.UncaughtCheaterPenalty);
        }

        [Test]
        public void CreateTreasury_UsesTheStartingMoney()
        {
            var treasury = _config.CreateTreasury(new MrWashee.Shared.EventBus(), isAuthority: true);

            Assert.AreEqual(_config.StartingCleanMoney, treasury.CleanBalance);
            Assert.AreEqual(0, treasury.DirtyBalance);
        }

        [Test]
        public void Categories_AreStableLowercaseIds()
        {
            foreach (var id in MoneyCategories.All)
            {
                Assert.IsFalse(string.IsNullOrEmpty(id));
                Assert.AreEqual(id.ToLowerInvariant(), id);
                Assert.IsFalse(id.Contains(" "));
            }

            CollectionAssert.AllItemsAreUnique(MoneyCategories.All);
        }
    }
}
