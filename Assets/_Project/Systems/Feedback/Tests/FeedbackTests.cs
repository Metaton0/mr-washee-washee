using System.Collections.Generic;
using System.Linq;
using MrWashee.Audio;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Feedback.Tests
{
    public sealed class FeedbackTests
    {
        private const float Merge = 0.3f;
        private static readonly StepSettings Steps = new StepSettings { WalkStride = 0.8f, RunStride = 1.2f, RunSpeed = 4.5f, MinSpeed = 0.3f, MaxJump = 1.5f };

        private readonly List<FeedbackSignal> _shown = new List<FeedbackSignal>();
        private EventBus _bus;
        private FeedbackFeed _feed;

        [SetUp]
        public void SetUp()
        {
            _shown.Clear();
            _bus = new EventBus();
            _feed = new FeedbackFeed(_bus, Merge, new[] { "sync" }, _shown.Add);
        }

        [TearDown]
        public void TearDown() => _feed.Dispose();

        private void Money(MoneyKind kind, int delta, string category = "tip") => _bus.Publish(new MoneyChanged(kind, delta, category, 0, 0));

        [Test]
        public void Money_InQuickSuccession_IsShownOnceWithTheTotal()
        {
            Money(MoneyKind.Dirty, 10);
            Money(MoneyKind.Dirty, 25);
            Assert.IsEmpty(_shown);

            _feed.Tick(Merge);

            Assert.AreEqual(1, _shown.Count);
            Assert.AreEqual(FeedbackCue.DirtyIncome, _shown[0].Cue);
            Assert.AreEqual(35, _shown[0].Amount);
        }

        [Test]
        public void Money_GainAndLoss_AreShownSeparately()
        {
            Money(MoneyKind.Clean, 40);
            Money(MoneyKind.Clean, -100);
            _feed.Tick(Merge);

            CollectionAssert.AreEquivalent(new[] { FeedbackCue.CleanIncome, FeedbackCue.MoneyLost }, _shown.Select(s => s.Cue));
            Assert.AreEqual(-100, _shown.Single(s => s.Cue == FeedbackCue.MoneyLost).Amount);
        }

        [Test]
        public void Money_SilentCategory_IsNotShown()
        {
            Money(MoneyKind.Clean, 500, "sync");
            _feed.Tick(Merge);

            Assert.IsEmpty(_shown);
        }

        [Test]
        public void Feed_AfterDispose_IsSilent()
        {
            _feed.Dispose();
            _bus.Publish(new DayStarted(1));

            Assert.IsEmpty(_shown);
        }

        [Test]
        public void EndDayRequest_RingsAtTheCounter()
        {
            _bus.Publish(new DayEndAsked(new PlayerId(2)));

            Assert.AreEqual(FeedbackCue.DayEndAsked, _shown.Single().Cue);
            Assert.AreEqual(FeedbackPlace.Counter, _shown.Single().Place);
        }

        [Test]
        public void Machine_KeepsItsIndex()
        {
            _bus.Publish(new MachineBroke(3));

            Assert.AreEqual(FeedbackPlace.Machine, _shown[0].Place);
            Assert.AreEqual(3, _shown[0].Id);
        }

        private static int CountSteps(float speed, float seconds)
        {
            const float dt = 0.02f;
            var steps = new Footsteps();
            var count = 0;
            for (var t = 0f; t < seconds; t += dt)
            {
                if (steps.Advance(new Vector3(0f, 0f, speed * t), dt, Steps))
                {
                    count++;
                }
            }

            return count;
        }

        [Test]
        public void Steps_FollowDistance_AndRunningTakesLongerStrides()
        {
            Assert.AreEqual(4, CountSteps(1.6f, 2.1f)); // 3,36 m / 0,8 m
            Assert.AreEqual(5, CountSteps(6f, 1.05f)); // 6,3 m / 1,2 m
            Assert.AreEqual(0, CountSteps(0.1f, 20f));
        }

        [Test]
        public void Steps_TeleportIsSilent()
        {
            var steps = new Footsteps();
            steps.Advance(Vector3.zero, 0.02f, Steps);

            Assert.IsFalse(steps.Advance(new Vector3(9f, 0f, 0f), 0.02f, Steps));
        }

        [TestCase("Bir çay alayım.", 5)]
        [TestCase("Hm.", 1)]
        [TestCase("", 1)]
        [TestCase("<b>aa</b>", 2)]
        [TestCase("aaaaaaaaaaaaaaaaaaaa", 12)]
        public void Babble_CountsVowels(string text, int expected) => Assert.AreEqual(expected, Babble.Syllables(text, 12));

        [Test]
        public void Babble_VoiceIsStableAndInRange()
        {
            for (var seed = -50; seed < 50; seed++)
            {
                var voice = Babble.Voice(seed, 0.7f, 1.5f);
                Assert.AreEqual(voice, Babble.Voice(seed, 0.7f, 1.5f));
                Assert.That(voice, Is.InRange(0.7f, 1.5f));
            }
        }

        [Test]
        public void Babble_QuestionRises_StatementFalls()
        {
            Assert.Greater(Babble.Melody(9, 10, true), Babble.Melody(9, 10, false));
            Assert.IsTrue(Babble.IsQuestion("Arkada ne var? "));
            Assert.IsFalse(Babble.IsQuestion("Arkada bir şey yok."));
        }

        [Test]
        public void Label_ShowsSignAndCurrency()
        {
            Assert.AreEqual("+40 ₺", FeedbackView.Format(40));
            Assert.AreEqual("−120 ₺", FeedbackView.Format(-120));
        }

        [Test]
        public void Assets_EveryCueHasALookAndEverySoundHasClips()
        {
            var config = AssetDatabase.LoadAssetAtPath<FeedbackConfig>("Assets/_Project/Systems/Feedback/Data/FeedbackConfig.asset");
            var bank = AssetDatabase.LoadAssetAtPath<SfxBank>("Assets/_Project/Audio/Sfx/SfxBank.asset");
            Assert.IsNotNull(config);
            Assert.IsNotNull(bank);
            foreach (FeedbackCue cue in System.Enum.GetValues(typeof(FeedbackCue)))
            {
                if (cue == FeedbackCue.None)
                {
                    continue;
                }

                var look = config.Look(cue);
                Assert.IsNotNull(look, cue.ToString());
                Assert.IsTrue(bank.TryGet(look.Sound, out _), look.Sound);
            }

            foreach (var entry in bank.Entries)
            {
                Assert.IsNotEmpty(entry.Clips, entry.Id);
                CollectionAssert.AllItemsAreNotNull(entry.Clips, entry.Id);
            }

            foreach (var id in new[] { "step_tile", "step_carpet", "punch", "body_fall", "whistle", "swing", "card", "chips", "win", "lose", "babble", "cabinet", "ui_click" })
            {
                Assert.IsTrue(bank.TryGet(id, out _), id);
            }
        }
    }
}
