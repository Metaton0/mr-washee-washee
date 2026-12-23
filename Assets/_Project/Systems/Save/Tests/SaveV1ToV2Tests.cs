using System.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Save.Tests
{
    /// <summary>v1 → v2 (#143): eski kayda varsayılan mekan (oda yok, yerleşim yok, eşya yok) yazılır.</summary>
    public class SaveV1ToV2Tests
    {
        [Test]
        public void Migrate_V1WithoutVenue_AddsEmptyVenue()
        {
            var root = new JObject { ["saveVersion"] = 1, ["state"] = new JObject { ["economy"] = new JObject { ["clean"] = 10 } } };

            new SaveV1ToV2().Migrate(root);

            var venue = (JObject)root["state"]["venue"];
            Assert.IsNotNull(venue);
            Assert.AreEqual(0, ((JArray)venue["rooms"]).Count);
            Assert.AreEqual(0, ((JArray)venue["placements"]).Count);
            Assert.AreEqual(0, ((JArray)venue["inventory"]).Count);
            Assert.AreEqual(10, (int)root["state"]["economy"]["clean"], "diğer alanlara dokunulmaz");
        }

        [Test]
        public void Migrate_ExistingVenue_IsLeftAsIs()
        {
            var venue = new JObject { ["rooms"] = new JArray("room.casino_ext") };
            var root = new JObject { ["saveVersion"] = 1, ["state"] = new JObject { ["venue"] = venue } };

            new SaveV1ToV2().Migrate(root);

            Assert.AreEqual("room.casino_ext", (string)root["state"]["venue"]["rooms"][0]);
        }

        [Test]
        public void Migrate_MissingState_CreatesStateWithVenue()
        {
            var root = new JObject { ["saveVersion"] = 1 };

            new SaveV1ToV2().Migrate(root);

            Assert.IsNotNull(root["state"]["venue"]);
        }

        [Test]
        public void FixtureV1_ReadsAsCurrentWithEmptyVenue()
        {
            var path = Path.Combine(Application.dataPath, "_Project/Systems/Save/Tests/Fixtures/save_v1.json");

            var result = SaveSerializer.Read(File.ReadAllText(path), SaveBuild.Full);

            Assert.AreEqual(SaveReadStatus.Ok, result.Status, result.Error);
            Assert.AreEqual(SaveFormat.CurrentVersion, result.File.SaveVersion);
            Assert.IsNotNull(result.File.State["venue"]);
            Assert.AreEqual(1350, (int)result.File.State["economy"]["clean"]);
        }

        [Test]
        public void FixtureV2_KeepsOpenedRoomAndPlacement()
        {
            var path = Path.Combine(Application.dataPath, "_Project/Systems/Save/Tests/Fixtures/save_v2.json");

            var result = SaveSerializer.Read(File.ReadAllText(path), SaveBuild.Full);

            Assert.AreEqual(SaveReadStatus.Ok, result.Status, result.Error);
            var venue = result.File.State["venue"];
            Assert.AreEqual("room.casino_ext", (string)venue["rooms"][0]);
            Assert.AreEqual("stool", (string)venue["placements"][0]["item"]);
            Assert.AreEqual("stool", (string)venue["inventory"][0]);
        }
    }
}
