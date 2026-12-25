using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Venue.Tests
{
    /// <summary>
    /// Obje envanteri (docs/25-obje-envanteri.json): demoda gereken her obje listede ve gerçekten var mı.
    /// "hazir" bir objenin prefab'ı, mekandaki yeri ya da kırık kopyası yoksa test kırmızı. "eksik" ve
    /// "kurulum-bekliyor" objeler uyarı olarak listelenir (CI'ı kırmaz, ama görünür).
    /// </summary>
    public sealed class ObjectInventoryTests
    {
        private const string InventoryPath = "docs/25-obje-envanteri.json";
        private const string Root = "Assets/_Project/";

        [Serializable]
        private sealed class Inventory
        {
            public InventoryItem[] objeler = Array.Empty<InventoryItem>();
            public string[] haric = Array.Empty<string>();
        }

        [Serializable]
        private sealed class InventoryItem
        {
            public string id;
            public string ad;
            public string prefab;
            public string yerlesim;
            public string sahneAdi;
            public bool kirilir;
            public string parcaPrefab;
            public string durum;
        }

        private static Inventory Load()
        {
            Assert.IsTrue(File.Exists(InventoryPath), InventoryPath + " yok.");
            var inventory = JsonUtility.FromJson<Inventory>(File.ReadAllText(InventoryPath));
            Assert.IsNotNull(inventory);
            Assert.IsNotEmpty(inventory.objeler);
            return inventory;
        }

        [Test]
        public void Items_AreWellFormed()
        {
            var inventory = Load();
            var ids = new HashSet<string>();
            foreach (var item in inventory.objeler)
            {
                Assert.IsFalse(string.IsNullOrEmpty(item.id), "Id'siz obje.");
                Assert.IsTrue(ids.Add(item.id), "Aynı id iki kez: " + item.id);
                CollectionAssert.Contains(new[] { "hazir", "eksik", "kurulum-bekliyor" }, item.durum, item.id);
                CollectionAssert.Contains(new[] { "mekan", "dogar" }, item.yerlesim, item.id);
                Assert.IsFalse(string.IsNullOrEmpty(item.prefab) && string.IsNullOrEmpty(item.sahneAdi),
                    item.id + ": prefab ya da sahne adı gerekli.");
                Assert.IsTrue(!item.kirilir || !string.IsNullOrEmpty(item.parcaPrefab), item.id + ": kırılır ama parça prefab'ı yazılmamış.");
            }
        }

        [Test]
        public void ReadyItems_Exist_ArePlaced_AndHavePieces()
        {
            var problems = new List<string>();
            var waiting = new List<string>();
            foreach (var item in Load().objeler)
            {
                var missing = Check(item);
                if (missing.Count == 0)
                {
                    continue;
                }

                var line = $"{item.id} ({item.ad}): {string.Join("; ", missing)}";
                if (item.durum == "hazir")
                {
                    problems.Add(line);
                }
                else
                {
                    waiting.Add($"[{item.durum}] {line}");
                }
            }

            if (waiting.Count > 0)
            {
                Debug.LogWarning("Envanterde bekleyen objeler:\n" + string.Join("\n", waiting));
            }

            Assert.IsEmpty(problems, "Hazır denen ama eksik objeler:\n" + string.Join("\n", problems));
        }

        [Test]
        public void EveryGameplayPrefab_IsInInventory()
        {
            var inventory = Load();
            var known = new HashSet<string>(inventory.objeler.Select(o => o.prefab).Concat(inventory.objeler.Select(o => o.parcaPrefab))
                .Concat(inventory.haric).Where(p => !string.IsNullOrEmpty(p)));
            var unlisted = Directory.GetFiles(Root + "Systems", "*.prefab", SearchOption.AllDirectories)
                .Select(p => p.Replace('\\', '/').Substring(Root.Length))
                .Where(p => !known.Contains(p))
                .ToList();
            Assert.IsEmpty(unlisted,
                "Envanterde olmayan prefab (docs/25-obje-envanteri.json'a ekle ya da 'haric'e yaz):\n" + string.Join("\n", unlisted));
        }

        private static List<string> Check(InventoryItem item)
        {
            var missing = new List<string>();
            if (!string.IsNullOrEmpty(item.prefab))
            {
                if (!File.Exists(Root + item.prefab))
                {
                    missing.Add("prefab yok: " + item.prefab);
                }
                else if (!IsPlaced(item))
                {
                    missing.Add(item.yerlesim == "mekan" ? "mekanda yerleşik değil" : "ağ prefab listesinde / bir ayarda değil");
                }
            }
            else if (!SceneHasObject(item.sahneAdi))
            {
                missing.Add("sahnede yok: " + item.sahneAdi);
            }

            if (item.kirilir && !File.Exists(Root + item.parcaPrefab))
            {
                missing.Add("kırık parça prefab'ı yok: " + item.parcaPrefab);
            }

            return missing;
        }

        /// <summary>Mekan: prefab Venue sahnelerinden birinde ya da Venue prefab'larında. Doğar: bir ayar asset'i (ör. ağ prefab listesi) ona bakıyor.</summary>
        private static bool IsPlaced(InventoryItem item)
        {
            var guid = Guid(Root + item.prefab);
            if (guid == null)
            {
                return false;
            }

            var files = item.yerlesim == "mekan"
                ? Directory.GetFiles(Root + "Scenes", "Venue*.unity").Concat(Directory.GetFiles(Root + "Systems/Venue/Prefabs", "*.prefab"))
                : Directory.GetFiles("Assets", "*.asset", SearchOption.AllDirectories);
            return files.Any(f => File.ReadAllText(f).Contains(guid));
        }

        private static bool SceneHasObject(string name) =>
            !string.IsNullOrEmpty(name) &&
            Directory.GetFiles(Root + "Scenes", "Venue*.unity").Concat(Directory.GetFiles(Root + "Systems/Venue/Prefabs", "*.prefab"))
                .Any(f => File.ReadAllText(f).Contains("m_Name: " + name + "\n") ||
                                                                       File.ReadAllText(f).Contains("value: " + name + "\n"));

        private static string Guid(string assetPath)
        {
            var meta = assetPath + ".meta";
            if (!File.Exists(meta))
            {
                return null;
            }

            foreach (var line in File.ReadAllLines(meta))
            {
                if (line.StartsWith("guid: ", StringComparison.Ordinal))
                {
                    return line.Substring(6).Trim();
                }
            }

            return null;
        }
    }
}
