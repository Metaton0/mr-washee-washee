using System.Collections.Generic;
using System.Linq;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Tables.Tests
{
    public class TableCheatingTests
    {
        private const int Start = 1500;
        private const int Bounty = 50;
        private const int Penalty = 150;
        private const float IntervalMin = 8f;
        private const float IntervalMax = 15f;
        private const float Duration = 1.5f;
        private const float Window = 4f;

        private static readonly PlayerId Spotter = new PlayerId(1);
        private static readonly PlayerId Other = new PlayerId(2);

        private sealed class FakeRoles : IRoleService
        {
            public readonly Dictionary<PlayerId, RoleId> Roles = new Dictionary<PlayerId, RoleId>();

            public RoleId GetRole(PlayerId player) => Roles.TryGetValue(player, out var role) ? role : RoleId.None;

            public bool TryGetPlayer(RoleId role, out PlayerId player)
            {
                foreach (var pair in Roles)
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

            public IReadOnlyList<RoleId> EmptyRoles => new RoleId[0];

            public bool CanActAs(PlayerId player, RoleId role) => GetRole(player) == role;
        }

        private EventBus _bus;
        private Treasury _treasury;
        private CasinoTables _tables;
        private TableCheating _cheating;
        private FakeRoles _roles;
        private List<CheaterSignChanged> _signs;
        private List<CheatAccused> _accused;
        private List<CheaterCaught> _caught;
        private List<SuspicionIncident> _incidents;
        private List<UncaughtCheatersCounted> _counted;

        private static readonly CheatMethod Sleeve = new CheatMethod("sleeve_card", false, 1f);
        private static readonly CheatMethod Partner = new CheatMethod("partner_signal", true, 1f);

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(Start, _bus, isAuthority: true);
            _tables = new CasinoTables(new TableRules(2, 3, 4, 10f, 5, 0.5f), _bus, _treasury, isAuthority: true);
            _roles = new FakeRoles();
            _roles.Roles[Spotter] = RoleId.CheatSpotter;
            _signs = new List<CheaterSignChanged>();
            _accused = new List<CheatAccused>();
            _caught = new List<CheaterCaught>();
            _incidents = new List<SuspicionIncident>();
            _counted = new List<UncaughtCheatersCounted>();
            _bus.Subscribe<CheaterSignChanged>(_signs.Add);
            _bus.Subscribe<CheatAccused>(_accused.Add);
            _bus.Subscribe<CheaterCaught>(_caught.Add);
            _bus.Subscribe<SuspicionIncident>(_incidents.Add);
            _bus.Subscribe<UncaughtCheatersCounted>(_counted.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _cheating?.Dispose();
            _tables?.Dispose();
        }

        private static CheatingRules Rules(float chance = 1f, int firstRandomDay = 3, params CheatMethod[] pool) => new CheatingRules(
            pool.Length > 0 ? pool : new[] { Sleeve }, 3, new[] { "regular" }, firstRandomDay, chance, 0.5f, "cheater_arrives",
            IntervalMin, IntervalMax, Duration, 0.5f, 2f, Window, 6f, 20f, Bounty, Penalty);

        private TableCheating Create(CheatingRules rules, int seed = 7, IRoleService roles = null) =>
            _cheating = new TableCheating(rules, _bus, _tables, _treasury, roles ?? _roles, new RunSeed(seed));

        private void Seat(int customerId, string type = "regular") =>
            _bus.Publish(new CustomerRouted(customerId, type, CustomerDestination.Casino, selfService: false));

        private void Leave(int customerId) =>
            _bus.Publish(new CustomerLeft(customerId, "regular", CustomerLeaveReason.Served, 50f));

        /// <summary>İşaret açılana kadar küçük adımlarla ilerler.</summary>
        private void AdvanceUntilSign(int customerId)
        {
            for (var i = 0; i < 1000 && !_cheating.IsSignActive(customerId); i++)
            {
                _cheating.Tick(0.1f);
            }

            Assert.IsTrue(_cheating.IsSignActive(customerId), "İşaret hiç açılmadı.");
        }

        [Test]
        public void RunMethods_AreSeededSubsetOfPool()
        {
            var pool = new[]
            {
                Sleeve, Partner, new CheatMethod("marked_cards", false, 1f), new CheatMethod("chip_theft", false, 2f),
                new CheatMethod("under_table_phone", false, 1f)
            };

            var first = Create(Rules(1f, 3, pool), seed: 11).RunMethods.Select(m => m.Id).ToArray();
            _cheating.Dispose();
            var same = Create(Rules(1f, 3, pool), seed: 11).RunMethods.Select(m => m.Id).ToArray();
            _cheating.Dispose();

            Assert.AreEqual(3, first.Length);
            CollectionAssert.AllItemsAreUnique(first);
            CollectionAssert.AreEqual(first, same);

            var differs = false;
            for (var seed = 0; seed < 40 && !differs; seed++)
            {
                differs = !Create(Rules(1f, 3, pool), seed).RunMethods.Select(m => m.Id).SequenceEqual(first);
                _cheating.Dispose();
            }

            Assert.IsTrue(differs, "Farklı tohumlar farklı yöntemler seçmeli.");
        }

        [Test]
        public void RunMethods_AlwaysHaveASinglePersonMethod()
        {
            var rules = new CheatingRules(new[] { Partner, Sleeve }, 1, new[] { "regular" }, 3, 1f, 0.5f, "x",
                IntervalMin, IntervalMax, Duration, 0.5f, 2f, Window, 6f, 20f, Bounty, Penalty);

            for (var seed = 0; seed < 20; seed++)
            {
                Assert.IsTrue(Create(rules, seed).RunMethods.Any(m => !m.Partnered));
                _cheating.Dispose();
            }
        }

        [Test]
        public void BeforeFirstRandomDay_NoRandomCheater()
        {
            var cheating = Create(Rules(chance: 1f));
            _bus.Publish(new DayStarted(2));

            Seat(1);

            Assert.IsFalse(cheating.IsCheater(1));
        }

        [Test]
        public void FromFirstRandomDay_SeatedRegularCanBeCheater_LaundryCustomerNot()
        {
            var cheating = Create(Rules(chance: 1f));
            _bus.Publish(new DayStarted(3));

            Seat(1);
            Seat(2, "laundry");

            Assert.IsTrue(cheating.IsCheater(1));
            Assert.IsFalse(cheating.IsCheater(2));
        }

        [Test]
        public void ZeroChance_NoCheater()
        {
            var cheating = Create(Rules(chance: 0f));
            _bus.Publish(new DayStarted(3));

            for (var i = 0; i < 8; i++)
            {
                Seat(i);
            }

            Assert.AreEqual(0, cheating.CheaterCountToday);
        }

        [Test]
        public void ScriptedEvent_MakesSeatedRegularACheater_EvenOnDay2()
        {
            var cheating = Create(Rules(chance: 0f));
            _bus.Publish(new DayStarted(2));
            Seat(1);

            _bus.Publish(new DayEventTriggered(2, "cheater_arrives"));

            Assert.IsTrue(cheating.IsCheater(1));
        }

        [Test]
        public void ScriptedEvent_WithEmptyTables_NextSeatedBecomesCheater()
        {
            var cheating = Create(Rules(chance: 0f));
            _bus.Publish(new DayStarted(2));

            _bus.Publish(new DayEventTriggered(2, "cheater_arrives"));
            Seat(5);
            Seat(6);

            Assert.IsTrue(cheating.IsCheater(5));
            Assert.IsFalse(cheating.IsCheater(6));
        }

        [Test]
        public void ScriptedCheater_SignsMoreOften()
        {
            var cheating = Create(Rules(chance: 0f));
            _bus.Publish(new DayStarted(2));
            _bus.Publish(new DayEventTriggered(2, "cheater_arrives"));
            Seat(1);

            // Öğretici çarpanı 0,5: ilk işaret en geç 7,5 sn'de.
            cheating.Tick(IntervalMax * 0.5f + 0.01f);

            Assert.IsTrue(_signs.Any(s => s.CustomerId == 1 && s.Active));
        }

        [Test]
        public void Sign_OpensWithinInterval_AndClosesAfterDuration()
        {
            var cheating = Create(Rules());
            _bus.Publish(new DayStarted(3));
            Seat(1);

            cheating.Tick(IntervalMin - 0.01f);
            Assert.IsFalse(cheating.IsSignActive(1));

            AdvanceUntilSign(1);
            var opened = _signs.Last();
            Assert.IsTrue(opened.Active);
            Assert.AreEqual("sleeve_card", opened.MethodId);
            Assert.AreEqual(0, opened.TableIndex);

            cheating.Tick(Duration + 0.01f);
            Assert.IsFalse(cheating.IsSignActive(1));
            Assert.IsFalse(_signs.Last().Active);
        }

        [Test]
        public void SeenThenAccused_IsCaught_BountyEarned()
        {
            var cheating = Create(Rules());
            _bus.Publish(new DayStarted(3));
            Seat(1);
            AdvanceUntilSign(1);

            Assert.IsTrue(cheating.ReportSighting(Spotter, 1));
            cheating.Tick(Window - 0.5f);
            var result = cheating.Accuse(Spotter, 1);

            Assert.AreEqual(CheatAccusationResult.Caught, result);
            Assert.AreEqual(Bounty, _treasury.DirtyBalance);
            Assert.AreEqual(1, _caught.Count);
            Assert.AreEqual(Spotter, _caught[0].CaughtBy);
            Assert.AreEqual(CheatAccusationResult.Caught, _accused.Single().Result);
            Assert.AreEqual(0, cheating.UncaughtCount);
            Assert.AreEqual(CheatAccusationResult.AlreadyCaught, cheating.Accuse(Spotter, 1));
        }

        [Test]
        public void Sighting_WhenSignClosed_DoesNotCount()
        {
            var cheating = Create(Rules());
            _bus.Publish(new DayStarted(3));
            Seat(1);

            Assert.IsFalse(cheating.ReportSighting(Spotter, 1));
            Assert.AreEqual(CheatAccusationResult.Denied, cheating.Accuse(Spotter, 1));
        }

        [Test]
        public void AccusedAfterWindow_Denies_AndBecomesWary()
        {
            var cheating = Create(Rules());
            _bus.Publish(new DayStarted(3));
            Seat(1);
            AdvanceUntilSign(1);
            cheating.ReportSighting(Spotter, 1);

            cheating.Tick(Window + 0.5f);
            var result = cheating.Accuse(Spotter, 1);

            Assert.AreEqual(CheatAccusationResult.Denied, result);
            Assert.AreEqual(0, _treasury.DirtyBalance);
            Assert.AreEqual(0, _caught.Count);
            Assert.AreEqual(1, cheating.UncaughtCount);

            // Dikkatlendi: sonraki işaret aralığı iki katı (en az 16 sn).
            _signs.Clear();
            for (var t = 0f; t < 20f && !cheating.IsSignActive(1); t += 0.1f)
            {
                cheating.Tick(0.1f);
            }

            cheating.Tick(Duration + 0.01f); // Pencere sırasında açık olan işaret bitsin.
            _signs.Clear();
            cheating.Tick(IntervalMin * 2f - 0.2f);
            Assert.IsFalse(_signs.Any(s => s.Active), "Dikkatlenen hileci 16 sn'den önce işaret vermemeli.");
        }

        [Test]
        public void SightingByAnyPlayer_Counts_ButOnlyForThatPlayer()
        {
            _roles.Roles.Clear();
            _roles.Roles[Spotter] = RoleId.CheatSpotter;
            _roles.Roles[Other] = RoleId.Bartender;
            var cheating = Create(Rules());
            _bus.Publish(new DayStarted(3));
            Seat(1);
            AdvanceUntilSign(1);

            Assert.IsTrue(cheating.ReportSighting(Other, 1), "Rol kilidi yok (docs/02): herkesin gördüğü sayılır.");
            Assert.AreEqual(CheatAccusationResult.Denied, cheating.Accuse(Spotter, 1), "Tespitçi kendisi görmedi.");
            Assert.AreEqual(CheatAccusationResult.Caught, cheating.Accuse(Other, 1));
        }

        [Test]
        public void EmptySpotterRole_AnyoneCanCatch()
        {
            _roles.Roles.Clear();
            _roles.Roles[Other] = RoleId.Brawler;
            var cheating = Create(Rules());
            _bus.Publish(new DayStarted(3));
            for (var i = 0; i < 8; i++)
            {
                Seat(i); // Rol boşken olasılık ×0,5: en az biri hileci olur.
            }

            var cheater = Enumerable.Range(0, 8).First(cheating.IsCheater);
            AdvanceUntilSign(cheater);

            Assert.IsTrue(cheating.CanAccuse(Other));
            cheating.ReportSighting(Other, cheater);

            Assert.AreEqual(CheatAccusationResult.Caught, cheating.Accuse(Other, cheater));
        }

        [Test]
        public void InnocentAccused_FalseAccusation_RaisesSuspicion()
        {
            var cheating = Create(Rules(chance: 0f));
            _bus.Publish(new DayStarted(3));
            Seat(1);

            var result = cheating.Accuse(Spotter, 1);

            Assert.AreEqual(CheatAccusationResult.FalseAccusation, result);
            Assert.AreEqual(SuspicionIncidentKind.FalseCheatAccusation, _incidents.Single().Kind);
            Assert.AreEqual(CheatAccusationResult.FalseAccusation, _accused.Single().Result);
            Assert.AreEqual(0, _accused.Single().TableIndex);
        }

        [Test]
        public void NotSeatedCustomer_NothingHappens()
        {
            var cheating = Create(Rules());
            _bus.Publish(new DayStarted(3));

            Assert.AreEqual(CheatAccusationResult.NotAtTable, cheating.Accuse(Spotter, 42));
            Assert.IsEmpty(_incidents);
            Assert.IsEmpty(_accused);
        }

        [Test]
        public void DayEnded_UncaughtCheatersPayPenalty_IncludingOnesWhoLeft()
        {
            var cheating = Create(Rules());
            _bus.Publish(new DayStarted(3));
            Seat(1);
            Seat(2);
            Seat(3);
            AdvanceUntilSign(1);
            cheating.ReportSighting(Spotter, 1);
            cheating.Accuse(Spotter, 1);
            Leave(2);

            _bus.Publish(new DayEnded(3));

            Assert.AreEqual(2, _counted.Single().Count);
            Assert.AreEqual(2 * Penalty, _counted.Single().Paid);
            Assert.AreEqual(Start + Bounty - 2 * Penalty, _treasury.CleanBalance + _treasury.DirtyBalance);
            var penalty = _treasury.GetLedger().Where(l => l.Category == MoneyCategories.UncaughtCheaterPenalty).Sum(l => l.Expense);
            Assert.AreEqual(2 * Penalty, penalty);
        }

        [Test]
        public void DayEnded_NoCheaters_NoPenaltyLine()
        {
            Create(Rules(chance: 0f));
            _bus.Publish(new DayStarted(3));
            Seat(1);

            _bus.Publish(new DayEnded(3));

            Assert.AreEqual(0, _counted.Single().Count);
            Assert.IsFalse(_treasury.GetLedger().Any(l => l.Category == MoneyCategories.UncaughtCheaterPenalty));
        }

        [Test]
        public void NewDay_ClearsYesterdaysCheaters()
        {
            var cheating = Create(Rules());
            _bus.Publish(new DayStarted(3));
            Seat(1);
            _bus.Publish(new DayEnded(3));

            _bus.Publish(new DayStarted(4));

            Assert.AreEqual(0, cheating.CheaterCountToday);
            _bus.Publish(new DayEnded(4));
            Assert.AreEqual(0, _counted.Last().Count);
        }

        [Test]
        public void LeavingCheater_StopsSigning()
        {
            var cheating = Create(Rules());
            _bus.Publish(new DayStarted(3));
            Seat(1);
            AdvanceUntilSign(1);

            Leave(1);

            Assert.IsFalse(cheating.IsSignActive(1));
            Assert.IsFalse(_signs.Last().Active);
            _signs.Clear();
            cheating.Tick(60f);
            Assert.IsEmpty(_signs);
        }

        [Test]
        public void PartneredMethod_BothSign_AndBothMustBeCaught()
        {
            // Havuz: ortaklı + tek kişilik. Ortaklının seçildiği bir tohum bulunur.
            for (var seed = 0; seed < 100; seed++)
            {
                SetUp();
                var cheating = Create(Rules(1f, 3, Partner, Sleeve), seed);
                Seat(1); // Gün açılmadan oturdu: hileci değil, ortak adayı.
                _bus.Publish(new DayStarted(3));
                Seat(2);
                if (!(cheating.TryGetMethod(2, out var method) && method == "partner_signal"))
                {
                    TearDown();
                    continue;
                }

                Assert.IsTrue(cheating.IsCheater(1), "Ortak aynı masadan seçilmeli.");
                Assert.IsTrue(cheating.TryGetMethod(1, out var partnerMethod) && partnerMethod == "partner_signal");

                AdvanceUntilSign(1);
                Assert.IsTrue(cheating.IsSignActive(2), "İkisi aynı anda işaret verir.");
                cheating.ReportSighting(Spotter, 1);
                cheating.ReportSighting(Spotter, 2);
                Assert.AreEqual(CheatAccusationResult.Caught, cheating.Accuse(Spotter, 1));

                _bus.Publish(new DayEnded(3));
                Assert.AreEqual(1, _counted.Single().Count, "Biri kaçarsa ceza yine yazılır.");
                return;
            }

            Assert.Fail("100 tohumda ortaklı yöntem hiç seçilmedi.");
        }

        [Test]
        public void PartneredMethod_AloneAtTable_FallsBackToSingleMethod()
        {
            for (var seed = 0; seed < 30; seed++)
            {
                SetUp();
                var cheating = Create(Rules(1f, 3, Partner, Sleeve), seed);
                _bus.Publish(new DayStarted(3));
                Seat(1);

                Assert.IsTrue(cheating.TryGetMethod(1, out var method));
                Assert.AreEqual("sleeve_card", method);
                TearDown();
            }
        }

        [Test]
        public void IncidentFrequencyZero_NoRandomCheater()
        {
            var cheating = Create(Rules(chance: 1f));
            cheating.IncidentFrequency = 0f;
            _bus.Publish(new DayStarted(3));

            Seat(1);

            Assert.IsFalse(cheating.IsCheater(1));
        }

        [Test]
        public void GetActiveSigns_ListsOnlyOpenSigns()
        {
            var cheating = Create(Rules());
            _bus.Publish(new DayStarted(3));
            Seat(1);
            var list = new List<int>();

            cheating.GetActiveSigns(list);
            Assert.IsEmpty(list);

            AdvanceUntilSign(1);
            cheating.GetActiveSigns(list);
            CollectionAssert.AreEqual(new[] { 1 }, list);
        }

        [Test]
        public void PowerCut_RollsAgainForEveryoneSeated()
        {
            var withCut = 0;
            var without = 0;
            for (var seed = 0; seed < 200; seed++)
            {
                SetUp();
                var cheating = Create(Rules(chance: 0.2f), seed);
                _bus.Publish(new DayStarted(3));
                Seat(1);
                without += cheating.IsCheater(1) ? 1 : 0;
                _bus.Publish(new PowerChanged(false));
                withCut += cheating.IsCheater(1) ? 1 : 0;
                _bus.Publish(new PowerChanged(true));
                TearDown();
            }

            Assert.Greater(withCut, without);
        }

        [Test]
        public void PowerCut_BeforeCheatersExist_ChangesNothing()
        {
            var cheating = Create(Rules(chance: 1f));
            _bus.Publish(new DayStarted(2));
            Seat(1);
            _bus.Publish(new PowerChanged(false));
            Assert.IsFalse(cheating.IsCheater(1));
        }

        [Test]
        public void CheaterBackFromTheBar_CheatsAgain_AndIsNotRolledTwice()
        {
            Create(Rules());
            _bus.Publish(new DayStarted(3));
            Seat(1);
            AdvanceUntilSign(1);
            Assert.AreEqual(Sleeve.Id, _cheating.MethodOf(1));

            _bus.Publish(new CustomerPlaceChanged(1, "regular", CasinoPlace.Bar, CustomerRouted.NoSlot));
            for (var i = 0; i < 300; i++)
            {
                _cheating.Tick(0.1f);
            }

            Assert.IsFalse(_cheating.IsSignActive(1), "Barda hile yapılmaz.");
            Assert.AreEqual(CheatAccusationResult.NotAtTable, _cheating.Accuse(Spotter, 1));

            _bus.Publish(new CustomerPlaceChanged(1, "regular", CasinoPlace.Table, 4));
            AdvanceUntilSign(1);
            Assert.IsTrue(_cheating.ReportSighting(Spotter, 1));
            Assert.AreEqual(CheatAccusationResult.Caught, _cheating.Accuse(Spotter, 1));
            Assert.AreEqual(1, _caught.Single().TableIndex);
        }

        [Test]
        public void InnocentCustomer_StaysInnocentAfterChangingPlaces()
        {
            Create(Rules(chance: 0.5f));
            _bus.Publish(new DayStarted(3));
            var innocent = -1;
            for (var id = 1; id <= 8 && innocent < 0; id++)
            {
                Seat(id);
                innocent = _cheating.MethodOf(id).Length == 0 ? id : -1;
            }

            Assert.Greater(innocent, 0, "Tohum herkesi hileci yaptı.");
            for (var i = 0; i < 20; i++)
            {
                _bus.Publish(new CustomerPlaceChanged(innocent, "regular", CasinoPlace.Bar, CustomerRouted.NoSlot));
                _bus.Publish(new CustomerPlaceChanged(innocent, "regular", CasinoPlace.Table, 7));
            }

            Assert.IsEmpty(_cheating.MethodOf(innocent), "Masa değiştirmek yeni zar attırmaz.");
        }

        [Test]
        public void Spotter_HasLongerToCatch_OthersKeepTheUsualWindow()
        {
            var rules = new CheatingRules(new[] { Sleeve }, 1, new[] { "regular" }, 3, 1f, 0.5f, "cheater_arrives",
                IntervalMin, IntervalMax, Duration, 0.5f, 2f, Window, 6f, 20f, Bounty, Penalty, spotterCatchWindowSeconds: 6f);
            Create(rules);
            _bus.Publish(new DayStarted(3));
            Seat(1);
            AdvanceUntilSign(1);
            Assert.IsFalse(_cheating.CanCatch(Spotter, 1), "Henüz görmedi.");
            _cheating.ReportSighting(Spotter, 1);
            _cheating.ReportSighting(Other, 1);

            _cheating.Tick(5f);
            Assert.IsFalse(_cheating.CanCatch(Other, 1));
            Assert.IsTrue(_cheating.CanCatch(Spotter, 1));
            Assert.AreEqual(CheatAccusationResult.Caught, _cheating.Accuse(Spotter, 1));
            Assert.IsFalse(_cheating.CanCatch(Spotter, 1), "Yakalandı.");
        }
    }
}
