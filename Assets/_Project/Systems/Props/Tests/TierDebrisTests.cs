using System.Linq;
using MrWashee.Props.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MrWashee.Props.Tests
{
    /// <summary>
    /// Hata: köhne plastik masa kırılınca Cozy masanın kutu parçaları (yeşil çuha) düşüyordu; masa "yok oluyor" gibiydi.
    /// Enkaz artık o an görünen seviye modelinden kesilmiş kopyadan açılır.
    /// </summary>
    public class TierDebrisTests
    {
        private const string VenuePath = "Assets/_Project/Scenes/Venue.unity";

        [Test]
        public void ChooseDebris_PicksTheVisibleTierModel()
        {
            var root = new GameObject("Prop");
            try
            {
                root.AddComponent<FishNet.Object.NetworkObject>();
                var prop = root.AddComponent<BreakableProp>();
                var intact = new GameObject("Intact").transform;
                intact.SetParent(root.transform, false);
                var generic = new GameObject("Generic");
                var tier1 = Model("Tier_1_A", intact, false, out var fractured1);
                var tier2 = Model("Tier_2_B", intact, true, out var fractured2);

                var so = new SerializedObject(prop);
                so.FindProperty("_intact").objectReferenceValue = intact.gameObject;
                so.FindProperty("_fracturedPrefab").objectReferenceValue = generic;
                var list = so.FindProperty("_variants");
                foreach (var (model, fr) in new[] { (tier1, fractured1), (tier2, fractured2) })
                {
                    list.InsertArrayElementAtIndex(list.arraySize);
                    var item = list.GetArrayElementAtIndex(list.arraySize - 1);
                    item.FindPropertyRelative("Model").objectReferenceValue = model;
                    item.FindPropertyRelative("Fractured").objectReferenceValue = fr;
                }

                so.ApplyModifiedPropertiesWithoutUndo();

                prop.ChooseDebris(out var chosen, out var pose);
                Assert.AreSame(fractured2, chosen, "Görünen (seviye 2) modelin kırığı seçilmeli.");
                Assert.AreSame(tier2, pose);

                // FishNet gizli seviyenin çizicisini yeniden açabilir; gizli kaldığını forceRenderingOff söyler.
                var hidden = tier1.GetComponentInChildren<Renderer>();
                hidden.enabled = true;
                hidden.forceRenderingOff = true;
                prop.ChooseDebris(out chosen, out pose);
                Assert.AreSame(fractured2, chosen, "Gizli seviye, çizicisi açık olsa da seçilmemeli.");

                tier2.GetComponentInChildren<Renderer>().enabled = false;
                prop.ChooseDebris(out chosen, out pose);
                Assert.AreSame(generic, chosen, "Hiçbiri görünmüyorsa genel kırık kopya.");
                Assert.AreSame(intact, pose);

                Object.DestroyImmediate(generic);
                Object.DestroyImmediate(fractured1);
                Object.DestroyImmediate(fractured2);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Transform Model(string name, Transform parent, bool shown, out GameObject fractured)
        {
            var model = GameObject.CreatePrimitive(PrimitiveType.Cube);
            model.name = name;
            model.transform.SetParent(parent, false);
            model.GetComponent<Renderer>().enabled = shown;
            fractured = new GameObject(name + "_Fractured");
            return model.transform;
        }

        [Test]
        public void TierFractured_HasPhysicalPieces_InsideTheModel()
        {
            foreach (var model in TierDebrisSetup.Models.Keys)
            {
                var fractured = AssetDatabase.LoadAssetAtPath<GameObject>(TierDebrisSetup.FracturedPath(model));
                var intact = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Systems/Venue/Art/Kit/Models/" + model + ".fbx");
                Assert.IsNotNull(fractured, model + " kırık kopyası yok (Props seviye enkazı kurulumu).");
                Assert.IsNotNull(intact, model);
                Assert.IsNull(fractured.GetComponent<FishNet.Object.NetworkObject>(), "Enkaz ağ nesnesi değil.");

                var pieces = fractured.GetComponentsInChildren<MeshRenderer>();
                Assert.GreaterOrEqual(pieces.Length, 5, model + " en az 5 parça.");
                foreach (var piece in pieces)
                {
                    Assert.IsNotNull(piece.GetComponent<Rigidbody>(), piece.name);
                    Assert.IsFalse(piece.GetComponent<Rigidbody>().isKinematic, piece.name);
                    Assert.IsNotNull(piece.GetComponent<BoxCollider>(), piece.name);
                    Assert.IsTrue(piece.sharedMaterials.All(m => m != null && m.name == "Kit_B_" + model),
                        model + "/" + piece.name + " sağlam modelin pişmiş malzemesini kullanmalı.");
                }

                // Parçalar sağlam modelin kapladığı yerde: enkaz başka bir şeklin değil, görünenin kopyası.
                var whole = Bounds(intact.GetComponentsInChildren<MeshRenderer>());
                var broken = Bounds(pieces);
                whole.Expand(0.06f);
                Assert.IsTrue(whole.Contains(broken.min) && whole.Contains(broken.max), $"{model}: {broken} ⊄ {whole}");
                Assert.Greater(broken.size.x * broken.size.z, 0.5f * whole.size.x * whole.size.z, model + " parçalar modelin çoğunu kaplamalı.");
            }
        }

        private static Bounds Bounds(MeshRenderer[] renderers)
        {
            var root = renderers[0].transform.root;
            var b = new Bounds();
            var first = true;
            foreach (var r in renderers)
            {
                var mesh = r.GetComponent<MeshFilter>().sharedMesh.bounds;
                foreach (var corner in new[] { mesh.min, mesh.max, new Vector3(mesh.min.x, mesh.min.y, mesh.max.z), new Vector3(mesh.max.x, mesh.max.y, mesh.min.z) })
                {
                    var p = root.InverseTransformPoint(r.transform.TransformPoint(corner));
                    if (first)
                    {
                        b = new Bounds(p, Vector3.zero);
                        first = false;
                    }
                    else
                    {
                        b.Encapsulate(p);
                    }
                }
            }

            return b;
        }

        [Test]
        public void Venue_TablesAndChairs_HaveDebrisForEveryTier()
        {
            var open = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(VenuePath);
            var wasOpen = open.isLoaded;
            var scene = wasOpen ? open : EditorSceneManager.OpenScene(VenuePath, OpenSceneMode.Additive);
            try
            {
                var props = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<BreakableProp>(true))
                    .Where(p => p.name.StartsWith("CasinoTable_") || p.name.StartsWith("Chair_")).ToList();
                Assert.AreEqual(15, props.Count, "3 masa + 12 sandalye.");
                foreach (var prop in props)
                {
                    var tiers = prop.transform.Find("Intact").Cast<Transform>().Count(t => TierDebrisSetup.ModelOf(t.name) != null &&
                                                                                           TierDebrisSetup.Models.ContainsKey(TierDebrisSetup.ModelOf(t.name)));
                    Assert.AreEqual(3, tiers, prop.name + " üç seviye modeli");
                    Assert.AreEqual(3, prop.Variants.Count, prop.name + " her seviyeye bir kırık kopya");
                    foreach (var v in prop.Variants)
                    {
                        Assert.IsNotNull(v.Model, prop.name);
                        Assert.IsNotNull(v.Fractured, prop.name);
                        Assert.AreEqual(TierDebrisSetup.ModelOf(v.Model.name) + "_Fractured", v.Fractured.name, prop.name);
                    }
                }
            }
            finally
            {
                if (!wasOpen)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
    }
}
