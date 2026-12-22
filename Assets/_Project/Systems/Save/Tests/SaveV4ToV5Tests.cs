using System.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Save.Tests
{
    /// <summary>v4 → v5 (#156): eski kayıtta mekan Cozy'ydi, seviye 3 yazılır; yeni oyun köhne başlar.</summary>
    public class SaveV4ToV5Tests
    {
        [Test]
        public void Migrate_V4_WritesOldSaveTierAndKeepsRooms()
        {
            var root = new JObject
            {
                ["saveVersion"] = 4,
                ["state"] = new JObject { ["venue"] = new JObject { ["rooms"] = new JArray("room.casino_back") }, ["debt"] = new JObject() }
            };

            new SaveV4ToV5().Migrate(root);

            Assert.AreEqual(3, (int)root["state"]["venue"]["tierDefault"]);
            CollectionAssert.AreEqual(new[] { "room.casino_back" }, root["state"]["venue"]["rooms"].ToObject<string[]>());
            Assert.IsNotNull(root["state"]["debt"], "diğer alanlara dokunulmaz");
        }

        [Test]
        public void Migrate_NoState_CreatesVenueWithTier()
        {
            var root = new JObject { ["saveVersion"] = 4 };

            new SaveV4ToV5().Migrate(root);

            Assert.AreEqual(3, (int)root["state"]["venue"]["tierDefault"]);
        }

        [Test]
        public void Migrate_TierAlreadyWritten_IsKept()
        {
            var root = new JObject
            {
                ["saveVersion"] = 4,
                ["state"] = new JObject { ["venue"] = new JObject { ["tierDefault"] = 1 } }
            };

            new SaveV4ToV5().Migrate(root);

            Assert.AreEqual(1, (int)root["state"]["venue"]["tierDefault"]);
        }

        [Test]
        public void FixtureV4_ReadsAsCurrentWithCozyTier()
        {
            var result = Read("save_v4.json");

            Assert.AreEqual(SaveReadStatus.Ok, result.Status, result.Error);
            Assert.AreEqual(3, (int)result.File.State["venue"]["tierDefault"]);
        }

        [Test]
        public void FixtureV5_ShabbyVenue_StaysShabby()
        {
            var result = Read("save_v5.json");

            Assert.AreEqual(SaveReadStatus.Ok, result.Status, result.Error);
            Assert.AreEqual(1, (int)result.File.State["venue"]["tierDefault"], "v5 kaydına migration dokunmaz");
            Assert.AreEqual(2, (int)result.File.State["venue"]["tiers"]["item.counter"]);
        }

        private static SaveReadResult Read(string name)
        {
            var path = Path.Combine(Application.dataPath, "_Project/Systems/Save/Tests/Fixtures", name);
            return SaveSerializer.Read(File.ReadAllText(path), SaveBuild.Full);
        }
    }
}
