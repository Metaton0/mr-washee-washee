using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace MrWashee.Gang.Tests
{
    public sealed class GangSaveableTests
    {
        private static GangDirector NewDirector(EventBus bus) => new GangDirector(
            new GangSettings("day3_harac", 3, "gang_arrives", "gang", 600, 900, 30f, 90f, 3f, 2),
            bus, new Treasury(1500, bus, isAuthority: true), () => new List<PlayerId> { new PlayerId(1) });

        [Test]
        public void Capture_WritesTextIds()
        {
            var bus = new EventBus();
            var director = NewDirector(bus);
            director.Arrive();
            director.Refuse(new PlayerId(1));
            director.Tick(100f);

            var json = JObject.FromObject(new GangSaveable(director).Capture());

            Assert.AreEqual("fight_lost", (string)json["outcomes"]["day3_harac"]);
            Assert.AreEqual("gang", new GangSaveable(director).SaveKey);
        }

        [Test]
        public void RoundTrip_RestoresOutcome_AndEncounterDoesNotRepeat()
        {
            var bus = new EventBus();
            var source = NewDirector(bus);
            source.Arrive();
            source.Pay(new PlayerId(1));
            var token = JToken.Parse(JsonConvert.SerializeObject(new GangSaveable(source).Capture()));

            var target = NewDirector(new EventBus());
            new GangSaveable(target).Restore(token);

            Assert.AreEqual(GangOutcome.Paid, target.Outcomes["day3_harac"]);
            Assert.IsFalse(target.Arrive());
        }

        [Test]
        public void Restore_IgnoresUnknownAndMissing()
        {
            var director = NewDirector(new EventBus());
            var saveable = new GangSaveable(director);

            saveable.Restore(null);
            saveable.Restore(JToken.Parse("{\"outcomes\":{\"x\":\"weird\",\"y\":5},\"extra\":1}"));

            Assert.AreEqual(0, director.Outcomes.Count);
            Assert.IsTrue(director.Arrive());
        }

        [Test]
        public void OutcomeIds_AreFixed()
        {
            Assert.AreEqual("paid", GangOutcomeIds.ToId(GangOutcome.Paid));
            Assert.AreEqual("fight_won", GangOutcomeIds.ToId(GangOutcome.FightWon));
            Assert.AreEqual("fight_lost", GangOutcomeIds.ToId(GangOutcome.FightLost));
        }
    }
}
