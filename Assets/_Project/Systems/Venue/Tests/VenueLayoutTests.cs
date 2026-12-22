using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue.Tests
{
    /// <summary>Greybox mekanın yerleşimini, yer işaretlerini ve sahne bağlantılarını kontrol eder (#5).</summary>
    public sealed class VenueLayoutTests
    {
        private const string Prefabs = "Assets/_Project/Systems/Venue/Prefabs/";
        private const string Scenes = "Assets/_Project/Scenes/";
        private const string ConfigPath = "Assets/_Project/Systems/Venue/Data/VenueConfig.asset";

        private static GameObject LoadPrefab(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Prefabs + name + ".prefab");
            Assert.IsNotNull(prefab, name + ".prefab yüklenemedi");
            return prefab;
        }

        private static Transform Anchor(GameObject prefab, string name)
        {
            var root = prefab.transform.Find(VenueAnchors.Root);
            Assert.IsNotNull(root, prefab.name + " içinde Anchors yok");
            var anchor = root.Find(name);
            Assert.IsNotNull(anchor, prefab.name + "/Anchors/" + name + " yok");
            Assert.AreEqual(1, anchor.GetComponents<Component>().Length, name + " boş Transform olmalı");
            return anchor;
        }

        [Test]
        public void Laundromat_HasAnchors()
        {
            var prefab = LoadPrefab("Laundromat");
            Anchor(prefab, VenueAnchors.EntranceDoor);
            Anchor(prefab, VenueAnchors.CounterWorker);
            Anchor(prefab, VenueAnchors.CounterCustomer);
            Anchor(prefab, VenueAnchors.PasswordNote);
            Anchor(prefab, VenueAnchors.CurtainPassage);
            for (var i = 1; i <= 6; i++) Anchor(prefab, VenueAnchors.Numbered(VenueAnchors.MachineSlotPrefix, i));
            for (var i = 1; i <= 5; i++) Anchor(prefab, VenueAnchors.Numbered(VenueAnchors.PlayerSpawnPrefix, i));
        }

        [Test]
        public void BackRoom_HasThreeTableSlots()
        {
            var prefab = LoadPrefab("BackRoom");
            for (var i = 1; i <= 3; i++) Anchor(prefab, VenueAnchors.Numbered(VenueAnchors.TableSlotPrefix, i));
        }

        [Test]
        public void Bar_HasAnchors()
        {
            var prefab = LoadPrefab("Bar");
            Anchor(prefab, VenueAnchors.BartenderSpot);
            Anchor(prefab, VenueAnchors.BarServePoint);
        }

        [Test]
        public void PreviewWalker_IsWired()
        {
            var walker = LoadPrefab("PreviewWalker").GetComponent<VenuePreviewWalker>();
            Assert.IsNotNull(walker);
            var so = new SerializedObject(walker);
            Assert.IsNotNull(so.FindProperty("_config").objectReferenceValue);
            Assert.IsNotNull(so.FindProperty("_cameraPivot").objectReferenceValue);
            Assert.IsNotNull(walker.GetComponentInChildren<Camera>());
        }

        [TestCase("Venue_Laundromat", "Laundromat")]
        [TestCase("Venue_BackRoom", "BackRoom")]
        [TestCase("Venue_Bar", "Bar")]
        [TestCase("Venue_Lighting", "VenueLights")]
        [TestCase("Venue", "VenueRoot")]
        public void Scene_ContainsPrefab(string scene, string prefab)
        {
            WithScene(scene, s =>
            {
                var expected = Prefabs + prefab + ".prefab";
                var found = s.GetRootGameObjects().Any(go =>
                    PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go) == expected);
                Assert.IsTrue(found, scene + " sahnesinde " + prefab + " örneği yok");
            });
        }

        // #6: geçici yürüyücü kalktı; oyuncuyu Player sisteminin PlayerSpawner'ı doğurur (ağsızsa yerel host kurar).
        [Test]
        public void VenueScene_HasPlayerSpawner_AndNoPreviewWalker()
        {
            WithScene("Venue", s =>
            {
                var roots = s.GetRootGameObjects();
                Assert.IsFalse(roots.Any(go => go.GetComponentInChildren<VenuePreviewWalker>(true) != null), "PreviewWalker sahnede kalmamalı");
                var spawner = roots.SelectMany(go => go.GetComponentsInChildren<MonoBehaviour>(true))
                    .FirstOrDefault(c => c != null && c.GetType().Name == "PlayerSpawner");
                Assert.IsNotNull(spawner, "Venue sahnesinde PlayerSpawner yok");
                Assert.IsNotNull(new SerializedObject(spawner).FindProperty("_playerPrefab").objectReferenceValue);
            });
        }

        [TestCase("Venue")]
        [TestCase("Venue_Laundromat")]
        [TestCase("Venue_BackRoom")]
        [TestCase("Venue_Bar")]
        [TestCase("Venue_Lighting")]
        public void Scene_HasNoMissingScripts(string scene)
        {
            WithScene(scene, s =>
            {
                var missing = s.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                    .Sum(t => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject));
                Assert.AreEqual(0, missing);
            });
        }

        [Test]
        public void Config_SubScenesAreInBuild()
        {
            var config = AssetDatabase.LoadAssetAtPath<VenueConfig>(ConfigPath);
            Assert.IsNotNull(config);
            var inBuild = EditorBuildSettings.scenes.Where(s => s.enabled)
                .Select(s => System.IO.Path.GetFileNameWithoutExtension(s.path)).ToList();
            CollectionAssert.IsNotEmpty(config.SubScenes);
            foreach (var sub in config.SubScenes) CollectionAssert.Contains(inBuild, sub);
            CollectionAssert.Contains(inBuild, config.ExitScene);
        }

        // Birinci şahıs ölçek: oyuncu kapsülü (yarıçap 0,3 m, boy 1,8 m) sokaktan kapıdan girip depo kapısından depoya,
        // dolabın boşluğundan gazinoya geçebilmeli (docs/26, #141). Dolabın kapağı Venue sahnesinde (ağ nesnesi), burada açık sayılır.
        [TestCase(0f, -2.5f, 0f, 4f, TestName = "Walkable_StreetThroughDoor")]
        [TestCase(3f, 8f, 3f, 12f, TestName = "Walkable_LaundromatThroughDepotDoor")]
        [TestCase(3f, 12f, 3f, 16f, TestName = "Walkable_DepotThroughCabinet")]
        public void Walkable(float fromX, float fromZ, float toX, float toZ)
        {
            // Gerçek alt sahneleri aç: kapsül prefab'ların sahnedeki hâlinde yürür.
            var opened = new List<Scene>();
            try
            {
                foreach (var name in new[] { "Venue_Laundromat", "Venue_BackRoom", "Venue_Bar" })
                {
                    opened.Add(EditorSceneManager.OpenScene(Scenes + name + ".unity", OpenSceneMode.Additive));
                }
                Physics.SyncTransforms();

                const float radius = 0.3f;
                var from = new Vector3(fromX, 0f, fromZ);
                var to = new Vector3(toX, 0f, toZ);
                var bottom = from + Vector3.up * (radius + 0.35f); // basamak payı: zemin değmesin
                var top = from + Vector3.up * (1.8f - radius);
                var dir = (to - from).normalized;

                var blocked = Physics.CapsuleCast(bottom, top, radius, dir, out var hit, Vector3.Distance(from, to));
                Assert.IsFalse(blocked, blocked ? "Yol kapalı: " + hit.collider.name : string.Empty);

                Assert.IsTrue(Physics.Raycast(to + Vector3.up, Vector3.down, 2f), "Varış noktasında zemin yok");
            }
            finally
            {
                foreach (var scene in opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void WithScene(string name, System.Action<Scene> check)
        {
            var scene = EditorSceneManager.OpenScene(Scenes + name + ".unity", OpenSceneMode.Additive);
            try { check(scene); }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
