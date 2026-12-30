using System.Collections.Generic;
using System.Linq;
using MrWashee.DayCycle;
using MrWashee.Economy;
using MrWashee.Gang;
using MrWashee.Shared;
using MrWashee.Suspicion;
using MrWashee.Tables;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Session.Tests
{
    public class SessionGraphTests
    {
        private const string EconomyPath = "Assets/_Project/Systems/Economy/Data/EconomyConfig.asset";
        private const string SuspicionPath = "Assets/_Project/Systems/Suspicion/Data/SuspicionConfig.asset";
        private static readonly PlayerId Host = new PlayerId(1);
        private static readonly PlayerId Client = new PlayerId(2);

        private sealed class FakeRoles : IRoleService
        {
            public RoleId GetRole(PlayerId player) => RoleId.None;

            public bool TryGetPlayer(RoleId role, out PlayerId player)
            {
                player = default;
                return false;
            }

            public IReadOnlyList<RoleId> EmptyRoles => new RoleId[0];

            public bool CanActAs(PlayerId player, RoleId role) => false;
        }

        private EconomyConfig _economy;
        private SuspicionConfig _suspicion;
        private EventBus _bus;
        private SessionGraph _graph;
        private List<IGameEvent> _events;

        [SetUp]
        public void SetUp()
        {
            _economy = AssetDatabase.LoadAssetAtPath<EconomyConfig>(EconomyPath);
            _suspicion = AssetDatabase.LoadAssetAtPath<SuspicionConfig>(SuspicionPath);
            _bus = new EventBus();
            _events = new List<IGameEvent>();
            _bus.Subscribe<DayStarted>(e => _events.Add(e));
            _bus.Subscribe<DayEnded>(e => _events.Add(e));
            _bus.Subscribe<DayEventTriggered>(e => _events.Add(e));
        }

        [TearDown]
        public void TearDown() => _graph?.Dispose();

        private static DayPlanBook Plans() => new DayPlanBook(new[]
        {
            new DayPlan(3, 600f, new[] { new DayEventEntry(240f, "gang_arrives") }),
        }, 300f);

        private SessionGraph CreateHost(int lastCompletedDay = 0) =>
            _graph = SessionGraph.CreateHost(_bus, new RunSeed(42), _economy, _suspicion, Plans(), Host, lastCompletedDay);

        [Test]
        public void Configs_Exist()
        {
            Assert.IsNotNull(_economy);
            Assert.IsNotNull(_suspicion);
        }

        [Test]
        public void Host_StartsDays_InOrder_AndNeedsReportBeforeNextDay()
        {
            var graph = CreateHost();
            Assert.IsTrue(graph.CanStartDay);

            Assert.IsTrue(graph.StartNextDay());
            Assert.AreEqual(1, _events.OfType<DayStarted>().Single().DayNumber);
            Assert.IsFalse(graph.StartNextDay(), "Gün sürerken yeni gün açılmaz.");

            Assert.IsTrue(graph.RequestEndDay(Host));
            Assert.AreEqual(1, _events.OfType<DayEnded>().Single().DayNumber);
            Assert.IsTrue(graph.AwaitingReport);
            Assert.IsFalse(graph.StartNextDay(), "Hesap onaylanmadan yeni gün açılmaz.");

            _bus.Publish(new DayReportConfirmed(1));
            Assert.IsTrue(graph.StartNextDay());
            Assert.AreEqual(2, graph.Days.DayNumber);
        }

        [Test]
        public void Host_ContinuedRun_StartsAfterLastCompletedDay_WithPlannedEvents()
        {
            var graph = CreateHost(lastCompletedDay: 2);

            graph.StartNextDay();
            graph.Tick(239f);
            Assert.IsEmpty(_events.OfType<DayEventTriggered>());
            graph.Tick(2f);

            Assert.AreEqual(3, graph.Days.DayNumber);
            Assert.AreEqual("gang_arrives", _events.OfType<DayEventTriggered>().Single().EventId);
        }

        [Test]
        public void Host_HeldOpening_StopsTheDayClock_ButTheDayCanStillEnd()
        {
            var held = true;
            var graph = CreateHost(lastCompletedDay: 2);
            graph.HoldOpeningWhile(() => held);
            Assert.IsFalse(graph.OpeningHeld, "Gün açılmadan bekleme yok.");
            graph.StartNextDay();

            graph.Tick(500f);
            Assert.IsTrue(graph.OpeningHeld);
            Assert.AreEqual(0f, graph.Days.ElapsedSeconds);
            Assert.IsEmpty(_events.OfType<DayEventTriggered>());

            held = false;
            graph.Tick(5f);
            Assert.AreEqual(5f, graph.Days.ElapsedSeconds);

            held = true;
            Assert.IsTrue(graph.RequestEndDay(Host));
            Assert.IsFalse(graph.OpeningHeld);
        }

        [Test]
        public void Host_BrokenProps_ArePaidWhenTheDayEnds()
        {
            const int bill = 180;
            var graph = CreateHost();
            graph.StartNextDay();
            var before = graph.Treasury.CleanBalance;

            // Props gün bitince toplamı yayınlar.
            _bus.Publish(new RepairBillReady(1, bill, 3));

            Assert.AreEqual(before - bill, graph.Treasury.CleanBalance);
            Assert.AreEqual(bill, graph.Treasury.GetLedger().Single(l => l.Category == MoneyCategories.Repair).Expense);
        }

        [Test]
        public void Host_Ledger_ShowsOnlyMoneySinceTheLastReport()
        {
            var graph = CreateHost();
            graph.StartNextDay();
            graph.Treasury.Earn(MoneyKind.Clean, 120, MoneyCategories.LaundryFee);
            graph.RequestEndDay(Host);
            Assert.AreEqual(120, graph.Treasury.GetLedger().Single().Income, "Defter açıkken günün kalemleri durur.");
            _bus.Publish(new DayReportConfirmed(1));
            var opening = graph.Treasury.CleanBalance;

            // Akşam yapılan harcama ertesi günün hesabında görünür.
            graph.Treasury.TrySpendClean(50, MoneyCategories.Upgrade);
            graph.StartNextDay();
            graph.Treasury.Earn(MoneyKind.Clean, 30, MoneyCategories.LaundryFee);
            graph.RequestEndDay(Host);

            var lines = graph.Treasury.GetLedger();
            Assert.AreEqual(30, lines.Single(l => l.Category == MoneyCategories.LaundryFee).Income);
            Assert.AreEqual(50, lines.Single(l => l.Category == MoneyCategories.Upgrade).Expense);
            Assert.AreEqual(graph.Treasury.CleanBalance, opening + lines.Sum(l => l.Income - l.Expense), "Kalemler kapanış bakiyesini açıklar.");
        }

        private void FillSuspicion()
        {
            for (var i = 0; i < 4; i++)
            {
                _bus.Publish(new BrawlHappened(BrawlScale.Major, "casino")); // 4 × 25 = 100
            }
        }

        private void EndAndConfirm(SessionGraph graph)
        {
            Assert.IsTrue(graph.RequestEndDay(Host));
            _bus.Publish(new DayReportConfirmed(graph.Days.DayNumber));
        }

        [Test]
        public void Host_FullSuspicion_ChargesBribeNextDay_FromTheOneTreasury()
        {
            var due = new List<PoliceBribeDue>();
            var paid = new List<PoliceBribePaid>();
            _bus.Subscribe<PoliceBribeDue>(due.Add);
            _bus.Subscribe<PoliceBribePaid>(paid.Add);
            var graph = CreateHost(lastCompletedDay: 3);
            Assert.IsNotNull(graph.Police);
            Assert.IsNotNull(graph.Cops);

            graph.StartNextDay(); // 4. gün
            FillSuspicion();
            EndAndConfirm(graph);
            Assert.AreEqual(5, due.Last().DayNumber);
            Assert.AreEqual(_suspicion.BribeBase, due.Last().Amount);

            var before = graph.Treasury.CleanBalance + graph.Treasury.DirtyBalance;
            graph.StartNextDay(); // 5. gün
            Assert.AreEqual(due.Last().Amount, paid.Single().Amount);
            Assert.AreEqual(before - paid.Single().Amount, graph.Treasury.CleanBalance + graph.Treasury.DirtyBalance);
            Assert.IsFalse(graph.IsRaided);
        }

        [Test]
        public void Host_BribeMultiplier_ScalesTheBase()
        {
            var due = new List<PoliceBribeDue>();
            _bus.Subscribe<PoliceBribeDue>(due.Add);
            _graph = SessionGraph.CreateHost(_bus, new RunSeed(42), _economy, _suspicion, Plans(), Host, 3, () => 0.5f);

            _graph.StartNextDay();
            FillSuspicion();
            EndAndConfirm(_graph);
            Assert.AreEqual(Mathf.RoundToInt(_suspicion.BribeBase * 0.5f), due.Last().Amount);
        }

        [Test]
        public void Host_UnpaidBribe_Raids_AndStopsTheDay()
        {
            var raids = new List<VenueRaided>();
            _bus.Subscribe<VenueRaided>(raids.Add);
            using var screen = new RaidScreenFlow(_bus); // tek oyunculu akış: baskın ekranı aynı yoldan açılır
            var graph = CreateHost(lastCompletedDay: 3);
            graph.StartNextDay();
            FillSuspicion();
            EndAndConfirm(graph);
            graph.Treasury.Extract(graph.Treasury.CleanBalance + graph.Treasury.DirtyBalance, MoneyCategories.Repair);

            graph.StartNextDay(); // 5. gün: rüşvet ödenemez
            Assert.AreEqual(5, raids.Single().DayNumber);
            Assert.IsTrue(graph.IsRaided);
            Assert.IsTrue(screen.IsShown, "Baskın ekranı açılır.");
            Assert.AreEqual(5, screen.DayNumber);
            Assert.AreEqual(raids.Single().Bribe, screen.Bribe);

            var elapsed = graph.Days.ElapsedSeconds;
            graph.Tick(60f);
            Assert.AreEqual(elapsed, graph.Days.ElapsedSeconds, "Baskından sonra gün sayacı durur.");
            Assert.IsFalse(graph.RequestEndDay(Host));
            Assert.IsFalse(graph.CanStartDay);
        }

        [Test]
        public void Client_RaidFromHost_AlsoStops()
        {
            _graph = SessionGraph.CreateClient(_bus, new RunSeed(42), _economy, _suspicion, Plans());
            Assert.IsNull(_graph.Police, "Rüşvet yalnızca host'ta.");
            _bus.Publish(new VenueRaided(5, 250, 0));
            Assert.IsTrue(_graph.IsRaided);
        }

        [Test]
        public void Host_Day4_PlansTheScriptedCop()
        {
            var plans = new List<CopVisitsPlanned>();
            _bus.Subscribe<CopVisitsPlanned>(plans.Add);
            var graph = CreateHost(lastCompletedDay: 3);

            graph.StartNextDay();
            var plan = plans.Single();
            Assert.AreEqual(4, plan.DayNumber);
            Assert.IsTrue(plan.Visits.Any(v => v.Scripted), "4. gün ilk polis senaryolu gelir (docs/11).");
        }

        [Test]
        public void UnplannedDay_UsesDefaultDuration()
        {
            var plan = Plans().PlanFor(1);
            Assert.AreEqual(300f, plan.OpenDurationSeconds);
            Assert.IsEmpty(plan.Events);
        }

        [Test]
        public void ClientEndRequest_WaitsForHostApproval()
        {
            var graph = CreateHost();
            graph.StartNextDay();

            Assert.IsTrue(graph.RequestEndDay(Client));
            Assert.IsTrue(graph.DayRunning, "İstemcinin isteği host onayı bekler.");

            Assert.IsTrue(graph.RequestEndDay(Host));
            Assert.IsFalse(graph.DayRunning);
        }

        [Test]
        public void ClientEndRequest_IsAnnounced_UntilHostEndsTheDay()
        {
            var graph = CreateHost();
            var asked = new List<PlayerId>();
            using (_bus.Subscribe<DayEndAsked>(e => asked.Add(e.Player)))
            {
                graph.StartNextDay();
                Assert.IsFalse(graph.EndDayAsked);

                graph.RequestEndDay(Client);
                graph.RequestEndDay(Client);
                Assert.IsTrue(graph.EndDayAsked);
                CollectionAssert.AreEqual(new[] { Client, Client }, asked, "Her basışta zil yeniden çalar.");

                graph.RequestEndDay(Host);
                Assert.IsFalse(graph.EndDayAsked);
                Assert.AreEqual(2, asked.Count, "Host'un kendi bitirişi istek değildir.");
            }
        }

        [TestCase(false, false, true, DayPrompt.StartKey)]
        [TestCase(true, false, true, DayPrompt.EndKey)]
        [TestCase(true, true, true, DayPrompt.ApproveKey)]
        [TestCase(true, true, false, DayPrompt.WaitingKey)]
        public void DayPrompt_TellsHostAndOthersApart(bool running, bool asked, bool isHost, string key) =>
            Assert.AreEqual(key, DayPrompt.KeyFor(running, asked, isHost));

        [Test]
        public void DayPrompt_Pulse_StartsDarkAndPeaksHalfway()
        {
            Assert.AreEqual(0f, DayPrompt.Pulse(0f, 2f), 1e-4f);
            Assert.AreEqual(1f, DayPrompt.Pulse(0.25f, 2f), 1e-4f);
        }

        [Test]
        public void Client_CannotStartOrEndDays()
        {
            _graph = SessionGraph.CreateClient(_bus, new RunSeed(42), _economy, _suspicion, Plans());

            Assert.IsFalse(_graph.StartNextDay());
            Assert.IsFalse(_graph.RequestEndDay(Client));
            Assert.IsFalse(_graph.Suspicion.IsAuthority);
        }

        [Test]
        public void Client_SeesHostBalance_ThroughSnapshot()
        {
            var host = CreateHost();
            var clientBus = new EventBus();
            var client = SessionGraph.CreateClient(clientBus, new RunSeed(42), _economy, _suspicion, Plans());
            host.Treasury.SnapshotReady += s =>
            {
                SnapshotCodec.Encode(s, out var c, out var k, out var i, out var e);
                client.Treasury.ApplySnapshot(SnapshotCodec.Decode(s.CleanBalance, s.DirtyBalance, c, k, i, e));
            };

            host.Treasury.Earn(MoneyKind.Dirty, 75, MoneyCategories.TableIncome);
            host.Treasury.TrySpendClean(40, MoneyCategories.GangProtection);

            Assert.AreEqual(host.Treasury.CleanBalance, client.Treasury.CleanBalance);
            Assert.AreEqual(host.Treasury.DirtyBalance, client.Treasury.DirtyBalance);
            CollectionAssert.AreEqual(host.Treasury.GetLedger().ToList(), client.Treasury.GetLedger().ToList());
            client.Dispose();
        }

        [Test]
        public void MajorBrawl_RaisesSuspicion_OnTheSessionBus()
        {
            var graph = CreateHost();
            graph.StartNextDay();
            var before = graph.Suspicion.Value + graph.Suspicion.Excess;

            _bus.Publish(new BrawlHappened(BrawlScale.Major, "laundromat"));

            Assert.Greater(graph.Suspicion.Value + graph.Suspicion.Excess, before);
        }

        [Test]
        public void Harac_TableIncome_AndUncaughtCheater_AllLandInTheOneTreasury()
        {
            var graph = CreateHost(lastCompletedDay: 2);
            var treasury = graph.Treasury;
            var start = treasury.CleanBalance + treasury.DirtyBalance;

            var tables = new CasinoTables(new TableRules(2, 3, 4, 10f, 5, 0.5f), _bus, treasury, isAuthority: true);
            var cheating = new TableCheating(new CheatingRules(new[] { new CheatMethod("sleeve_card", false, 1f) }, 3,
                    new[] { "regular" }, 99, 0f, 0.5f, "cheater_arrives", 8f, 15f, 1.5f, 0.5f, 2f, 4f, 6f, 20f, 50, 150),
                _bus, tables, treasury, new FakeRoles(), graph.Seed);
            var players = new List<PlayerId> { Host, Client };
            var gang = new GangDirector(new GangSettings("day3_harac", 3, "gang_arrives", "gang", harac: 600,
                    fightLossTake: 900, decisionSeconds: 30f, fightTimeLimitSeconds: 90f, playerDownSeconds: 3f,
                    hitsToKnockDownPlayer: 2), _bus, treasury, () => players, _ => new GangScale(1f, 2));

            graph.StartNextDay();
            // Başlangıç sermayesi haraç + cezayı karşılamayabilir (docs/10); kasayı test için doldur.
            treasury.Earn(MoneyKind.Clean, 1000, MoneyCategories.LaundryFee);
            _bus.Publish(new CustomerRouted(1, "regular", CustomerDestination.Casino, selfService: false));
            _bus.Publish(new DayEventTriggered(3, "cheater_arrives"));
            tables.Tick(10f);
            graph.Tick(241f);
            Assert.IsTrue(gang.Pay(Host));
            graph.RequestEndDay(Host);

            var ledger = treasury.GetLedger();
            Assert.Greater(ledger.Where(l => l.Category == MoneyCategories.TableIncome).Sum(l => l.Income), 0);
            Assert.AreEqual(600, ledger.Where(l => l.Category == MoneyCategories.GangProtection).Sum(l => l.Expense));
            Assert.AreEqual(150, ledger.Where(l => l.Category == MoneyCategories.UncaughtCheaterPenalty).Sum(l => l.Expense));
            var income = ledger.Sum(l => l.Income);
            var expense = ledger.Sum(l => l.Expense);
            Assert.AreEqual(start + income - expense, treasury.CleanBalance + treasury.DirtyBalance);

            gang.Dispose();
            cheating.Dispose();
            tables.Dispose();
        }

        [TestCase(GangOutcome.Paid, 600)]
        [TestCase(GangOutcome.FightWon, 0)]
        [TestCase(GangOutcome.FightLost, 900)]
        public void Day3_EachGangOutcome_EndsTheDay_AndOpensTheReport(GangOutcome outcome, int taken)
        {
            var graph = CreateHost(lastCompletedDay: 2);
            var treasury = graph.Treasury;
            var players = new List<PlayerId> { Host };
            var gang = new GangDirector(new GangSettings("day3_harac", 3, "gang_arrives", "gang", harac: 600,
                    fightLossTake: 900, decisionSeconds: 30f, fightTimeLimitSeconds: 90f, playerDownSeconds: 3f,
                    hitsToKnockDownPlayer: 2), _bus, treasury, () => players, _ => new GangScale(1f, 2));
            GangResolved? resolved = null;
            _bus.Subscribe<GangResolved>(e => resolved = e);

            Assert.IsTrue(graph.StartNextDay());
            Assert.AreEqual(3, graph.Days.DayNumber);
            // Başlangıç sermayesi haraç ya da kavga kaybını karşılamayabilir (docs/10); kasayı test için doldur.
            treasury.Earn(MoneyKind.Clean, 1000, MoneyCategories.LaundryFee);
            graph.Tick(241f);
            Assert.AreEqual(GangPhase.Deciding, gang.Phase, "Çete 240. sn'de gelir.");

            switch (outcome)
            {
                case GangOutcome.Paid:
                    Assert.IsTrue(gang.Pay(Host));
                    break;
                case GangOutcome.FightWon:
                    Assert.IsTrue(gang.Refuse(Host));
                    _bus.Publish(new ThrownOut("gang_1"));
                    _bus.Publish(new ThrownOut("gang_2"));
                    break;
                default:
                    Assert.IsTrue(gang.Refuse(Host));
                    gang.Tick(91f);
                    break;
            }

            Assert.IsTrue(resolved.HasValue);
            Assert.AreEqual(outcome, resolved.Value.Outcome);
            Assert.IsTrue(graph.RequestEndDay(Host));
            Assert.IsTrue(graph.AwaitingReport, "Hesap ekranı açılmalı.");
            Assert.AreEqual(taken, treasury.GetLedger().Where(l => l.Category == MoneyCategories.GangProtection).Sum(l => l.Expense));
            Assert.IsTrue(gang.Outcomes.ContainsKey("day3_harac"), "Sonuç kayda yazılır.");
            gang.Dispose();
        }

        [Test]
        public void Codec_RoundTrips_EmptyAndFullLedger()
        {
            var empty = SnapshotCodec.Decode(5, 6, new string[0], new byte[0], new int[0], new int[0]);
            Assert.AreEqual(5, empty.CleanBalance);
            Assert.IsEmpty(empty.Lines);

            var snapshot = new TreasurySnapshot(10, 20, new[] { new LedgerLine("a", MoneyKind.Dirty, 3, 1) });
            SnapshotCodec.Encode(snapshot, out var c, out var k, out var i, out var e);
            var back = SnapshotCodec.Decode(10, 20, c, k, i, e);
            Assert.AreEqual(snapshot.Lines[0], back.Lines[0]);
        }

        [Test]
        public void Day3_EndDuringGangFight_ReportsLossInHeadline()
        {
            var graph = CreateHost(lastCompletedDay: 2);
            var players = new[] { Host };
            using var gang = new GangDirector(new GangSettings("day3_harac", 3, "gang_arrives", "gang",
                harac: 600, fightLossTake: 900, decisionSeconds: 30f, fightTimeLimitSeconds: 90f,
                playerDownSeconds: 3f, hitsToKnockDownPlayer: 2), _bus, graph.Treasury, () => players);
            var settings = new AwardSettings(6, 3, 2, 1, 1, 3, 3, new[] { AwardIds.Brawler });
            using var tracker = new DayAwardsTracker(_bus, settings, () => players);

            Assert.IsTrue(graph.StartNextDay());
            graph.Tick(241f);
            Assert.IsTrue(gang.Refuse(Host));
            Assert.AreEqual(GangPhase.Fighting, gang.Phase);
            Assert.IsTrue(graph.RequestEndDay(Host));
            Assert.AreEqual(HeadlineKeys.GangLost, tracker.Last.HeadlineKey);
        }

        [Test]
        public void RandomEvents_AreAddedToTheDay_AndTheScriptedOneStays()
        {
            var random = new RandomEvents(new[] { new RandomEventOption("event.test", 2, 1f) }, new[] { 1f }, 0.1f, 0.3f, 20f);
            _graph = SessionGraph.CreateHost(_bus, new RunSeed(42), _economy, _suspicion, Plans(), Host, 2, randomEvents: random);
            // Olay her gün üst üste gelmez: 2. günde çıktıysa 3. günde yoktur; 4. günde yine vardır.
            Assert.IsTrue(_graph.StartNextDay());
            for (var i = 0; i < 600; i++)
            {
                _graph.Tick(1f);
            }

            Assert.IsTrue(_events.OfType<DayEventTriggered>().Any(e => e.EventId == "gang_arrives"));
            Assert.AreEqual(random.PickFor(3, new RunSeed(42)).Count, _events.OfType<DayEventTriggered>().Count(e => e.EventId == "event.test"));
        }
    }
}
