using System.Linq;
using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Venue.Tests
{
    /// <summary>Süs eşyaları (#194): kurulu, malzemeleri tam, ışık ve etkileşim eklemiyor, yolları kapatmıyor.</summary>
    public sealed class OrnamentTests
    {
        private static Transform Find(OrnamentSetup.Ornament item)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.RoomPrefabPath(item.Room));
            var look = prefab.transform.Find(OrnamentSetup.LookName);
            Assert.IsNotNull(look, "Kurulum çalışmamış: MrWashee/Kurulum/Süs Eşyaları");
            return look.Find(item.Model);
        }

        [Test]
        public void EveryOrnament_IsPlacedWithMeshAndMaterials()
        {
            foreach (var item in OrnamentSetup.Items)
            {
                var placed = Find(item);
                Assert.IsNotNull(placed, item.Model);
                var renderers = placed.GetComponentsInChildren<MeshRenderer>();
                Assert.IsNotEmpty(renderers, item.Model);
                foreach (var r in renderers)
                {
                    Assert.IsNotNull(r.GetComponent<MeshFilter>().sharedMesh, item.Model);
                    Assert.IsTrue(r.sharedMaterials.All(m => m != null), item.Model + ": malzeme eksik");
                }
            }
        }

        [Test]
        public void Ornaments_AddNoLightOrBehaviour()
        {
            foreach (var item in OrnamentSetup.Items)
            {
                var placed = Find(item);
                Assert.IsEmpty(placed.GetComponentsInChildren<Light>(true), item.Model);
                Assert.IsEmpty(placed.GetComponentsInChildren<MonoBehaviour>(true), item.Model);
                Assert.AreEqual(item.Collider != Vector3.zero, placed.GetComponentInChildren<Collider>(true) != null, item.Model);
            }
        }

        [Test]
        public void Rug_IsTooThinToTripOn()
        {
            var rug = Find(OrnamentSetup.Items.First(i => i.Model == "Decor_Rug"));
            foreach (var r in rug.GetComponentsInChildren<Renderer>())
            {
                Assert.Less(r.bounds.max.y, 0.03f);
            }
        }

        [Test]
        public void Cat_LeavesDoorAndCatSpotsFree()
        {
            var cat = OrnamentSetup.Items.First(i => i.Model == "Shop_Cat").Position;
            Assert.Greater(Vector3.Distance(cat, new Vector3(0f, 0f, 0.4f)), 1.5f, "kapı yolu");
            var config = AssetDatabase.LoadAssetAtPath<CatConfig>(CatSetup.ConfigPath);
            foreach (var spot in config.Spots)
            {
                Assert.Greater(Vector3.Distance(cat, spot.Position), 0.8f, "oyun kedisinin durağı");
            }
        }
    }
}
