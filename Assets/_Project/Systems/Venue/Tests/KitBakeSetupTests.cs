using System.Linq;
using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Venue.Tests
{
    /// <summary>Pişmiş kit eşyaları (#194): her satırın dokusu, malzemesi ve model eşlemesi eksiksiz.</summary>
    public sealed class KitBakeSetupTests
    {
        private const int TriangleBudget = 12000;

        [Test]
        public void Entries_HaveMaterialWithAllMaps()
        {
            foreach (var e in KitBakeSetup.LoadEntries())
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(CozyKitSetup.KitMaterialPath(e.MaterialName));
                Assert.IsNotNull(m, e.ad);
                foreach (var (slot, path) in new[]
                         {
                             ("_BaseMap", e.ColorPath), ("_MetallicGlossMap", e.MaskPath), ("_OcclusionMap", e.MaskPath), ("_BumpMap", e.NormalPath)
                         })
                {
                    Assert.AreEqual(path, AssetDatabase.GetAssetPath(m.GetTexture(slot)), $"{e.ad} {slot}");
                }

                Assert.IsTrue(m.IsKeywordEnabled("_NORMALMAP") && m.IsKeywordEnabled("_METALLICSPECGLOSSMAP") && m.IsKeywordEnabled("_OCCLUSIONMAP"), e.ad);
            }
        }

        [Test]
        public void Textures_ColorIsSrgb_MaskAndNormalAreLinear()
        {
            foreach (var e in KitBakeSetup.LoadEntries())
            {
                Assert.IsTrue(Importer(e.ColorPath).sRGBTexture, e.ColorPath);
                Assert.IsFalse(Importer(e.MaskPath).sRGBTexture, e.MaskPath);
                Assert.AreEqual(TextureImporterType.NormalMap, Importer(e.NormalPath).textureType, e.NormalPath);
            }
        }

        [Test]
        public void Models_UseTheirBakedMaterial_AndStayInBudget()
        {
            foreach (var e in KitBakeSetup.LoadEntries())
            {
                foreach (var model in e.modeller)
                {
                    var root = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath(model));
                    Assert.IsNotNull(root, model);
                    var used = root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).ToArray();
                    Assert.IsTrue(used.All(m => m != null && AssetDatabase.GetAssetPath(m).EndsWith(".mat")), $"{model}: bağlanmamış malzeme yuvası");
                    Assert.IsTrue(used.Any(m => m.name == e.MaterialName), $"{model}: {e.MaterialName} yok");
                    var triangles = root.GetComponentsInChildren<MeshFilter>(true).Sum(f => f.sharedMesh.triangles.Length / 3);
                    Assert.LessOrEqual(triangles, TriangleBudget, model);
                }
            }
        }

        private static TextureImporter Importer(string path)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.IsNotNull(importer, path);
            return importer;
        }
    }
}
