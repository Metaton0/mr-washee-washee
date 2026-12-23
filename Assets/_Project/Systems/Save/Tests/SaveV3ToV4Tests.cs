using System.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Save.Tests
{
    /// <summary>v3 → v4 (#155): eski kayıtta gazino büyüktü, arka bölüm açık yazılır; yeni oyun küçük başlar.</summary>
    public class SaveV3ToV4Tests
    {
        [Test]
        public void Migrate_V3_AddsCasinoBackAndKeepsOtherRooms()
        {
            var root = new JObject
            {
                ["saveVersion"] = 3,
                ["state"] = new JObject { ["venue"] = new JObject { ["rooms"] = new JArray("room.casino_ext") }, ["debt"] = new JObject() }
            };

            new SaveV3ToV4().Migrate(root);

            var rooms = (JArray)root["state"]["venue"]["rooms"];
            CollectionAssert.AreEqual(new[] { "room.casino_ext", "room.casino_back" }, rooms.ToObject<string[]>());
            Assert.IsNotNull(root["state"]["debt"], "diğer alanlara dokunulmaz");
        }

        [Test]
        public void Migrate_NoVenue_CreatesRoomsWithCasinoBack()
        {
            var root = new JObject { ["saveVersion"] = 3, ["state"] = new JObject() };

            new SaveV3ToV4().Migrate(root);

            CollectionAssert.AreEqual(new[] { "room.casino_back" }, root["state"]["venue"]["rooms"].ToObject<string[]>());
        }

        [Test]
        public void Migrate_AlreadyOpen_IsNotDuplicated()
        {
            var root = new JObject
            {
                ["saveVersion"] = 3,
                ["state"] = new JObject { ["venue"] = new JObject { ["rooms"] = new JArray("room.casino_back") } }
            };

            new SaveV3ToV4().Migrate(root);

            Assert.AreEqual(1, ((JArray)root["state"]["venue"]["rooms"]).Count);
        }

        [Test]
        public void FixtureV3_ReadsAsCurrentWithCasinoBackOpen()
        {
            var path = Path.Combine(Application.dataPath, "_Project/Systems/Save/Tests/Fixtures/save_v3.json");

            var result = SaveSerializer.Read(File.ReadAllText(path), SaveBuild.Full);

            Assert.AreEqual(SaveReadStatus.Ok, result.Status, result.Error);
            CollectionAssert.Contains(result.File.State["venue"]["rooms"].ToObject<string[]>(), "room.casino_back");
        }

        [Test]
        public void FixtureV4_SmallVenue_StaysSmall()
        {
            var path = Path.Combine(Application.dataPath, "_Project/Systems/Save/Tests/Fixtures/save_v4.json");

            var result = SaveSerializer.Read(File.ReadAllText(path), SaveBuild.Full);

            Assert.AreEqual(SaveReadStatus.Ok, result.Status, result.Error);
            CollectionAssert.AreEqual(new[] { SaveV5ToV6.LaundromatLeftRoom }, result.File.State["venue"]["rooms"].ToObject<string[]>(),
                "gazinonun arka bölümü kapalı kalır; yalnızca v5 → v6'nın odası eklenir");
        }
    }
}
