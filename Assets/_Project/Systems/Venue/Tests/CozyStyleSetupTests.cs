using System.Collections.Generic;
using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Venue.Tests
{
    /// <summary>Cozy stil (#145) ve mekan kedisi kurulumu: ayarlar tutarlı mı, prefab ve sahneler kurulumla uyumlu mu?</summary>
    public class CozyStyleSetupTests
    {
        private static CozyStyleConfig Config() => AssetDatabase.LoadAssetAtPath<CozyStyleConfig>(CozyStyleSetup.ConfigPath);

        [Test]
        public void Config_EveryTargetIsInPalette()
        {
            var config = Config();
            Assert.IsNotNull(config, "CozyStyleConfig yok: MrWashee/Kurulum/Cozy Stil");
            var names = new HashSet<string>();
            foreach (var p in config.Palette)
            {
                Assert.IsTrue(names.Add(p.Name), $"palette iki kez: {p.Name}");
            }

            foreach (var s in config.Swaps)
            {
                Assert.IsTrue(names.Contains(s.To), s.To);
            }

            foreach (var r in config.PrefabRules)
            {
                Assert.IsTrue(names.Contains(r.To), r.To);
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(r.PrefabPath), r.PrefabPath);
            }
        }

        [Test]
        public void Palette_MaterialsMatchConfig()
        {
            foreach (var p in Config().Palette)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(CozyStyleSetup.MaterialPath(p.Name));
                Assert.IsNotNull(material, p.Name);
                if (material.GetTexture("_BaseMap") != null)
                {
                    // Cozy dekor dokusu verilmiş yüzey: rengi dokuda (CozyKitConfig), taban beyaz.
                    continue;
                }

                var actual = material.GetColor("_BaseColor");
                Assert.That(Mathf.Abs(p.Color.r - actual.r) + Mathf.Abs(p.Color.g - actual.g) + Mathf.Abs(p.Color.b - actual.b), Is.LessThan(1e-3f), p.Name);
            }
        }

        [TestCase(new[] { "Laundromat", "Shell", "Wall_Right" }, true)]
        [TestCase(new[] { "BackRoom", "Shell", "Floor" }, true)]
        [TestCase(new[] { "BackRoom", "Shell", "Wall_Breakable_casino_ext" }, false)]
        [TestCase(new[] { "BackRoom", "Room_casino_ext", "Floor" }, false)]
        [TestCase(new[] { "Laundromat", "Placeholders", "Machine_1" }, false)]
        public void IsStatic_ArchitectureOnly(string[] path, bool expected)
        {
            Assert.AreEqual(expected, Config().IsStatic(path));
        }

        [Test]
        public void VenuePrefabs_HaveNoGreyboxLeft()
        {
            foreach (var path in CozyStyleSetup.VenuePrefabs)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    CollectionAssert.IsEmpty(CozyStyleSetup.GreyboxLeft(root), path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        [Test]
        public void Casino_IsDarkRed_LaundromatIsPastel()
        {
            var backRoom = PrefabUtility.LoadPrefabContents("Assets/_Project/Systems/Venue/Prefabs/BackRoom.prefab");
            var laundromat = PrefabUtility.LoadPrefabContents("Assets/_Project/Systems/Venue/Prefabs/Laundromat.prefab");
            try
            {
                Assert.AreEqual("Cozy_CasinoWall", backRoom.transform.Find("Shell/Wall_Back").GetComponent<Renderer>().sharedMaterial.name);
                Assert.AreEqual("Cozy_Wall", laundromat.transform.Find("Shell/Wall_Right").GetComponent<Renderer>().sharedMaterial.name);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(backRoom);
                PrefabUtility.UnloadPrefabContents(laundromat);
            }
        }

        [Test]
        public void Ceilings_CoverWallTops()
        {
            var layout = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(CozyStyleSetup.LayoutConfigPath);
            var expected = VenueLayoutSetup.CeilingWidth(layout.CreateLayout().HalfWidth, layout.WallThickness);
            var laundromat = PrefabUtility.LoadPrefabContents("Assets/_Project/Systems/Venue/Prefabs/Laundromat.prefab");
            try
            {
                Assert.AreEqual(expected, laundromat.transform.Find("Shell/Ceiling").localScale.x, 1e-4f);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(laundromat);
            }
        }

        [Test]
        public void LightingScene_HasVolumeProbesAndCameraStyle()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Venue_Lighting.unity", OpenSceneMode.Additive);
            try
            {
                GameObject volume = null, probes = null, reflections = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (root.name == CozyStyleSetup.VolumeName) volume = root;
                    if (root.name == CozyStyleSetup.ProbesName) probes = root;
                    if (root.name == CozyStyleSetup.ReflectionsName) reflections = root;
                }

                Assert.IsNotNull(volume);
                Assert.IsTrue(volume.GetComponent<Volume>().isGlobal);
                Assert.IsNotNull(volume.GetComponent<Volume>().sharedProfile);
                Assert.IsNotNull(volume.GetComponent<VenueCameraStyle>());
                Assert.Greater(probes.GetComponent<LightProbeGroup>().probePositions.Length, 20);
                Assert.AreEqual(3, reflections.GetComponentsInChildren<ReflectionProbe>().Length);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void ProbeGrid_StaysInsideVenue()
        {
            var layout = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(CozyStyleSetup.LayoutConfigPath).CreateLayout();

            foreach (var p in CozyStyleSetup.ProbePositions(layout, Config()))
            {
                Assert.That(p.x, Is.InRange(-layout.HalfWidth, layout.HalfWidth));
                Assert.That(p.z, Is.InRange(0f, layout.CasinoEndZ));
            }
        }

        [Test]
        public void VenueScene_HasWiredCat()
        {
            var scene = EditorSceneManager.OpenScene(CatSetup.ScenePath, OpenSceneMode.Additive);
            try
            {
                CatController cat = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    cat = cat != null ? cat : root.GetComponentInChildren<CatController>(true);
                }

                Assert.IsNotNull(cat, "Venue_Cat yok: MrWashee/Kurulum/Mekan Kedisi");
                var so = new SerializedObject(cat);
                Assert.IsNotNull(so.FindProperty("_config").objectReferenceValue);
                Assert.IsNotNull(so.FindProperty("_visual").objectReferenceValue);
                Assert.IsTrue(cat.GetComponent<SphereCollider>().isTrigger, "sevme ışını için tetik");
                Assert.IsNotNull(cat.GetComponent<FishNet.Object.NetworkObject>());
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void CatConfig_HasEveryKindOfSpot()
        {
            var config = AssetDatabase.LoadAssetAtPath<CatConfig>(CatSetup.ConfigPath);
            var kinds = new HashSet<CatSpotKind>();
            foreach (var s in config.Spots)
            {
                kinds.Add(s.Kind);
            }

            CollectionAssert.AreEquivalent(new[] { CatSpotKind.Floor, CatSpotKind.Sleep, CatSpotKind.Shelf, CatSpotKind.Guard }, kinds);
        }
    }
}
