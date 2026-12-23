using System.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Save.Tests
{
    /// <summary>v5 → v6 (#155): eski kayıtta çamaşırhane baştan büyüktü, sol bölümü açık yazılır; yeni oyunda duvarla kapalı başlar.</summary>
    public class SaveV5ToV6Tests
    {
        private const string Left = "room.laundromat_left";

        [Test]
        public void Migrate_V5_OpensLeftSectionAndKeepsTheRest()
        {
            var root = new JObject
            {
                ["saveVersion"] = 5,
                ["state"] = new JObject
                {
                    ["venue"] = new JObject { ["rooms"] = new JArray("room.casino_back"), ["tierDefault"] = 1 },
                    ["debt"] = new JObject()
                }
            };

            new SaveV5ToV6().Migrate(root);

            CollectionAssert.AreEqual(new[] { "room.casino_back", Left }, root["state"]["venue"]["rooms"].ToObject<string[]>());
            Assert.AreEqual(1, (int)root["state"]["venue"]["tierDefault"]);
            Assert.IsNotNull(root["state"]["debt"], "diğer alanlara dokunulmaz");
        }

        [Test]
        public void Migrate_NoState_CreatesRooms()
        {
            var root = new JObject { ["saveVersion"] = 5 };

            new SaveV5ToV6().Migrate(root);

            CollectionAssert.AreEqual(new[] { Left }, root["state"]["venue"]["rooms"].ToObject<string[]>());
        }

        [Test]
        public void Migrate_AlreadyOpen_IsNotDuplicated()
        {
            var root = new JObject
            {
                ["saveVersion"] = 5,
                ["state"] = new JObject { ["venue"] = new JObject { ["rooms"] = new JArray(Left) } }
            };

            new SaveV5ToV6().Migrate(root);

            Assert.AreEqual(1, ((JArray)root["state"]["venue"]["rooms"]).Count);
        }

        [Test]
        public void FixtureV5_ReadsAsCurrentWithLeftSectionOpen()
        {
            var result = Read("save_v5.json");

            Assert.AreEqual(SaveReadStatus.Ok, result.Status, result.Error);
            CollectionAssert.Contains(result.File.State["venue"]["rooms"].ToObject<string[]>(), Left);
        }

        [Test]
        public void FixtureV6_WallStanding_StaysClosed()
        {
            var result = Read("save_v6.json");

            Assert.AreEqual(SaveReadStatus.Ok, result.Status, result.Error);
            CollectionAssert.AreEqual(new[] { "room.casino_back" }, result.File.State["venue"]["rooms"].ToObject<string[]>(),
                "v6 kaydına migration dokunmaz");
        }

        private static SaveReadResult Read(string name)
        {
            var path = Path.Combine(Application.dataPath, "_Project/Systems/Save/Tests/Fixtures", name);
            return SaveSerializer.Read(File.ReadAllText(path), SaveBuild.Full);
        }
    }
}
