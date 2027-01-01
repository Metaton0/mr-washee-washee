using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Bar.Tests
{
    public sealed class BarServiceTests
    {
        private static readonly PlayerId Bartender = new PlayerId(1);
        private static readonly PlayerId Cashier = new PlayerId(2);

        private EventBus _bus;
        private Treasury _treasury;
        private BarService _bar;
        private List<DrinkServed> _served;
        private List<TipLeft> _tips;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(0, _bus, isAuthority: true);
            _served = new List<DrinkServed>();
            _tips = new List<TipLeft>();
            _bus.Subscribe<DrinkServed>(_served.Add);
            _bus.Subscribe<TipLeft>(_tips.Add);
        }

        [TearDown]
        public void TearDown() => _bar?.Dispose();

        private static BarRules Rules() => new BarRules(drinkPrice: 15, drinkMoodGain: 30f, drinkPlayTimeBonus: 0.3f,
            maxEffectiveDrinks: 2, tipMin: 10, tipMax: 25, tipMoodThreshold: 70f, seatsPerTable: 4);

        private BarService Create(IRoleService roles) => _bar = new BarService(Rules(), _bus, _treasury, roles, new Random(3));

        private static FakeRoles WithBartender() => new FakeRoles().Set(Bartender, RoleId.Bartender).Set(Cashier, RoleId.Cashier);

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
        public void OrderedCrate_MakesDrinksPricier_UntilItRunsOut()
        {
            _bar = new BarService(new BarRules(15, 30f, 0.3f, 2, 10, 25, 70f, 4, crateDrinkBonus: 20), _bus, _treasury, WithBartender(), new Random(3));
            _bar.UseSupplies(new FakeSupplies { Id = SupplyIds.DrinksCrate, Left = 1 });
            Seat(9, 0);

            _bar.TakeDrink(Cashier);
            _bar.Serve(Cashier, 0);
            Assert.AreEqual(35, _treasury.DirtyBalance, "Kasadan: 15 + 20. Her rol yapabilir.");

            _bar.TakeDrink(Bartender);
            _bar.Serve(Bartender, 0);
            Assert.AreEqual(50, _treasury.DirtyBalance, "Kasa bitti: eski fiyat, servis sürer.");
        }

        private void Seat(int customerId, int slot) =>
            _bus.Publish(new CustomerRouted(customerId, "regular", CustomerDestination.Casino, false, slot));

        [Test]
        public void TwoCarriers_CanServeInReverseOrder()
        {
            Create(WithBartender());
            Seat(9, 0);
            Assert.IsTrue(_bar.TakeDrink(Bartender));
            Assert.IsTrue(_bar.TakeDrink(Cashier));
            var synced = new HashSet<int>();
            BarService.SyncCarriers(_bar, synced);
            CollectionAssert.AreEquivalent(new[] { Bartender.Value, Cashier.Value }, synced);
            Assert.AreEqual(9, _bar.Serve(Cashier, 0));
            BarService.SyncCarriers(_bar, synced);
            CollectionAssert.AreEqual(new[] { Bartender.Value }, synced);
            Assert.IsTrue(_bar.IsCarrying(Bartender));
            Assert.AreEqual(9, _bar.Serve(Bartender, 0));
        }

        [Test]
        public void PutDown_EmptiesTheHand_CostsNothing()
        {
            Create(WithBartender());
            var changes = 0;
            _bar.TakeDrink(Bartender);
            _bar.CarryingChanged += () => changes++;

            Assert.IsTrue(_bar.PutDown(Bartender));
            Assert.IsFalse(_bar.IsCarrying(Bartender));
            Assert.IsFalse(_bar.PutDown(Bartender), "Elinde içki yok.");
            Assert.AreEqual(1, changes);
            Assert.AreEqual(0, _treasury.DirtyBalance);
            Assert.IsTrue(_bar.TakeDrink(Bartender), "Yeniden alabilir.");
        }

        [Test]
        public void GuestWaitingAtTheBar_BuysHisOwnDrinks_LessThanATableSeat()
        {
            _bar = new BarService(new BarRules(15, 30f, 0.3f, 2, 10, 25, 70f, 4, null, barWaitIncome: 2, barWaitSeconds: 10f),
                _bus, _treasury, WithBartender(), new Random(3));
            _bus.Publish(new CustomerRouted(1, "regular", CustomerDestination.Casino, false));
            _bus.Publish(new CustomerPlaceChanged(1, "regular", CasinoPlace.Bar, CustomerRouted.NoSlot));
            _bus.Publish(new CustomerPlaceChanged(2, "regular", CasinoPlace.Bar, CustomerRouted.NoSlot));
            Assert.AreEqual(2, _bar.WaitingAtBar);

            _bar.Tick(9f);
            Assert.AreEqual(0, _treasury.DirtyBalance);
            _bar.Tick(1f);
            Assert.AreEqual(4, _treasury.DirtyBalance);

            _bus.Publish(new CustomerPlaceChanged(1, "regular", CasinoPlace.Table, 0));
            _bus.Publish(new CustomerLeft(2, "regular", CustomerLeaveReason.Impatient, 0f));
            Assert.AreEqual(0, _bar.WaitingAtBar);
            _bar.Tick(60f);
            Assert.AreEqual(4, _treasury.DirtyBalance);
            Assert.IsTrue(_bar.TakeDrink(Bartender));
            Assert.AreEqual(1, _bar.Serve(Bartender, 0), "Masaya geçince servis alır.");
        }

        [Test]
        public void PlayerLeft_ReleasesOnlyTheirDrinkAndNotifiesOnce()
        {
            Create(WithBartender());
            _bar.TakeDrink(Bartender);
            _bar.TakeDrink(Cashier);
            var changes = 0;
            _bar.CarryingChanged += () => changes++;
            _bus.Publish(new PlayerLeft(Bartender));
            _bus.Publish(new PlayerLeft(Bartender));
            Assert.AreEqual(1, changes);
            Assert.IsTrue(_bar.CanTakeDrink(Bartender));
            Assert.IsTrue(_bar.IsCarrying(Cashier));
        }

        [Test]
        public void Glutton_PaysHisOwnPrice_AndKeepsWantingMore()
        {
            var rules = new BarRules(15, 30f, 0.3f, 2, 10, 25, 70f, 4, new[] { new BarAppetite("glutton", 12, 15f, 0.05f, 10) });
            _bar = new BarService(rules, _bus, _treasury, WithBartender(), new Random(3));
            Seat(1, 0);
            _bus.Publish(new CustomerRouted(2, "glutton", CustomerDestination.Casino, false, 1));

            var toGlutton = 0;
            for (var i = 0; i < 12; i++)
            {
                Assert.IsTrue(_bar.TakeDrink(Bartender));
                toGlutton += _bar.Serve(Bartender, 0) == 2 ? 1 : 0;
            }

            Assert.AreEqual(10, toGlutton, "12 ikramın 10'u obura, 2'si sıradan müşteriye.");
            Assert.AreEqual(10 * 12 + 2 * 15, _treasury.DirtyBalance);
            Assert.AreEqual(15f, _served.FindLast(s => s.CustomerId == 2).MoodGain);
        }

        [Test]
        public void Bartender_TakesADrink_AndServesItAtATable()
        {
            Create(WithBartender());
            Seat(7, slot: 5); // 2. masa (1), 2. koltuk

            Assert.IsFalse(_bar.CanServe(Bartender, 1), "Elinde içki yok.");
            Assert.IsTrue(_bar.TakeDrink(Bartender));
            Assert.IsFalse(_bar.TakeDrink(Bartender), "Tek seferde bir içki.");
            Assert.IsFalse(_bar.CanServe(Bartender, 0), "İlk masada kimse yok.");

            Assert.AreEqual(7, _bar.Serve(Bartender, 1));

            Assert.IsFalse(_bar.IsCarrying(Bartender));
            Assert.AreEqual(15, _treasury.DirtyBalance);
            Assert.AreEqual(1, _served.Count);
            Assert.AreEqual(7, _served[0].CustomerId);
            Assert.AreEqual(30f, _served[0].MoodGain);
            Assert.AreEqual(0.3f, _served[0].PlayTimeBonus, 0.0001f);
        }

        [Test]
        public void AnyRole_ServesDrinks_NoRoleLock()
        {
            Create(WithBartender());
            Seat(7, 0);

            Assert.IsTrue(_bar.CanTakeDrink(Cashier), "Rol kilidi yok (docs/02): kasiyer de içki taşır.");
            Assert.IsTrue(_bar.TakeDrink(Cashier));
            Assert.AreEqual(7, _bar.Serve(Cashier, 0));
        }

        [Test]
        public void Serve_GoesToTheThirstiestCustomerAtTheTable()
        {
            Create(WithBartender());
            Seat(1, 0);
            Seat(2, 1);

            _bar.TakeDrink(Bartender);
            Assert.AreEqual(1, _bar.Serve(Bartender, 0));
            _bar.TakeDrink(Bartender);
            Assert.AreEqual(2, _bar.Serve(Bartender, 0));
            _bar.TakeDrink(Bartender);
            Assert.AreEqual(1, _bar.Serve(Bartender, 0));
        }

        [Test]
        public void ThirdDrink_IsSold_ButHasNoEffect()
        {
            Create(WithBartender());
            Seat(1, 0);

            for (var i = 0; i < 3; i++)
            {
                _bar.TakeDrink(Bartender);
                _bar.Serve(Bartender, 0);
            }

            Assert.AreEqual(45, _treasury.DirtyBalance);
            Assert.AreEqual(3, _served[2].DrinkNumber);
            Assert.AreEqual(0f, _served[2].MoodGain);
            Assert.AreEqual(0f, _served[2].PlayTimeBonus);
        }

        [Test]
        public void HappyLeaver_Tips_UnhappyDoesNot()
        {
            Create(WithBartender());
            Seat(1, 0);
            Seat(2, 1);

            _bus.Publish(new CustomerLeft(1, "regular", CustomerLeaveReason.Served, 80f));
            _bus.Publish(new CustomerLeft(2, "regular", CustomerLeaveReason.Served, 50f));

            Assert.AreEqual(1, _tips.Count);
            Assert.AreEqual(1, _tips[0].CustomerId);
            Assert.That(_tips[0].Amount, Is.InRange(10, 25));
            Assert.AreEqual(_tips[0].Amount, _treasury.DirtyBalance);
        }

        [Test]
        public void ThrownOutOrLaundryCustomer_DoesNotTip()
        {
            Create(WithBartender());
            Seat(1, 0);
            _bus.Publish(new CustomerLeft(1, "regular", CustomerLeaveReason.ThrownOut, 90f));
            _bus.Publish(new CustomerRouted(2, "laundry", CustomerDestination.Machine, false, 0));
            _bus.Publish(new CustomerLeft(2, "laundry", CustomerLeaveReason.Served, 90f));

            Assert.IsEmpty(_tips);
        }

        [Test]
        public void WithoutBartender_NoTips()
        {
            Create(new FakeRoles().Set(Cashier, RoleId.Cashier));
            Seat(1, 0);

            _bus.Publish(new CustomerLeft(1, "regular", CustomerLeaveReason.Served, 90f));

            Assert.IsEmpty(_tips);
        }

        [Test]
        public void LeftCustomer_CannotBeServed_AndDayEndDropsTheDrink()
        {
            Create(WithBartender());
            Seat(1, 0);
            _bar.TakeDrink(Bartender);
            _bus.Publish(new CustomerLeft(1, "regular", CustomerLeaveReason.Impatient, 0f));

            Assert.IsFalse(_bar.CanServe(Bartender, 0));

            _bus.Publish(new DayEnded(1));
            Assert.IsFalse(_bar.IsCarrying(Bartender));
        }

        [Test]
        public void Rules_RejectBadNumbers()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new BarRules(-1, 30f, 0.3f, 2, 10, 25, 70f, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BarRules(15, 30f, 0.3f, 2, 30, 25, 70f, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BarRules(15, 30f, 0.3f, 2, 10, 25, 170f, 4));
            Assert.Throws<ArgumentOutOfRangeException>(() => new BarRules(15, 30f, 0.3f, 2, 10, 25, 70f, 0));
        }

        // ---- İçki isteği ----

        private BarService CreateWishing(List<DrinkWished> wished, List<DrinkWishEnded> ended)
        {
            _bus.Subscribe<DrinkWished>(wished.Add);
            _bus.Subscribe<DrinkWishEnded>(ended.Add);
            return _bar = new BarService(new BarRules(15, 30f, 0.3f, 2, 10, 25, 70f, 4, wishSeconds: 20f, wishGapMin: 30f, wishGapMax: 30f, wishBonus: 15),
                _bus, _treasury, WithBartender(), new Random(3));
        }

        [Test]
        public void Wish_ServedInTime_PaysMore_AndGoesToTheOneWhoAsked()
        {
            var wished = new List<DrinkWished>();
            var ended = new List<DrinkWishEnded>();
            CreateWishing(wished, ended);
            _bar.Tick(100f);
            CollectionAssert.IsEmpty(wished, "Masada kimse yok.");

            Seat(8, 0);
            Seat(9, 1);
            _bar.Tick(29f);
            CollectionAssert.IsEmpty(wished);
            _bar.Tick(2f);
            Assert.AreEqual(1, wished.Count);
            Assert.AreEqual(20f, wished[0].Seconds);
            Assert.AreEqual(wished[0].CustomerId, _bar.WishingCustomer);

            _bar.TakeDrink(Cashier);
            Assert.AreEqual(wished[0].CustomerId, _bar.Serve(Cashier, 0), "Masaya bırakılan içki isteyene gider.");
            Assert.AreEqual(30, _treasury.DirtyBalance, "15 + 15; rol kilidi yok.");
            Assert.IsTrue(ended[0].InTime);
            Assert.AreEqual(0, _bar.WishingCustomer);
        }

        [Test]
        public void Wish_Missed_DrinkStillSellsAtTheUsualPrice()
        {
            var wished = new List<DrinkWished>();
            var ended = new List<DrinkWishEnded>();
            CreateWishing(wished, ended);
            Seat(8, 0);
            _bar.Tick(30f);
            _bar.Tick(20f);
            Assert.IsFalse(ended[0].InTime);

            _bar.TakeDrink(Bartender);
            Assert.IsTrue(_bar.ServeTo(Bartender, 8));
            Assert.AreEqual(15, _treasury.DirtyBalance);
            Assert.IsFalse(_bar.ServeTo(Bartender, 8), "Elinde içki kalmadı.");
        }

        [Test]
        public void Wish_EndsWhenTheCustomerLeaves_OrTheDayEnds()
        {
            var wished = new List<DrinkWished>();
            var ended = new List<DrinkWishEnded>();
            CreateWishing(wished, ended);
            Seat(8, 0);
            _bar.Tick(30f);
            _bus.Publish(new CustomerLeft(8, "regular", CustomerLeaveReason.Served, 0f));
            Assert.AreEqual(1, ended.Count);

            Seat(9, 0);
            _bar.Tick(30f);
            _bus.Publish(new DayEnded(1));
            Assert.AreEqual(2, ended.Count);
            Assert.AreEqual(0, _bar.WishingCustomer);
        }
    }

    internal sealed class FakeRoles : IRoleService
    {
        private readonly Dictionary<PlayerId, RoleId> _roles = new Dictionary<PlayerId, RoleId>();

        public FakeRoles Set(PlayerId player, RoleId role)
        {
            _roles[player] = role;
            return this;
        }

        public RoleId GetRole(PlayerId player) => _roles.TryGetValue(player, out var role) ? role : RoleId.None;

        public bool TryGetPlayer(RoleId role, out PlayerId player)
        {
            foreach (var pair in _roles)
            {
                if (pair.Value == role)
                {
                    player = pair.Key;
                    return true;
                }
            }

            player = default;
            return false;
        }

        public IReadOnlyList<RoleId> EmptyRoles => new List<RoleId>();

        public bool CanActAs(PlayerId player, RoleId role) => GetRole(player) == role;
    }
}
