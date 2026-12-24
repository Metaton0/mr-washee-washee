using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;
using Newtonsoft.Json.Linq;

namespace MrWashee.Economy.Tests
{
    public class MafiaDebtTests
    {
        // docs/10 "Mafya vadesi": haber 5. gün, ilk vade 10. gün 3.000 ₺, her 5 günde ×1,5, kalan ×2, yaptırım 5 gün, 2. kez biter.
        private static DebtRules Docs() => new DebtRules(5, 10, 5, 3000, 1.5f, 2f, 5, 2);

        private EventBus _bus;
        private Treasury _treasury;
        private MafiaDebt _debt;
        private List<DebtAnnounced> _announced;
        private List<DebtSettled> _settled;
        private List<MafiaPenaltyStarted> _penalties;
        private List<MafiaPenaltyEnded> _penaltyEnds;
        private List<MafiaTookOver> _takeovers;
        private List<DebtStatusChanged> _statuses;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _treasury = new Treasury(0, _bus, true);
            _debt = new MafiaDebt(Docs(), _bus, _treasury, new System.Random(7), 1f);
            _announced = new List<DebtAnnounced>();
            _settled = new List<DebtSettled>();
            _penalties = new List<MafiaPenaltyStarted>();
            _penaltyEnds = new List<MafiaPenaltyEnded>();
            _takeovers = new List<MafiaTookOver>();
            _statuses = new List<DebtStatusChanged>();
            _bus.Subscribe<DebtAnnounced>(_announced.Add);
            _bus.Subscribe<DebtSettled>(_settled.Add);
            _bus.Subscribe<MafiaPenaltyStarted>(_penalties.Add);
            _bus.Subscribe<MafiaPenaltyEnded>(_penaltyEnds.Add);
            _bus.Subscribe<MafiaTookOver>(_takeovers.Add);
            _bus.Subscribe<DebtStatusChanged>(_statuses.Add);
        }

        [TearDown]
        public void TearDown() => _debt.Dispose();

        private void EndDays(int from, int to)
        {
            for (var day = from; day <= to; day++)
            {
                _bus.Publish(new DayEnded(day));
            }
        }

        // ---- Demo ----

        [Test]
        public void DemoDays1To4_NothingHappens()
        {
            EndDays(1, 4);

            Assert.IsFalse(_debt.Announced);
            Assert.AreEqual(0, _announced.Count + _settled.Count + _statuses.Count);
        }

        [Test]
        public void Day5End_AnnouncesFirstDueWithoutCharging()
        {
            _treasury.Earn(MoneyKind.Clean, 5000, "test");

            EndDays(1, 5);

            Assert.AreEqual(1, _announced.Count);
            Assert.AreEqual(10, _announced[0].DueDay);
            Assert.AreEqual(3000, _announced[0].Amount);
            Assert.AreEqual(5000, _treasury.CleanBalance, "haber ödeme istemez");
            Assert.AreEqual(0, _settled.Count);
            Assert.IsTrue(_statuses.Last().Announced);
        }

        // ---- Vade ----

        [Test]
        public void DueDay_EnoughClean_PaysInFullAndMovesToNextDue()
        {
            _treasury.Earn(MoneyKind.Clean, 4000, "test");

            EndDays(1, 10);

            Assert.AreEqual(1000, _treasury.CleanBalance);
            Assert.AreEqual(3000, _settled.Single().Paid);
            Assert.AreEqual(0, _settled.Single().Remaining);
            Assert.AreEqual(15, _debt.DueDay);
            Assert.AreEqual(4500, _debt.DueAmount, "ikinci vade ×1,5");
            Assert.AreEqual(0, _debt.Strikes);
            Assert.IsTrue(_treasury.GetLedger().Any(l => l.Category == MafiaDebt.Category && l.Expense == 3000));
        }

        [Test]
        public void DueDay_DirtyMoneyDoesNotCount()
        {
            _treasury.Earn(MoneyKind.Clean, 1000, "test");
            _treasury.Earn(MoneyKind.Dirty, 9000, "test");

            EndDays(1, 10);

            Assert.AreEqual(1000, _settled.Single().Paid);
            Assert.AreEqual(9000, _treasury.DirtyBalance);
        }

        [Test]
        public void DueDay_Short_TakesWhatIsThereDoublesRestAndStartsPenalty()
        {
            _treasury.Earn(MoneyKind.Clean, 1000, "test");

            EndDays(1, 10);

            Assert.AreEqual(0, _treasury.CleanBalance);
            Assert.AreEqual(2000, _settled.Single().Remaining);
            Assert.AreEqual(1, _debt.Strikes);
            Assert.AreEqual(4000, _debt.Carry, "kalan ×2");
            Assert.AreEqual(4500 + 4000, _debt.DueAmount, "sonraki vade: taban + kalan ×2");
            Assert.AreEqual(1, _penalties.Count);
            Assert.AreNotEqual(MafiaPenaltyKind.None, _penalties[0].Kind);
            Assert.AreEqual(15, _penalties[0].UntilDay);
            Assert.AreEqual(0, _takeovers.Count);
        }

        [Test]
        public void Penalty_EndsAfterPenaltyDays()
        {
            EndDays(1, 10);
            var kind = _debt.Penalty;

            EndDays(11, 14);
            Assert.AreEqual(kind, _debt.Penalty, "5 gün sürer");

            _treasury.Earn(MoneyKind.Clean, 100000, "test");
            EndDays(15, 15);

            Assert.AreEqual(MafiaPenaltyKind.None, _debt.Penalty);
            Assert.AreEqual(kind, _penaltyEnds.Single().Kind);
        }

        [Test]
        public void SecondUnpaidDue_MafiaTakesOverAndStops()
        {
            EndDays(1, 15);

            Assert.AreEqual(1, _takeovers.Count);
            Assert.AreEqual(15, _takeovers[0].DayNumber);
            Assert.IsTrue(_debt.Lost);

            EndDays(16, 30);
            Assert.AreEqual(1, _takeovers.Count, "oyun bittikten sonra başka vade yok");
            Assert.AreEqual(2, _settled.Count);
        }

        [Test]
        public void UnpaidThenPaid_ThenUnpaidAgain_SecondStrikeLoses()
        {
            EndDays(1, 10);
            _treasury.Earn(MoneyKind.Clean, 10500, "test"); // 4.500 taban + 6.000 (3.000 kalan ×2)
            EndDays(11, 15);
            Assert.AreEqual(1, _debt.Strikes);
            Assert.IsFalse(_debt.Lost);

            EndDays(16, 20);

            Assert.IsTrue(_debt.Lost, "ödenemeyen vadeler arka arkaya olmasa da sayılır");
        }

        // ---- Oyuncu sayısı ----

        [TestCase(1f, 3000)]
        [TestCase(0.5f, 1500)]
        [TestCase(0.65f, 1950)]
        public void PlayerScale_ScalesDueAmount(float scale, int expected)
        {
            using (var debt = new MafiaDebt(Docs(), new EventBus(), new Treasury(0, new EventBus(), true), new System.Random(1), scale))
            {
                Assert.AreEqual(expected, debt.DueAmount);
            }
        }

        [Test]
        public void Rules_GrowthByIndex_MatchesDocs()
        {
            var rules = Docs();

            Assert.AreEqual(3000, rules.BaseAmount(0, 1f));
            Assert.AreEqual(4500, rules.BaseAmount(1, 1f));
            Assert.AreEqual(6750, rules.BaseAmount(2, 1f));
            Assert.AreEqual(20, rules.DueDay(2));
        }

        // ---- Kayıt ----

        [Test]
        public void Saveable_RoundTrip_KeepsStrikeCarryAndPenalty()
        {
            _treasury.Earn(MoneyKind.Clean, 1000, "test");
            EndDays(1, 10);
            var json = JObject.FromObject(new DebtSaveable(_debt).Capture());

            using (var restored = new MafiaDebt(Docs(), new EventBus(), new Treasury(0, new EventBus(), true), new System.Random(1), 1f))
            {
                new DebtSaveable(restored).Restore(JToken.Parse(json.ToString()));

                Assert.IsTrue(restored.Announced);
                Assert.AreEqual(1, restored.DueIndex);
                Assert.AreEqual(4000, restored.Carry);
                Assert.AreEqual(1, restored.Strikes);
                Assert.AreEqual(_debt.Penalty, restored.Penalty);
                Assert.AreEqual(15, restored.PenaltyUntilDay);
                Assert.AreEqual(_debt.DueAmount, restored.DueAmount);
            }
        }

        [Test]
        public void Saveable_WritesPenaltyAsTextId()
        {
            EndDays(1, 10);

            var json = JObject.FromObject(new DebtSaveable(_debt).Capture());

            CollectionAssert.Contains(new[] { DebtSaveable.RoomLocked, DebtSaveable.MachineSeized }, (string)json["penalty"]);
        }

        [Test]
        public void Saveable_RestoreLost_ShowsTakeOverAgain()
        {
            var state = JObject.Parse("{\"announced\":true,\"index\":2,\"carry\":0,\"strikes\":2,\"lost\":true,\"penalty\":\"\",\"penaltyUntil\":0}");

            new DebtSaveable(_debt).Restore(state);

            Assert.IsTrue(_debt.Lost);
            Assert.AreEqual(1, _takeovers.Count);
        }

        [Test]
        public void Saveable_RestoreMissing_StartsFresh()
        {
            EndDays(1, 10);

            new DebtSaveable(_debt).Restore(null);

            Assert.IsFalse(_debt.Announced);
            Assert.AreEqual(0, _debt.Strikes);
            Assert.AreEqual(10, _debt.DueDay);
        }

        [TestCase(3000, 0, 0)]
        [TestCase(1000, 4000, 1)]
        public void DebtSettled_SubscriberSeesNextDue(int funds, int carry, int strikes)
        {
            _treasury.Earn(MoneyKind.Clean, funds, "test");
            _bus.Subscribe<DebtSettled>(_ =>
            {
                Assert.AreEqual(15, _debt.DueDay);
                Assert.AreEqual(carry, _debt.Carry);
                Assert.AreEqual(strikes, _debt.Strikes);
            });
            EndDays(1, 10);
            Assert.AreEqual(1, _settled.Count);
        }
    }
}
