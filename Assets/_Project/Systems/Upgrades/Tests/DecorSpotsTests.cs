using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using FishNet.Object;
using MrWashee.Shared;
using MrWashee.Upgrades.Editor;
using MrWashee.Venue;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Upgrades.Tests
{
    /// <summary>Satın alınan dekorun Venue'deki yerleri kurulu, görünür ve boş yerde mi (#198)?</summary>
    public class DecorSpotsTests
    {
        private const string Scenes = "Assets/_Project/Scenes/";
        private static readonly string[] Ids = { UpgradeIds.DecorLamp, UpgradeIds.DecorRug, UpgradeIds.DecorPainting };

        private readonly List<Scene> _opened = new List<Scene>();
        private Transform _root;

        [OneTimeSetUp]
        public void OpenVenue()
        {
            foreach (var name in new[] { "Venue", "Venue_Laundromat", "Venue_BackRoom", "Venue_Bar" })
            {
                _opened.Add(EditorSceneManager.OpenScene(Scenes + name + ".unity", OpenSceneMode.Additive));
            }

            Physics.SyncTransforms();
            _root = _opened[0].GetRootGameObjects().FirstOrDefault(g => g.name == UpgradesSetup.DecorRootName)?.transform;
        }

        [OneTimeTearDown]
        public void CloseVenue()
        {
            foreach (var scene in _opened)
            {
                EditorSceneManager.CloseScene(scene, true);
            }

            _opened.Clear();
        }

        private DecorSpot Spot(string id)
        {
            Assert.IsNotNull(_root, "Venue'de Upgrades_Decor yok: MrWashee/Kurulum/Upgrades (yalnızca dekor)");
            return _root.GetComponentsInChildren<DecorSpot>(true).Single(s => s.UpgradeId == id);
        }

        [Test]
        public void Venue_HasThreeWiredDecorSpots()
        {
            Assert.IsNotNull(_root, "Venue'de Upgrades_Decor yok");
            CollectionAssert.AreEquivalent(Ids, _root.GetComponentsInChildren<DecorSpot>(true).Select(s => s.UpgradeId).ToArray());
            foreach (var id in Ids)
            {
                var spot = Spot(id);
                var so = new SerializedObject(spot);
                foreach (var field in new[] { "_controller", "_ghost", "_placed", "_lookCollider" })
                {
                    Assert.IsNotNull(so.FindProperty(field).objectReferenceValue, id + field);
                }

                Assert.AreNotEqual(0L, new SerializedObject(spot.GetComponent<NetworkObject>()).FindProperty("SceneId").longValue,
                    id + " ağ sahne kimliği almalı.");
                foreach (var look in new[] { "Ghost", "Placed" })
                {
                    var renderers = spot.transform.Find(look).GetComponentsInChildren<MeshRenderer>(true);
                    Assert.IsNotEmpty(renderers, id + "/" + look);
                    Assert.IsTrue(renderers.All(r => r.enabled && r.sharedMaterials.All(m => m != null)), id + "/" + look);
                }
            }
        }

        [Test]
        public void Spots_AreInTheAlwaysOpenPart_AndMatchTheLayout()
        {
            var config = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(UpgradesSetup.LayoutConfigPath);
            var open = config.CasinoOpenAreas()[0];
            foreach (var id in Ids)
            {
                var position = Spot(id).transform.position;
                Assert.IsTrue(open.Contains(new Vector2(position.x, position.z)), $"{id} {position} gazinonun açık ön bölümünde olmalı ({open}).");
                Assert.Less(Vector3.Distance(position, UpgradesSetup.DecorPose(id, config).position), 0.01f,
                    id + ": oda ölçüsü değişti, dekor kurulumunu yeniden çalıştır.");
            }
        }

        [Test]
        public void Spots_DoNotOverlapFurniture()
        {
            foreach (var id in Ids)
            {
                var spot = Spot(id);
                var box = spot.GetComponent<BoxCollider>();
                // Zemine ve asıldığı duvara değmek serbest: kutu o iki yönde biraz içeriden başlar.
                var center = spot.transform.TransformPoint(box.center) + new Vector3(0f, 0.04f, 0.04f);
                var half = Vector3.Max(box.size / 2f - new Vector3(0.02f, 0.05f, 0.05f), Vector3.one * 0.01f);
                var hits = Physics.OverlapBox(center, half, spot.transform.rotation, ~0, QueryTriggerInteraction.Ignore)
                    .Where(c => !c.transform.IsChildOf(spot.transform)).Select(c => c.transform.parent + "/" + c.name).ToArray();
                Assert.IsEmpty(hits, id + " bir şeyin içinde: " + string.Join(", ", hits));
            }
        }

        /// <summary>Çarpıştırıcısı olmayan süsler (pano, neon, tablo, halı) de sayılır: alınan parça birinin arkasında kalmasın.</summary>
        [Test]
        public void Spots_AreNotHiddenByOrnaments()
        {
            var others = _opened.SelectMany(s => s.GetRootGameObjects()).SelectMany(r => r.GetComponentsInChildren<MeshRenderer>())
                .Where(r => r.enabled && !r.transform.IsChildOf(_root) && Mathf.Max(r.bounds.size.x, r.bounds.size.z) < 3f && !IsCover(r.transform)).ToArray();
            foreach (var id in Ids)
            {
                var box = Spot(id).GetComponent<BoxCollider>();
                var look = new Bounds(box.transform.TransformPoint(box.center), box.size - Vector3.one * 0.04f);
                var hits = others.Where(r => r.bounds.Intersects(look)).Select(r => r.transform.parent + "/" + r.name).ToArray();
                Assert.IsEmpty(hits, id + " şununla iç içe: " + string.Join(", ", hits));
            }
        }

        /// <summary>Duvarın kendisi, zemin/duvar lekeleri ve yalnızca alarmda görünen kılık eşyası sayılmaz.</summary>
        private static bool IsCover(Transform t)
        {
            for (; t != null; t = t.parent)
            {
                if (t.name == "Shell" || t.name.StartsWith("Tier_") || t.name.StartsWith("Alarm_"))
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void BoughtPiece_ShowsGhost_ThenRealPiece()
        {
            foreach (var id in Ids)
            {
                var spot = Spot(id);
                var controller = (UpgradesController)new SerializedObject(spot).FindProperty("_controller").objectReferenceValue;
                var owned = Cache(controller, "_ownedCache");
                var placed = Cache(controller, "_placedCache");
                try
                {
                    AssertLook(spot, false, false, "alınmadan");
                    owned.Add(id);
                    AssertLook(spot, true, false, "alınınca");
                    Assert.IsTrue(spot.GetComponent<BoxCollider>().isTrigger, id + " kimseyi itmemeli");
                    Assert.IsTrue(spot.GetComponent<BoxCollider>().enabled, id + " bakınca seçilebilmeli");
                    placed.Add(id);
                    AssertLook(spot, false, true, "yerleşince");
                }
                finally
                {
                    owned.Clear();
                    placed.Clear();
                    Tick(spot);
                }
            }
        }

        private static HashSet<string> Cache(UpgradesController controller, string field) =>
            (HashSet<string>)typeof(UpgradesController).GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(controller);

        private static void Tick(DecorSpot spot) =>
            typeof(DecorSpot).GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(spot, null);

        private static void AssertLook(DecorSpot spot, bool ghost, bool placed, string when)
        {
            Tick(spot);
            Assert.AreEqual(ghost, spot.transform.Find("Ghost").gameObject.activeInHierarchy, spot.UpgradeId + " soluk hali, " + when);
            Assert.AreEqual(placed, spot.transform.Find("Placed").gameObject.activeInHierarchy, spot.UpgradeId + " gerçek hali, " + when);
        }
    }
}
