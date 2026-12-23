using System;
using System.Collections.Generic;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Session.Tests
{
    /// <summary>Yaşlı adamın 4. gün sözü çetenin kayıtlı sonucundan seçilir (#161).</summary>
    public sealed class StoryFactReaderTests
    {
        private static readonly string[] Facts = { "gang.paid", "gang.fight_won", "gang.fight_lost", "gang.none" };

        [TestCase(GangOutcome.Paid, "gang.paid")]
        [TestCase(GangOutcome.FightWon, "gang.fight_won")]
        [TestCase(GangOutcome.FightLost, "gang.fight_lost")]
        public void Outcome_MakesExactlyOneFactTrue(GangOutcome outcome, string expected)
        {
            var outcomes = new Dictionary<string, GangOutcome> { ["day3_harac"] = outcome };
            CollectionAssert.AreEqual(new[] { expected }, Array.FindAll(Facts, f => StoryFactReader.IsTrue(f, outcomes)));
        }

        [Test]
        public void NoOutcome_IsNone()
        {
            CollectionAssert.AreEqual(new[] { "gang.none" }, Array.FindAll(Facts, f => StoryFactReader.IsTrue(f, null)));
        }

        [Test]
        public void UnknownFact_Throws() => Assert.Throws<ArgumentException>(() => StoryFactReader.IsTrue("x.y", null));
    }
}
