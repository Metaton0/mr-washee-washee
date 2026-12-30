using System;
using System.IO;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Save.Tests
{
    public class SaveMigratorTests
    {
        /// <summary>v1 → v2 örneği: economy.clean alanını economy.cleanMoney'ye taşır.</summary>
        private sealed class RenameCleanV1ToV2 : ISaveMigration
        {
            public int FromVersion => 1;

            public void Migrate(JObject root)
            {
                var economy = (JObject)root["state"]?["economy"];
                if (economy != null && economy.TryGetValue("clean", out var clean))
                {
                    economy.Remove("clean");
                    economy["cleanMoney"] = clean;
                }
            }
        }

        private sealed class AddFlagV2ToV3 : ISaveMigration
        {
            public int FromVersion => 2;

            public void Migrate(JObject root) => root["state"]["flags"] = new JObject { ["migrated"] = true };
        }

        private static JObject V1() => new JObject
        {
            ["saveVersion"] = 1,
            ["state"] = new JObject { ["economy"] = new JObject { ["clean"] = 1500 } },
        };

        [Test]
        public void Migrate_AtCurrentVersion_DoesNothing()
        {
            var migrator = new SaveMigrator(1, new ISaveMigration[0]);
            var root = V1();

            migrator.Migrate(root);

            Assert.AreEqual(1, (int)root["saveVersion"]);
        }

        [Test]
        public void Migrate_RunsTheChainInOrderAndBumpsVersion()
        {
            var migrator = new SaveMigrator(3, new ISaveMigration[] { new AddFlagV2ToV3(), new RenameCleanV1ToV2() });
            var root = V1();

            migrator.Migrate(root);

            Assert.AreEqual(3, (int)root["saveVersion"]);
            Assert.AreEqual(1500, (int)root["state"]["economy"]["cleanMoney"]);
            Assert.IsTrue((bool)root["state"]["flags"]["migrated"]);
        }

        [Test]
        public void Migrate_WithAGapInTheChain_Throws()
        {
            var migrator = new SaveMigrator(3, new ISaveMigration[] { new AddFlagV2ToV3() });

            Assert.Throws<InvalidOperationException>(() => migrator.Migrate(V1()));
        }

        [Test]
        public void New_WithTwoMigrationsFromSameVersion_Throws()
        {
            Assert.Throws<ArgumentException>(() =>
                new SaveMigrator(2, new ISaveMigration[] { new RenameCleanV1ToV2(), new RenameCleanV1ToV2() }));
        }

        [Test]
        public void ProductionChain_CoversEveryVersionUpToCurrent()
        {
            // Üretimdeki zincir: her eski sürümden bir sonrakine geçiş olmalı (docs/19 kural 3).
            var migrator = SaveMigrator.CreateDefault();

            Assert.AreEqual(SaveFormat.CurrentVersion, migrator.TargetVersion);
            for (var v = 1; v < SaveFormat.CurrentVersion; v++)
            {
                Assert.IsTrue(migrator.HasStepFrom(v), $"v{v} → v{v + 1} eksik");
            }
        }

        /// <summary>
        /// docs/19 kural 4: her saveVersion için bir örnek kayıt; hepsi yüklenip en yeni sürüme taşınabilmeli.
        /// Bu dosyalar silinmez.
        /// </summary>
        [Test]
        public void Fixtures_EveryVersion_LoadsAndMigratesToCurrent()
        {
            var dir = Path.Combine(Application.dataPath, "_Project/Systems/Save/Tests/Fixtures");

            for (var v = 1; v <= SaveFormat.CurrentVersion; v++)
            {
                var path = Path.Combine(dir, $"save_v{v}.json");
                Assert.IsTrue(File.Exists(path), $"Fixture eksik: save_v{v}.json");

                var result = SaveSerializer.Read(File.ReadAllText(path), SaveBuild.Full);

                Assert.AreEqual(SaveReadStatus.Ok, result.Status, $"save_v{v}.json: {result.Error}");
                Assert.AreEqual(SaveFormat.CurrentVersion, result.File.SaveVersion);
            }
        }

        [Test]
        public void V6_InitializesEmptyStockAndUnknownDecayDay()
        {
            var state = new JObject { ["suspicion"] = new JObject { ["value"] = 55 } };
            new SaveV6ToV7().Migrate(new JObject { ["state"] = state });
            Assert.IsFalse(state["orders"]["stock"].HasValues);
            Assert.AreEqual(0, (int)state["suspicion"]["currentDay"]);
            Assert.AreEqual(55, (int)state["suspicion"]["value"]);
        }

        [Test]
        public void V7_KeepsStockAndStartsWithNoOpenPack()
        {
            var state = new JObject { ["orders"] = new JObject { ["stock"] = new JObject { ["drinks_crate"] = 2 } } };
            new SaveV7ToV8().Migrate(new JObject { ["state"] = state });
            Assert.AreEqual(2, (int)state["orders"]["stock"]["drinks_crate"]);
            Assert.IsFalse(state["orders"]["open"].HasValues);
        }
    }
}
