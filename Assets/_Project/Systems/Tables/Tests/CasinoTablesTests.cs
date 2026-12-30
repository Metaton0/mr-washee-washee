using System;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Tables.Tests
{
    public class CasinoTablesTests
    {
        private const int Start = 1500;
        private const int Income = 5;
        private const float Interval = 10f;
        private const float Bonus = 0.5f;

        private EventBus _bus;
        private Treasury _treasury;
        private CasinoTables _tables;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(Start, _bus, isAuthority: true);
        }

        [TearDown]
        public void TearDown() => _tables?.Dispose();

        private static TableRules Rules(int starting = 2) => new TableRules(starting, 3, 4, Interval, Income, Bonus);

        private CasinoTables Host(int starting = 2) => _tables = new CasinoTables(Rules(starting), _bus, _treasury, isAuthority: true);

        private void Seat(int customerId) =>
            _bus.Publish(new CustomerRouted(customerId, "regular", CustomerDestination.Casino, selfService: false));

        private void Leave(int customerId) =>
            _bus.Publish(new CustomerLeft(customerId, "regular", CustomerLeaveReason.Served, 50f));

        [Test]
        public void Glutton_BringsOnlyAShareOfTheTableIncome()
        {
            var shares = new System.Collections.Generic.Dictionary<string, float> { { "glutton", 0.2f } };
            _tables = new CasinoTables(new TableRules(2, 3, 4, Interval, Income, Bonus, shares), _bus, _treasury, isAuthority: true);
            Seat(1);
            var alone = _tables.GetIncomePerInterval(0);

            _bus.Publish(new CustomerRouted(2, "glutton", CustomerDestination.Casino, selfService: false));

            Assert.AreEqual(Income, alone);
            Assert.AreEqual(Income + 1, _tables.GetIncomePerInterval(0), "Koltuk dolu ama oyun payı beşte bir.");
        }

        [Test]
        public void CasinoCustomer_SitsAtFirstFreeSeat()
        {
            var tables = Host();

            for (var i = 0; i < 5; i++)
            {
                Seat(i);
            }

            Assert.AreEqual(4, tables.GetSeatedCount(0));
            Assert.AreEqual(1, tables.GetSeatedCount(1));
        }

        [Test]
        public void SlotIndex_FromCustomers_IsUsedWhenFree()
        {
            var tables = Host();
            var seated = new System.Collections.Generic.List<(int id, string type, int table)>();
            tables.CustomerSeated += (id, type, table) => seated.Add((id, type, table));

            _bus.Publish(new CustomerRouted(7, "regular", CustomerDestination.Casino, false, slotIndex: 5));

            Assert.AreEqual(0, tables.GetSeatedCount(0));
            Assert.AreEqual(1, tables.GetSeatedCount(1));
            Assert.IsTrue(tables.TryGetTable(7, out var table));
            Assert.AreEqual(1, table);
            Assert.AreEqual((7, "regular", 1), seated[0]);
            Assert.AreEqual(7, tables.GetSeatedCustomers(1)[0].customerId);
        }

        [Test]
        public void SlotIndex_TakenOrClosed_FallsBackToFirstFree()
        {
            var tables = Host();
            _bus.Publish(new CustomerRouted(1, "regular", CustomerDestination.Casino, false, slotIndex: 0));

            _bus.Publish(new CustomerRouted(2, "regular", CustomerDestination.Casino, false, slotIndex: 0));
            _bus.Publish(new CustomerRouted(3, "regular", CustomerDestination.Casino, false, slotIndex: 10)); // 3. masa kapalı

            Assert.AreEqual(3, tables.GetSeatedCount(0));
        }

        [Test]
        public void Leaving_RaisesUnseated()
        {
            var tables = Host();
            var unseated = new System.Collections.Generic.List<(int id, int table)>();
            tables.CustomerUnseated += (id, table) => unseated.Add((id, table));
            Seat(1);

            Leave(1);

            Assert.AreEqual((1, 0), unseated[0]);
            Assert.IsFalse(tables.TryGetTable(1, out _));
        }

        [Test]
        public void MachineCustomer_DoesNotSit()
        {
            var tables = Host();

            _bus.Publish(new CustomerRouted(1, "laundry", CustomerDestination.Machine, selfService: false));

            Assert.AreEqual(0, tables.GetSeatedCount(0));
        }

        [Test]
        public void LeavingCustomer_FreesSeat()
        {
            var tables = Host();
            Seat(1);
            Seat(2);

            Leave(1);

            Assert.AreEqual(1, tables.GetSeatedCount(0));
        }

        [Test]
        public void SeatedTable_PaysDirtyMoneyEachInterval()
        {
            var tables = Host();
            Seat(1);
            Seat(2);

            tables.Tick(Interval - 0.1f);
            Assert.AreEqual(0, _treasury.DirtyBalance, "Aralık dolmadan gelir yok.");

            tables.Tick(0.1f);
            Assert.AreEqual(2 * Income, _treasury.DirtyBalance);
            Assert.AreEqual(Start, _treasury.CleanBalance);
        }

        [Test]
        public void Income_IsRecordedAsTableIncome()
        {
            var tables = Host();
            Seat(1);

            tables.Tick(Interval);

            var ledger = _treasury.GetLedger();
            Assert.AreEqual(1, ledger.Count);
            Assert.AreEqual(MoneyCategories.TableIncome, ledger[0].Category);
            Assert.AreEqual(MoneyKind.Dirty, ledger[0].Kind);
        }

        [Test]
        public void EmptyTables_PayNothing()
        {
            var tables = Host();

            tables.Tick(Interval * 3);

            Assert.AreEqual(0, _treasury.DirtyBalance);
        }

        [Test]
        public void AttendedTable_PaysBonus_OnlyWhilePlayerIsThere()
        {
            var tables = Host();
            for (var i = 0; i < 4; i++)
            {
                Seat(i);
            }

            tables.SetAttended(0, true);
            tables.Tick(Interval);
            Assert.AreEqual(30, _treasury.DirtyBalance, "4 × 5 × 1,5");

            tables.SetAttended(0, false);
            tables.Tick(Interval);
            Assert.AreEqual(50, _treasury.DirtyBalance, "Oyuncu gidince bonus yok.");
        }

        [Test]
        public void AttendingEmptyTable_GivesNothing()
        {
            var tables = Host();
            tables.SetAttended(1, true);

            tables.Tick(Interval);

            Assert.AreEqual(0, _treasury.DirtyBalance);
        }

        [Test]
        public void LongTick_PaysEveryElapsedInterval()
        {
            var tables = Host();
            Seat(1);

            tables.Tick(Interval * 3.5f);

            Assert.AreEqual(3 * Income, _treasury.DirtyBalance);
        }

        [Test]
        public void AddTable_OpensSeatsUpToMax()
        {
            var tables = Host(starting: 2);

            Assert.IsTrue(tables.TryAddTable());
            Assert.AreEqual(3, tables.TableCount);
            Assert.IsFalse(tables.TryAddTable());

            for (var i = 0; i < 12; i++)
            {
                Seat(i);
            }

            Assert.AreEqual(4, tables.GetSeatedCount(2));
        }

        [Test]
        public void FullTables_DoNotSeatMore()
        {
            var tables = Host(starting: 1);

            for (var i = 0; i < 6; i++)
            {
                Seat(i);
            }

            Assert.AreEqual(4, tables.GetSeatedCount(0));
        }

        [Test]
        public void Client_CannotChangeTables()
        {
            _tables = new CasinoTables(Rules(), _bus, null, isAuthority: false);

            Seat(1);

            Assert.AreEqual(0, _tables.GetSeatedCount(0));
            Assert.Throws<InvalidOperationException>(() => _tables.Tick(Interval));
            Assert.Throws<InvalidOperationException>(() => _tables.SetAttended(0, true));
            Assert.Throws<InvalidOperationException>(() => _tables.TryAddTable());
        }

        [Test]
        public void Rules_RejectInvalidValues()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new TableRules(4, 3, 4, Interval, Income, Bonus));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TableRules(2, 3, 0, Interval, Income, Bonus));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TableRules(2, 3, 4, 0f, Income, Bonus));
        }

        [Test]
        public void Config_DefaultsUseEconomyNumbers()
        {
            var config = ScriptableObject.CreateInstance<TableConfig>();
            var economy = ScriptableObject.CreateInstance<EconomyConfig>();
            try
            {
                var rules = config.CreateRules(economy);

                Assert.AreEqual(2, rules.StartingTables);
                Assert.AreEqual(3, rules.MaxTables);
                Assert.AreEqual(4, rules.SeatsPerTable);
                Assert.AreEqual(10f, rules.PayoutIntervalSeconds);
                Assert.AreEqual(economy.TableIncomePerSeatPer10s, rules.IncomePerSeatPerInterval);
                Assert.AreEqual(economy.AttendedTableBonus, rules.AttendedBonus);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
                UnityEngine.Object.DestroyImmediate(economy);
            }
        }

        [Test]
        public void ConfigAsset_Exists()
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<TableConfig>("Assets/_Project/Systems/Tables/Data/TableConfig.asset"));
        }

        [Test]
        public void PlaceChanged_MovesTheCustomer_BarGuestPaysNothingAtTheTable()
        {
            var tables = Host();
            Seat(1);
            var moves = new System.Collections.Generic.List<string>();
            tables.CustomerSeated += (id, _, table) => moves.Add("+" + id + "@" + table);
            tables.CustomerUnseated += (id, table) => moves.Add("-" + id + "@" + table);

            _bus.Publish(new CustomerPlaceChanged(1, "regular", CasinoPlace.Table, 5));
            Assert.IsTrue(tables.TryGetTable(1, out var second));
            Assert.AreEqual(1, second);

            _bus.Publish(new CustomerPlaceChanged(1, "regular", CasinoPlace.Bar, CustomerRouted.NoSlot));
            Assert.IsFalse(tables.TryGetTable(1, out _));
            Assert.AreEqual(0, tables.GetIncomePerInterval(0) + tables.GetIncomePerInterval(1));
            CollectionAssert.AreEqual(new[] { "-1@0", "+1@1", "-1@1" }, moves);
        }

        [Test]
        public void CustomerWithoutASeat_IsNotSeated()
        {
            var tables = Host();
            _bus.Publish(new CustomerRouted(1, "regular", CustomerDestination.Casino, false));
            _bus.Publish(new CustomerPlaceChanged(1, "regular", CasinoPlace.Bar, CustomerRouted.NoSlot));
            Assert.AreEqual(0, tables.GetSeatedCount(0) + tables.GetSeatedCount(1), "Barda bekleyen koltuk doldurmaz.");
        }

        /// <summary>Depoda belli sayıda kullanım olan sahte stok.</summary>
        private sealed class FakeSupplies : ISupplies
        {
            public string Id;
            public int Left;

            public int Use(string supplyId, int amount)
            {
                var used = supplyId == Id ? Math.Min(Left, amount) : 0;
                Left -= used;
                return used;
            }
        }

        [Test]
        public void OrderedChips_AddIncomePerHand_AndWearOnlyWhilePlaying()
        {
            var supplies = new FakeSupplies { Id = SupplyIds.ChipSet, Left = 3 };
            _tables = new CasinoTables(new TableRules(2, 3, 4, Interval, Income, Bonus, null, chipSetBonus: 2), _bus, _treasury, isAuthority: true);
            _tables.UseSupplies(supplies);

            _tables.Tick(Interval);
            Assert.AreEqual(3, supplies.Left, "Boş masada çip eskimez.");

            Seat(1);
            Seat(2);
            _tables.Tick(Interval);
            Assert.AreEqual(2 * Income + 2 * 2, _treasury.DirtyBalance);

            _tables.Tick(Interval);
            Assert.AreEqual(4 * Income + 3 * 2, _treasury.DirtyBalance, "Son elde yalnızca kalan çip kadar.");
        }
    }
}
