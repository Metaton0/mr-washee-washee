using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Venue.Tests
{
    /// <summary>Sokak ve cephe (#159): manzara yerinde, yolu kapatmıyor, oyuncu sokağın ucundan düşmüyor.</summary>
    public sealed class StreetSetupTests
    {
        private static Transform Laundromat() =>
            AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.RoomPrefabPath(KitRoom.Laundromat)).transform;

        [Test]
        public void Scenery_IsThere_AndHasNoColliders()
        {
            var scenery = Laundromat().Find(StreetSetup.RootName);
            Assert.IsNotNull(scenery, "Sokak ve Cephe kurulumunu çalıştır.");
            Assert.IsNotNull(scenery.Find("Ext_DoorFrame"));
            Assert.IsNotNull(scenery.Find("Ext_ShopSign"));
            Assert.IsNull(scenery.GetComponentInChildren<Collider>(true), "Manzara çarpışma eklemez.");
            foreach (var r in scenery.GetComponentsInChildren<MeshRenderer>(true))
            {
                CollectionAssert.AllItemsAreNotNull(r.sharedMaterials, r.name);
            }
        }

        [Test]
        public void Limits_StandInsideTheStreet_AndLeaveTheDoorOpen()
        {
            var root = Laundromat();
            var street = root.Find("Shell/Street").GetComponent<MeshRenderer>().bounds;
            var limits = root.Find(StreetSetup.LimitsName).GetComponentsInChildren<BoxCollider>(true);
            Assert.AreEqual(3, limits.Length);
            foreach (var limit in limits)
            {
                var center = limit.transform.localPosition;
                Assert.IsTrue(center.x >= street.min.x - 0.01f && center.x <= street.max.x + 0.01f, limit.name + center);
                Assert.IsTrue(center.z >= street.min.z - 0.01f, limit.name + center);
                Assert.IsFalse(new Bounds(center, limit.size).Contains(new Vector3(0f, 1f, -1f)), "Kapı önü açık kalmalı.");
            }
        }

        [Test]
        public void WindowFrames_SitInTheWallOpenings()
        {
            var root = Laundromat();
            foreach (var sill in new[] { "Shell/Wall_Front/Sill_1", "Shell/Wall_Front/Sill_3" })
            {
                var x = root.Find(sill).GetComponent<MeshRenderer>().bounds.center.x;
                var found = false;
                foreach (Transform t in root.Find(StreetSetup.RootName))
                {
                    found |= t.name == "Ext_WindowFrame" && Mathf.Abs(t.localPosition.x - x) < 0.01f;
                }

                Assert.IsTrue(found, sill);
            }
        }
    }
}
