using System;
using Newtonsoft.Json.Linq;
using NUnit.Framework;

namespace MrWashee.Save.Tests
{
    public class SaveSerializerTests
    {
        private static SaveFile Sample()
        {
            var state = new JObject
            {
                ["economy"] = new JObject { ["clean"] = 1500, ["dirty"] = 40 },
                ["flags"] = new JObject { ["demoCompleted"] = false },
            };
            return new SaveFile(SaveFormat.CurrentVersion, "0.1.0", SaveBuild.Demo, SaveTestData.RunA, 123456, 3, SaveTestData.T0, state);
        }

        [Test]
        public void SerializeThenRead_RoundTrip_KeepsAllRootFieldsAndState()
        {
            // Arrange
            var original = Sample();

            // Act
            var json = SaveSerializer.Serialize(original);
            var result = SaveSerializer.Read(json, SaveBuild.Full);

            // Assert
            Assert.AreEqual(SaveReadStatus.Ok, result.Status, result.Error);
            var file = result.File;
            Assert.AreEqual(SaveFormat.CurrentVersion, file.SaveVersion);
            Assert.AreEqual("0.1.0", file.GameVersion);
            Assert.AreEqual(SaveBuild.Demo, file.Build);
            Assert.AreEqual(SaveTestData.RunA, file.RunId);
            Assert.AreEqual(123456, file.Seed);
            Assert.AreEqual(3, file.Day);
            Assert.AreEqual(SaveTestData.T0, file.CreatedAtUtc);
            Assert.AreEqual(1500, (int)file.State["economy"]["clean"]);
            Assert.AreEqual(40, (int)file.State["economy"]["dirty"]);
        }

        [Test]
        public void Serialize_WritesDocumentedRootFieldNames()
        {
            var root = SaveTestData.ParseRoot(SaveSerializer.Serialize(Sample()));

            foreach (var name in new[] { "saveVersion", "gameVersion", "build", "runId", "seed", "day", "createdAtUtc", "state", "checksum" })
            {
                Assert.IsTrue(root.ContainsKey(name), name);
            }

            Assert.AreEqual("2026-12-13T10:00:00Z", (string)root["createdAtUtc"]);
        }

        [Test]
        public void Serialize_IsIndentedAndChecksumIsTheLastField()
        {
            var json = SaveSerializer.Serialize(Sample());
            var root = JObject.Parse(json);

            StringAssert.Contains("\n", json);
            Assert.AreEqual("checksum", ((JProperty)root.Last).Name);
        }

        [Test]
        public void Read_WithChangedValue_IsCorrupt()
        {
            var json = SaveSerializer.Serialize(Sample()).Replace("1500", "999999");

            var result = SaveSerializer.Read(json, SaveBuild.Full);

            Assert.AreEqual(SaveReadStatus.Corrupt, result.Status);
            Assert.IsNull(result.File);
        }

        [Test]
        public void Read_WithoutChecksum_IsCorrupt()
        {
            var root = SaveTestData.ParseRoot(SaveSerializer.Serialize(Sample()));
            root.Remove("checksum");

            Assert.AreEqual(SaveReadStatus.Corrupt, SaveSerializer.Read(root.ToString(), SaveBuild.Full).Status);
        }

        [TestCase("")]
        [TestCase("not json")]
        [TestCase("[1,2]")]
        [TestCase("{\"saveVersion\": 1")]
        public void Read_Garbage_IsCorrupt(string text)
        {
            Assert.AreEqual(SaveReadStatus.Corrupt, SaveSerializer.Read(text, SaveBuild.Full).Status);
        }

        [Test]
        public void Read_Null_IsCorrupt()
        {
            Assert.AreEqual(SaveReadStatus.Corrupt, SaveSerializer.Read(null, SaveBuild.Full).Status);
        }

        [Test]
        public void Read_WithUnknownRootField_IgnoresIt()
        {
            var root = SaveTestData.ParseRoot(SaveSerializer.Serialize(Sample()));
            root.Remove("checksum");
            root["futureField"] = "x";
            var json = SaveSerializer.WithChecksum(root).ToString();

            var result = SaveSerializer.Read(json, SaveBuild.Full);

            Assert.AreEqual(SaveReadStatus.Ok, result.Status, result.Error);
        }

        [Test]
        public void Read_NewerSaveVersion_IsTooNew()
        {
            var root = SaveTestData.ParseRoot(SaveSerializer.Serialize(Sample()));
            root.Remove("checksum");
            root["saveVersion"] = SaveFormat.CurrentVersion + 1;
            var json = SaveSerializer.WithChecksum(root).ToString();

            Assert.AreEqual(SaveReadStatus.TooNew, SaveSerializer.Read(json, SaveBuild.Full).Status);
        }

        [Test]
        public void Read_FullSaveInDemoGame_IsWrongBuild()
        {
            var full = new SaveFile(SaveFormat.CurrentVersion, "0.1.0", SaveBuild.Full, SaveTestData.RunA, 1, 1, SaveTestData.T0, new JObject());
            var json = SaveSerializer.Serialize(full);

            Assert.AreEqual(SaveReadStatus.WrongBuild, SaveSerializer.Read(json, SaveBuild.Demo).Status);
            Assert.AreEqual(SaveReadStatus.Ok, SaveSerializer.Read(json, SaveBuild.Full).Status);
        }

        [Test]
        public void Read_DemoSaveInFullGame_IsOk()
        {
            var json = SaveSerializer.Serialize(Sample());

            Assert.AreEqual(SaveReadStatus.Ok, SaveSerializer.Read(json, SaveBuild.Full).Status);
            Assert.AreEqual(SaveReadStatus.Ok, SaveSerializer.Read(json, SaveBuild.Demo).Status);
        }

        [TestCase("../../evil")]
        [TestCase("8f1c2d3e")]
        [TestCase("")]
        [TestCase("8F1C2D3E4A5B46C7980A1B2C3D4E5F60")]
        public void Read_WithInvalidRunId_IsInvalid(string runId)
        {
            var root = SaveTestData.ParseRoot(SaveSerializer.Serialize(Sample()));
            root.Remove("checksum");
            root["runId"] = runId;
            var json = SaveSerializer.WithChecksum(root).ToString();

            Assert.AreEqual(SaveReadStatus.Invalid, SaveSerializer.Read(json, SaveBuild.Full).Status);
        }

        [Test]
        public void Read_WithRunIdFollowedByNewline_IsInvalid()
        {
            // .NET'te "$" sondaki "\n"den önce de eşleşir; runId klasör adı olduğu için reddedilmeli.
            var root = SaveTestData.ParseRoot(SaveSerializer.Serialize(Sample()));
            root.Remove("checksum");
            root["runId"] = SaveTestData.RunA + "\n";
            var json = SaveSerializer.WithChecksum(root).ToString();

            Assert.AreEqual(SaveReadStatus.Invalid, SaveSerializer.Read(json, SaveBuild.Full).Status);
        }

        [Test]
        public void Read_WithDayAboveMax_IsInvalid()
        {
            var root = SaveTestData.ParseRoot(SaveSerializer.Serialize(Sample()));
            root.Remove("checksum");
            root["day"] = SaveFormat.MaxDay + 1;
            var json = SaveSerializer.WithChecksum(root).ToString();

            Assert.AreEqual(SaveReadStatus.Invalid, SaveSerializer.Read(json, SaveBuild.Full).Status);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Read_WithNonPositiveDay_IsInvalid(int day)
        {
            var root = SaveTestData.ParseRoot(SaveSerializer.Serialize(Sample()));
            root.Remove("checksum");
            root["day"] = day;
            var json = SaveSerializer.WithChecksum(root).ToString();

            Assert.AreEqual(SaveReadStatus.Invalid, SaveSerializer.Read(json, SaveBuild.Full).Status);
        }

        [Test]
        public void Read_WithUnknownBuild_IsInvalid()
        {
            var root = SaveTestData.ParseRoot(SaveSerializer.Serialize(Sample()));
            root.Remove("checksum");
            root["build"] = "beta";
            var json = SaveSerializer.WithChecksum(root).ToString();

            Assert.AreEqual(SaveReadStatus.Invalid, SaveSerializer.Read(json, SaveBuild.Full).Status);
        }

        [Test]
        public void Read_WithMissingState_UsesEmptyState()
        {
            var root = SaveTestData.ParseRoot(SaveSerializer.Serialize(Sample()));
            root.Remove("checksum");
            root.Remove("state");
            var json = SaveSerializer.WithChecksum(root).ToString();

            var result = SaveSerializer.Read(json, SaveBuild.Full);

            Assert.AreEqual(SaveReadStatus.Ok, result.Status, result.Error);
            Assert.AreEqual(0, result.File.State.Count);
        }

        [Test]
        public void SaveFile_StateIsCopied_LaterChangesDoNotAffectIt()
        {
            var state = new JObject { ["economy"] = new JObject { ["clean"] = 1 } };
            var file = new SaveFile(1, "0.1.0", SaveBuild.Demo, SaveTestData.RunA, 1, 1, SaveTestData.T0, state);

            state["economy"]["clean"] = 2;

            Assert.AreEqual(1, (int)file.State["economy"]["clean"]);
        }

        [Test]
        public void IsValidRunId_AcceptsLowercaseGuidWithoutDashes()
        {
            Assert.IsTrue(SaveFormat.IsValidRunId(Guid.NewGuid().ToString("N")));
            Assert.IsFalse(SaveFormat.IsValidRunId(Guid.NewGuid().ToString("D")));
            Assert.IsFalse(SaveFormat.IsValidRunId(null));
            Assert.IsFalse(SaveFormat.IsValidRunId(SaveTestData.RunA + "\n"));
        }
    }
}
