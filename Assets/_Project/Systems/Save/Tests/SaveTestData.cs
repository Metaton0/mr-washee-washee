using System;
using System.Collections.Generic;
using MrWashee.Shared;
using Newtonsoft.Json.Linq;

namespace MrWashee.Save.Tests
{
    /// <summary>Testler için sabitler ve sahte sistemler.</summary>
    internal static class SaveTestData
    {
        public const string RunA = "8f1c2d3e4a5b46c7980a1b2c3d4e5f60";
        public const string RunB = "0a1b2c3d4e5f46a7b8c9d0e1f2a3b4c5";
        public static readonly DateTime T0 = new DateTime(2026, 12, 13, 10, 0, 0, DateTimeKind.Utc);

        /// <summary>Kaydı ham kök olarak okur; tarihleri metin bırakır (JObject.Parse onları DateTime'a çevirir).</summary>
        public static JObject ParseRoot(string json)
        {
            using (var reader = new Newtonsoft.Json.JsonTextReader(new System.IO.StringReader(json))
                   { DateParseHandling = Newtonsoft.Json.DateParseHandling.None })
            {
                return JObject.Load(reader);
            }
        }

        public static SaveMeta Meta(string runId = RunA, int day = 3, string build = SaveBuild.Demo, int seed = 123456) =>
            new SaveMeta(runId, seed, day, "0.1.0", build);
    }

    /// <summary>Kasaya benzeyen sahte sistem.</summary>
    internal sealed class FakeEconomy : ISaveable
    {
        public int Clean;
        public int Dirty;
        public int RestoreCalls;

        public string SaveKey => "economy";

        public object Capture() => new State { clean = Clean, dirty = Dirty };

        public void Restore(JToken state)
        {
            RestoreCalls++;
            var s = state?.ToObject<State>() ?? new State();
            Clean = s.clean;
            Dirty = s.dirty;
        }

        private sealed class State
        {
            public int clean;
            public int dirty;
        }
    }

    internal sealed class FakeFlags : ISaveable
    {
        public Dictionary<string, bool> Flags = new Dictionary<string, bool>();
        public bool RestoredWithNull;

        public string SaveKey => "flags";

        public object Capture() => new Dictionary<string, bool>(Flags);

        public void Restore(JToken state)
        {
            RestoredWithNull = state == null;
            Flags = state?.ToObject<Dictionary<string, bool>>() ?? new Dictionary<string, bool>();
        }
    }

    /// <summary>Bellekte dosya sistemi: testler diske yazmaz.</summary>
    internal sealed class MemoryFileSystem : ISaveFileSystem
    {
        public readonly Dictionary<string, string> Files = new Dictionary<string, string>(StringComparer.Ordinal);
        public int ReplaceCount;
        public bool FailNextReplace;

        public bool FileExists(string path) => Files.ContainsKey(N(path));

        public string ReadAllText(string path) => Files[N(path)];

        public void WriteAllText(string path, string contents) => Files[N(path)] = contents;

        public void ReplaceOrMove(string sourcePath, string destinationPath)
        {
            if (FailNextReplace)
            {
                FailNextReplace = false;
                throw new System.IO.IOException("simüle edilmiş yazma hatası");
            }

            ReplaceCount++;
            Files[N(destinationPath)] = Files[N(sourcePath)];
            Files.Remove(N(sourcePath));
        }

        public void DeleteFile(string path) => Files.Remove(N(path));

        public IEnumerable<string> ListFiles(string directory)
        {
            var prefix = N(directory).TrimEnd('/') + "/";
            foreach (var key in new List<string>(Files.Keys))
            {
                if (key.StartsWith(prefix, StringComparison.Ordinal) && key.IndexOf('/', prefix.Length) < 0)
                {
                    yield return key;
                }
            }
        }

        public IEnumerable<string> ListDirectories(string directory)
        {
            var prefix = N(directory).TrimEnd('/') + "/";
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var key in Files.Keys)
            {
                if (!key.StartsWith(prefix, StringComparison.Ordinal))
                {
                    continue;
                }

                var slash = key.IndexOf('/', prefix.Length);
                if (slash > 0 && seen.Add(key.Substring(0, slash)))
                {
                    yield return key.Substring(0, slash);
                }
            }
        }

        public void EnsureDirectory(string directory)
        {
        }

        private static string N(string path) => path.Replace('\\', '/');
    }
}
