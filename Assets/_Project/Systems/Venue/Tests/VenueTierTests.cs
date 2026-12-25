using System.Collections.Generic;
using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Venue.Tests
{
    /// <summary>Eşya ve oda seviyeleri (#156, docs/26 §6): her grubun üç seviyesi var, editörde/pişirmede Cozy görünür.</summary>
    public sealed class VenueTierTests
    {
        [TearDown]
        public void TearDown() => VenueTierState.Reset();

        private static List<TierOnly> InPrefab(string path) =>
            new List<TierOnly>(AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponentsInChildren<TierOnly>(true));

        private static bool Covers(List<TierOnly> all, string group, int tier) =>
            all.Exists(t => t.GroupId == group && t.IsVisibleAt(tier));

        [Test]
        public void Laundromat_EveryMachineSlotAndCounter_HasAllThreeTiers()
        {
            var all = InPrefab(VenueTierSetup.LaundromatPrefab);
            var groups = new List<string> { VenueTierState.Counter };
            for (var k = 1; k <= VenueTierSetup.MachineSlots; k++)
            {
                groups.Add(VenueTierState.Machine(k));
            }

            foreach (var group in groups)
            {
                for (var tier = 1; tier <= 3; tier++)
                {
                    Assert.IsTrue(Covers(all, group, tier), $"{group} seviye {tier}");
                }
            }
        }

        [Test]
        public void Rooms_HaveGrimeAtOneAndLightVolumesAtOneAndTwo()
        {
            foreach (var (path, room) in new[] { (VenueTierSetup.LaundromatPrefab, "laundromat"), (VenueTierSetup.BackRoomPrefab, "casino") })
            {
                var all = InPrefab(path);
                Assert.IsTrue(all.Exists(t => t.GroupId == VenueTierState.Surface(room) && t.MaxTier == 1), room + " kir");
                Assert.IsTrue(all.Exists(t => t.GroupId == VenueTierState.Surface(room) && t.MinTier == 2), room + " lambri");
                foreach (var tier in new[] { 1, 2 })
                {
                    var volume = all.Find(t => t.GroupId == VenueTierState.Light(room) && t.MinTier == tier && t.MaxTier == tier &&
                                               t.GetComponent<Volume>() != null);
                    Assert.IsNotNull(volume, $"{room} ışık {tier}");
                    Assert.IsFalse(volume.GetComponent<Volume>().isGlobal, "oda hacmi yerel");
                    Assert.IsTrue(volume.GetComponent<Collider>().isTrigger, "hacmin çarpışması yok");
                    Assert.AreEqual(2, volume.gameObject.layer, "etkileşim ışını hacme çarpmaz (Ignore Raycast)");
                }
            }
        }

        [Test]
        public void ShabbyAndDecentParts_AreHiddenInEditorAndNotBaked()
        {
            foreach (var path in new[] { VenueTierSetup.LaundromatPrefab, VenueTierSetup.BackRoomPrefab })
            {
                foreach (var tier in InPrefab(path))
                {
                    var cozy = tier.IsVisibleAt(VenueTierState.MaxTier);
                    foreach (var r in tier.GetComponentsInChildren<Renderer>(true))
                    {
                        Assert.AreEqual(cozy, r.enabled, $"{tier.name}/{r.name}: editörde yalnızca Cozy çizilir");
                        if (!cozy)
                        {
                            Assert.IsFalse(GameObjectUtility.AreStaticEditorFlagsSet(r.gameObject, StaticEditorFlags.ContributeGI),
                                $"{r.name} pişirmeye girmez");
                        }
                    }
                }
            }
        }

        [Test]
        public void TierState_DefaultsToCozyAndClamps()
        {
            Assert.AreEqual(3, VenueTierState.Get("item.anything"));

            VenueTierState.Set(new[] { new KeyValuePair<string, int>(VenueTierState.Counter, 9) }, 0);

            Assert.AreEqual(3, VenueTierState.Get(VenueTierState.Counter));
            Assert.AreEqual(1, VenueTierState.Get(VenueTierState.Machine(1)));
        }

        /// <summary>FishNet çiziciyi yeniden açsa da öbür seviyenin parçası görünmez (masada üç sandalye üst üste biniyordu).</summary>
        [Test]
        public void TierOnly_StaysHidden_WhenNetworkReenablesRenderer()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var tier = go.AddComponent<TierOnly>();
                var r = go.GetComponent<Renderer>();

                tier.Show(false);
                r.enabled = true;
                Assert.IsTrue(r.forceRenderingOff);

                tier.Show(true);
                Assert.IsFalse(r.forceRenderingOff);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TierOnly_Hidden_TurnsOffLight_ColliderOnlyWhenAsked(bool colliders)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var light = new GameObject("l").AddComponent<Light>();
                light.transform.SetParent(go.transform);
                var tier = go.AddComponent<TierOnly>();
                tier.Configure(VenueTierState.Surface("casino"), 3, 3, colliders);

                tier.Show(false);
                Assert.IsFalse(go.GetComponent<Renderer>().enabled);
                Assert.IsFalse(light.enabled);
                Assert.AreEqual(!colliders, go.GetComponent<Collider>().enabled);

                tier.Show(true);
                Assert.IsTrue(light.enabled);
                Assert.IsTrue(go.GetComponent<Collider>().enabled);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void PlayerCamera_SeesRoomLightVolumes()
        {
            var go = new GameObject("cam");
            try
            {
                var camera = go.AddComponent<Camera>();
                VenueCameraStyle.Apply(camera, UnityEngine.Rendering.Universal.AntialiasingMode.None);
                var mask = UnityEngine.Rendering.Universal.CameraExtensions.GetUniversalAdditionalCameraData(camera).volumeLayerMask.value;

                var root = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Systems/Venue/Prefabs/Laundromat.prefab");
                var volumes = root.GetComponentsInChildren<Volume>(true);
                Assert.IsNotEmpty(volumes);
                foreach (var volume in volumes)
                {
                    Assert.AreNotEqual(0, mask & (1 << volume.gameObject.layer), volume.name + ": kamera bu katmanı okumuyor");
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [TestCase(VenueTierSetup.LaundromatPrefab, "laundromat")]
        [TestCase(VenueTierSetup.BackRoomPrefab, "casino")]
        public void RoomLook_ComesFromConfig(string prefab, string room)
        {
            var config = AssetDatabase.LoadAssetAtPath<CozyStyleConfig>(CozyStyleSetup.ConfigPath);
            var volumes = new List<Volume>(AssetDatabase.LoadAssetAtPath<GameObject>(prefab).GetComponentsInChildren<Volume>(true));
            var count = 0;
            foreach (var look in config.TierLooks)
            {
                if (look.Room != room)
                {
                    continue;
                }

                count++;
                var path = VenueTierSetup.ProfilePath(room, look.Tier);
                var volume = volumes.Find(v => AssetDatabase.GetAssetPath(v.sharedProfile) == path);
                Assert.IsNotNull(volume, path);
                Assert.IsTrue(volume.sharedProfile.TryGet<UnityEngine.Rendering.Universal.ColorAdjustments>(out var color));
                Assert.AreEqual(look.Exposure, color.postExposure.value, 1e-4f);
                Assert.AreEqual(look.Contrast, color.contrast.value, 1e-4f);
            }

            Assert.AreEqual(2, count, "Köhne ve düzgün için ayrı görüntü.");
        }

        [Test]
        public void TierOnly_Range()
        {
            var go = new GameObject("t");
            try
            {
                var tier = go.AddComponent<TierOnly>();
                tier.Configure(VenueTierState.Surface("casino"), 2, 3);

                Assert.IsFalse(tier.IsVisibleAt(1));
                Assert.IsTrue(tier.IsVisibleAt(2));
                Assert.IsTrue(tier.IsVisibleAt(3));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
