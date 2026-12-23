using System.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Save.Tests
{
    /// <summary>v2 → v3 (#144): eski kayda varsayılan mafya borcu (haber yok, ödenemeyen yok) yazılır.</summary>
    public class SaveV2ToV3Tests
    {
        [Test]
        public void Migrate_V2WithoutDebt_AddsDefaultDebt()
        {
            var root = new JObject { ["saveVersion"] = 2, ["state"] = new JObject { ["venue"] = new JObject() } };

            new SaveV2ToV3().Migrate(root);

            var debt = (JObject)root["state"]["debt"];
            Assert.IsNotNull(debt);
            Assert.IsFalse((bool)debt["announced"]);
            Assert.AreEqual(0, (int)debt["strikes"]);
            Assert.IsFalse((bool)debt["lost"]);
            Assert.IsNotNull(root["state"]["venue"], "diğer alanlara dokunulmaz");
        }

        [Test]
        public void Migrate_ExistingDebt_IsLeftAsIs()
        {
            var root = new JObject { ["saveVersion"] = 2, ["state"] = new JObject { ["debt"] = new JObject { ["strikes"] = 1 } } };

            new SaveV2ToV3().Migrate(root);

            Assert.AreEqual(1, (int)root["state"]["debt"]["strikes"]);
        }

        [Test]
        public void FixtureV2_ReadsAsCurrentWithDefaultDebt()
        {
            var path = Path.Combine(Application.dataPath, "_Project/Systems/Save/Tests/Fixtures/save_v2.json");

            var result = SaveSerializer.Read(File.ReadAllText(path), SaveBuild.Full);

            Assert.AreEqual(SaveReadStatus.Ok, result.Status, result.Error);
            Assert.AreEqual(SaveFormat.CurrentVersion, result.File.SaveVersion);
            Assert.IsFalse((bool)result.File.State["debt"]["announced"]);
            Assert.AreEqual("room.casino_ext", (string)result.File.State["venue"]["rooms"][0]);
        }

        [Test]
        public void FixtureV3_KeepsStrikeAndPenalty()
        {
            var path = Path.Combine(Application.dataPath, "_Project/Systems/Save/Tests/Fixtures/save_v3.json");

            var result = SaveSerializer.Read(File.ReadAllText(path), SaveBuild.Full);

            Assert.AreEqual(SaveReadStatus.Ok, result.Status, result.Error);
            var debt = result.File.State["debt"];
            Assert.IsTrue((bool)debt["announced"]);
            Assert.AreEqual(1, (int)debt["strikes"]);
            Assert.AreEqual("machine_seized", (string)debt["penalty"]);
        }
    }
}
