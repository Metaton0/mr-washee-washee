using System;
using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace MrWashee.OldMan.Tests
{
    public class OldManDirectorTests
    {
        private static readonly PlayerId Player = new PlayerId(7);

        private EventBus _bus;
        private OldManDirector _director;
        private List<string> _log;
        private List<KeysHandedOver> _keys;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _log = new List<string>();
            _keys = new List<KeysHandedOver>();
            _bus.Subscribe<OldManArrived>(e => _log.Add("arrived:" + e.VisitId));
            _bus.Subscribe<OldManSpoke>(e => _log.Add("spoke:" + e.LineKey));
            _bus.Subscribe<OldManNoteAdded>(e => _log.Add("note:" + e.NoteKey));
            _bus.Subscribe<OldManLeft>(e => _log.Add("left:" + e.VisitId));
            _bus.Subscribe<KeysHandedOver>(e =>
            {
                _keys.Add(e);
                _log.Add("keys:" + e.VisitId);
            });
        }

        [TearDown]
        public void TearDown() => _director?.Dispose();

        private static OldManVisitSpec Keys() => new OldManVisitSpec(
            "day1_keys", 1, null, new[] { "oldman.keys.line1", "oldman.keys.line2" }, "oldman.note.day1", givesKeys: true);

        private static OldManVisitSpec Hint(string id = "day3_hint", int day = 3, string eventId = "oldman_hint", string note = "oldman.note.day3") =>
            new OldManVisitSpec(id, day, eventId, new[] { "oldman.hint.line1" }, note, givesKeys: false);

        private OldManDirector Director(params OldManVisitSpec[] visits) => _director = new OldManDirector(visits, _bus);

        [Test]
        public void DayStart_ArrivesAndSaysFirstLine()
        {
            var director = Director(Keys());

            _bus.Publish(new DayStarted(1));

            Assert.IsTrue(director.IsVisiting);
            Assert.AreEqual("day1_keys", director.ActiveVisitId);
            Assert.AreEqual("oldman.keys.line1", director.ActiveLineKey);
            CollectionAssert.AreEqual(new[] { "arrived:day1_keys", "spoke:oldman.keys.line1" }, _log);
        }

        [Test]
        public void ConditionalVisits_OnlyTheTrueOneArrives()
        {
            OldManVisitSpec Visit(string id, string fact) =>
                new OldManVisitSpec(id, 4, null, new[] { "oldman.hint.line1" }, null, false, fact);

            var truth = StoryFacts.GangPaid;
            _director = new OldManDirector(
                new[] { Visit("won", StoryFacts.GangFightWon), Visit("paid", StoryFacts.GangPaid) }, _bus, 0f, f => f == truth);

            _bus.Publish(new DayStarted(4));

            CollectionAssert.AreEqual(new[] { "arrived:paid", "spoke:oldman.hint.line1" }, _log);
        }

        [Test]
        public void ConditionalVisit_WithoutFactSource_DoesNotArrive()
        {
            var director = Director(new OldManVisitSpec("x", 4, null, new[] { "oldman.hint.line1" }, null, false, StoryFacts.GangNone));

            _bus.Publish(new DayStarted(4));

            Assert.IsFalse(director.IsVisiting);
        }

        [Test]
        public void OtherDay_DoesNotArrive()
        {
            var director = Director(Keys());

            _bus.Publish(new DayStarted(2));

            Assert.IsFalse(director.IsVisiting);
            Assert.IsEmpty(_log);
        }

        [Test]
        public void Talk_AdvancesLines_ThenHandsKeysAndLeaves()
        {
            var director = Director(Keys());
            _bus.Publish(new DayStarted(1));
            _log.Clear();

            Assert.IsTrue(director.Talk(Player));
            Assert.AreEqual("oldman.keys.line2", director.ActiveLineKey);

            Assert.IsTrue(director.Talk(Player));

            Assert.IsFalse(director.IsVisiting);
            CollectionAssert.AreEqual(
                new[] { "spoke:oldman.keys.line2", "keys:day1_keys", "note:oldman.note.day1", "left:day1_keys" }, _log);
            Assert.AreEqual(Player, _keys[0].Receiver);
            Assert.IsTrue(_keys[0].FromConversation);
            CollectionAssert.AreEqual(new[] { "oldman.note.day1" }, director.Notes);
        }

        [Test]
        public void KeyVisit_HoldsTheOpening_UntilHeLeaves()
        {
            var director = Director(Keys());
            Assert.IsFalse(director.HoldsOpening);

            _bus.Publish(new DayStarted(1));
            Assert.IsTrue(director.HoldsOpening, "Kimse konuşmadı.");

            director.Talk(Player);
            Assert.IsTrue(director.HoldsOpening, "Son cümleyi söyledi ama daha gitmedi.");

            director.Talk(Player);
            Assert.IsFalse(director.IsVisiting);
            Assert.IsTrue(director.HoldsOpening, "Anahtarları verdi, kapıya yürüyor.");

            director.ReportGone();
            Assert.IsFalse(director.HoldsOpening);
        }

        [Test]
        public void OpeningHold_EndsWithTheDay_AndHintsOrFinishedVisitsNeverHold()
        {
            var director = Director(Keys(), Hint(day: 2, eventId: null));
            _bus.Publish(new DayStarted(1));
            _bus.Publish(new DayEnded(1));
            Assert.IsFalse(director.HoldsOpening);

            _bus.Publish(new DayStarted(2));
            Assert.IsTrue(director.IsVisiting);
            Assert.IsFalse(director.HoldsOpening, "İpucu ziyareti günü bekletmez.");

            director.Restore(new[] { "day1_keys", "day3_hint" }, null);
            _bus.Publish(new DayEnded(2));
            _bus.Publish(new DayStarted(1));
            Assert.IsFalse(director.HoldsOpening, "Kayıtta anahtarlar alınmış.");
        }

        [Test]
        public void Talk_WithoutVisit_ReturnsFalse()
        {
            var director = Director(Keys());

            Assert.IsFalse(director.Talk(Player));
        }

        [Test]
        public void DayEvent_BringsHintVisit()
        {
            var director = Director(Hint());
            _bus.Publish(new DayStarted(3));
            Assert.IsFalse(director.IsVisiting, "Olaylı ziyaret gün başında gelmez.");

            _bus.Publish(new DayEventTriggered(3, "oldman_hint"));

            Assert.AreEqual("day3_hint", director.ActiveVisitId);
        }

        [Test]
        public void DayEvent_OnWrongDay_IsIgnored()
        {
            var director = Director(Hint());

            _bus.Publish(new DayEventTriggered(4, "oldman_hint"));

            Assert.IsFalse(director.IsVisiting);
        }

        [Test]
        public void DayEvent_WithoutDay_ArrivesAnyDay()
        {
            var director = Director(Hint(day: 0));

            _bus.Publish(new DayEventTriggered(5, "oldman_hint"));

            Assert.IsTrue(director.IsVisiting);
        }

        [Test]
        public void CompletedVisit_DoesNotComeBack()
        {
            var director = Director(Hint(day: 0));
            _bus.Publish(new DayEventTriggered(2, "oldman_hint"));
            director.Talk(Player);
            _log.Clear();

            _bus.Publish(new DayEventTriggered(3, "oldman_hint"));

            Assert.IsFalse(director.IsVisiting);
            Assert.IsEmpty(_log);
        }

        [Test]
        public void SecondVisit_WaitsForFirstToFinish()
        {
            var director = Director(Keys(), Hint("day1_hint", 1, "oldman_hint", null));
            _bus.Publish(new DayStarted(1));

            _bus.Publish(new DayEventTriggered(1, "oldman_hint"));
            Assert.AreEqual("day1_keys", director.ActiveVisitId);

            director.Talk(Player);
            director.Talk(Player);

            Assert.AreEqual("day1_hint", director.ActiveVisitId);
        }

        [Test]
        public void DayEnd_FinishesUnfinishedVisit_KeysAndNoteStillGiven()
        {
            var director = Director(Keys());
            _bus.Publish(new DayStarted(1));

            _bus.Publish(new DayEnded(1));

            Assert.IsFalse(director.IsVisiting);
            Assert.AreEqual(1, _keys.Count);
            Assert.IsFalse(_keys[0].FromConversation);
            CollectionAssert.Contains(director.CompletedVisitIds.ToList(), "day1_keys");
            CollectionAssert.AreEqual(new[] { "oldman.note.day1" }, director.Notes);
        }

        [Test]
        public void DuplicateVisitIds_AreRejected()
        {
            Assert.Throws<ArgumentException>(() => new OldManDirector(new[] { Keys(), Keys() }, _bus));
        }

        [Test]
        public void Spec_RejectsInvalidData()
        {
            Assert.Throws<ArgumentException>(() => new OldManVisitSpec("", 1, null, new[] { "oldman.a.b" }, null, false));
            Assert.Throws<ArgumentException>(() => new OldManVisitSpec("x", 0, null, new[] { "oldman.a.b" }, null, false));
            Assert.Throws<ArgumentException>(() => new OldManVisitSpec("x", 1, null, new string[0], null, false));
            Assert.Throws<ArgumentException>(() => new OldManVisitSpec("x", 1, null, new[] { "Not A Key" }, null, false));
            Assert.Throws<ArgumentException>(() => new OldManVisitSpec("x", 1, null, new[] { "oldman.a.b" }, "bad", false));
        }

        [Test]
        public void Saveable_RoundTrip_KeepsCompletedVisitsAndNotes()
        {
            var director = Director(Keys());
            _bus.Publish(new DayStarted(1));
            director.Talk(Player);
            director.Talk(Player);
            var state = JToken.FromObject(new OldManSaveable(director).Capture());
            director.Dispose();

            var restoredBus = new EventBus();
            using (var restored = new OldManDirector(new[] { Keys() }, restoredBus))
            {
                var saveable = new OldManSaveable(restored);
                saveable.Restore(state);

                Assert.AreEqual("oldman", saveable.SaveKey);
                CollectionAssert.AreEqual(new[] { "oldman.note.day1" }, restored.Notes);
                restoredBus.Publish(new DayStarted(1));
                Assert.IsFalse(restored.IsVisiting, "Bitmiş ziyaret kayıttan sonra tekrar gelmez.");
            }
        }

        [Test]
        public void Saveable_IgnoresBadState()
        {
            var director = Director(Keys());

            new OldManSaveable(director).Restore(JToken.Parse("{\"completedVisits\": 5, \"notes\": [1, \"oldman.note.day1\"]}"));

            Assert.IsEmpty(director.CompletedVisitIds);
            CollectionAssert.AreEqual(new[] { "oldman.note.day1" }, director.Notes);
        }
    
        [Test]
        public void Talk_IgnoredUntilLineShownLongEnough()
        {
            _director = new OldManDirector(new[] { Keys() }, _bus, minLineSeconds: 0.5f);
            _bus.Publish(new DayStarted(1));
            Assert.AreEqual(0, _director.ActiveLineIndex);

            Assert.IsFalse(_director.Talk(new PlayerId(1)), "Cümle yeni söylendi.");
            _director.Tick(0.6f);
            Assert.IsTrue(_director.Talk(new PlayerId(1)));
            Assert.IsFalse(_director.Talk(new PlayerId(2)), "Aynı anda ikinci basış cümleyi atlatmaz.");
            Assert.AreEqual(1, _director.ActiveLineIndex);
        }
}
}
