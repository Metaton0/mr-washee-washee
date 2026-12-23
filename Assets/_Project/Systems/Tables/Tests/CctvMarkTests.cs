using System.Collections.Generic;
using System.Linq;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Tables.Tests
{
    /// <summary>CCTV'den işaretleme (#23, docs/11): kameradan görülen işaret 6 sn içinde işaretlenir, 20 sn sürer.</summary>
    public class CctvMarkTests
    {
        private const float SightWindow = 6f;
        private const float MarkSeconds = 20f;

        private static readonly PlayerId Spotter = new PlayerId(1);
        private static readonly PlayerId Brawler = new PlayerId(2);
        private static readonly CheatMethod Sleeve = new CheatMethod("sleeve_card", false, 1f);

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
        private CasinoTables _tables;
        private TableCheating _cheating;
        private List<CheaterMarkChanged> _marks;
        private List<CheaterCaught> _caught;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            var treasury = new Treasury(1500, _bus, isAuthority: true);
            _tables = new CasinoTables(new TableRules(2, 3, 4, 10f, 5, 0.5f), _bus, treasury, isAuthority: true);
            var roles = new FakeRoles();
            roles.Roles[Spotter] = RoleId.CheatSpotter;
            roles.Roles[Brawler] = RoleId.Brawler;
            var rules = new CheatingRules(new[] { Sleeve }, 1, new[] { "regular" }, 3, 1f, 0.5f, "cheater_arrives",
                8f, 15f, 1.5f, 0.5f, 2f, 4f, 6f, 20f, 50, 150);
            _cheating = new TableCheating(rules, _bus, _tables, treasury, roles, new RunSeed(7));
            _marks = new List<CheaterMarkChanged>();
            _caught = new List<CheaterCaught>();
            _bus.Subscribe<CheaterMarkChanged>(_marks.Add);
            _bus.Subscribe<CheaterCaught>(_caught.Add);
            _bus.Publish(new DayStarted(3));
            _bus.Publish(new CustomerRouted(1, "regular", CustomerDestination.Casino, selfService: false));
            Assert.IsTrue(_cheating.IsCheater(1));
        }

        [TearDown]
        public void TearDown()
        {
            _cheating.Dispose();
            _tables.Dispose();
        }

        private void AdvanceUntilSign()
        {
            for (var i = 0; i < 1000 && !_cheating.IsSignActive(1); i++)
            {
                _cheating.Tick(0.1f);
            }

            Assert.IsTrue(_cheating.IsSignActive(1));
        }

        [Test]
        public void Mark_WithoutCameraSighting_Fails()
        {
            Assert.IsFalse(_cheating.TryMark(1, SightWindow, MarkSeconds));
            Assert.IsEmpty(_marks);
        }

        [Test]
        public void CameraSighting_WhenSignOff_IsNotRecorded()
        {
            Assert.IsFalse(_cheating.RecordCameraSighting(1));
            Assert.IsFalse(_cheating.TryMark(1, SightWindow, MarkSeconds));
        }

        [Test]
        public void Mark_WithinWindowAfterSighting_Succeeds_AndPublishes()
        {
            AdvanceUntilSign();
            Assert.IsTrue(_cheating.RecordCameraSighting(1));
            _cheating.Tick(SightWindow - 0.5f);

            Assert.IsTrue(_cheating.TryMark(1, SightWindow, MarkSeconds));
            Assert.IsTrue(_cheating.IsMarked(1));
            Assert.AreEqual(1, _marks.Count);
            Assert.IsTrue(_marks[0].Marked);
            Assert.AreEqual(0, _marks[0].TableIndex);
        }

        [Test]
        public void Mark_AfterWindow_Fails()
        {
            AdvanceUntilSign();
            _cheating.RecordCameraSighting(1);
            _cheating.Tick(SightWindow + 0.5f);

            Assert.IsFalse(_cheating.TryMark(1, SightWindow, MarkSeconds));
        }

        [Test]
        public void Mark_OnInnocent_Fails()
        {
            _bus.Publish(new CustomerRouted(2, "tourist", CustomerDestination.Casino, selfService: false));
            Assert.IsFalse(_cheating.IsCheater(2));
            Assert.IsFalse(_cheating.TryMark(2, SightWindow, MarkSeconds));
        }

        [Test]
        public void Marked_AnyPlayerCanCatch_WithoutOwnSighting()
        {
            AdvanceUntilSign();
            _cheating.RecordCameraSighting(1);
            _cheating.TryMark(1, SightWindow, MarkSeconds);
            _cheating.Tick(10f);

            var result = _cheating.Accuse(Brawler, 1);

            Assert.AreEqual(CheatAccusationResult.Caught, result);
            Assert.AreEqual(1, _caught.Count);
            Assert.IsFalse(_cheating.IsMarked(1));
            Assert.IsFalse(_marks.Last().Marked);
        }

        [Test]
        public void Unmarked_NonSpotterMayAccuse_ButNeedsOwnSighting()
        {
            Assert.AreEqual(CheatAccusationResult.Denied, _cheating.Accuse(Brawler, 1), "Rol kilidi yok (docs/02); görmeden yakalanmaz.");
        }

        [Test]
        public void Mark_ExpiresAfterDuration()
        {
            AdvanceUntilSign();
            _cheating.RecordCameraSighting(1);
            _cheating.TryMark(1, SightWindow, MarkSeconds);

            _cheating.Tick(MarkSeconds + 0.1f);

            Assert.IsFalse(_cheating.IsMarked(1));
            Assert.IsFalse(_marks.Last().Marked);
            Assert.AreEqual(CheatAccusationResult.Denied, _cheating.Accuse(Brawler, 1));
        }

        [Test]
        public void Mark_EndsWhenCheaterLeaves()
        {
            AdvanceUntilSign();
            _cheating.RecordCameraSighting(1);
            _cheating.TryMark(1, SightWindow, MarkSeconds);

            _bus.Publish(new CustomerLeft(1, "regular", CustomerLeaveReason.Served, 50f));

            Assert.IsFalse(_cheating.IsMarked(1));
            Assert.IsFalse(_marks.Last().Marked);
        }
    }
}
