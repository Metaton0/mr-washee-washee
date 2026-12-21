using System.Collections.Generic;
using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Venue.Tests
{
    /// <summary>Cozy dekor (#145): eşyalar, gizlenen parçalar, dokular ve lambri oyun mantığını bozmadan yerinde mi.</summary>
    public sealed class CozyKitSetupTests
    {
        private static CozyKitConfig Config()
        {
            var config = AssetDatabase.LoadAssetAtPath<CozyKitConfig>(CozyKitSetup.ConfigPath);
            Assert.IsNotNull(config, CozyKitSetup.ConfigPath);
            return config;
        }

        [Test]
        public void EveryPlacement_HasAModel()
        {
            foreach (var p in Config().Placements)
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath(p.Model)), p.Model);
            }
        }

        [Test]
        public void EveryPlacement_BelongsToAKnownRoom()
        {
            var config = Config();
            foreach (var p in config.Placements)
            {
                Assert.IsTrue(config.TryGetRoom(p.Room, out _), p.Model + " odası tanımsız: " + p.Room);
            }
        }

        [Test]
        public void RoomAnchors_HoldEveryPlacement()
        {
            var config = Config();
            foreach (var anchor in config.Rooms)
            {
                var expected = 0;
                foreach (var p in config.Placements)
                {
                    if (p.Room == anchor.Id)
                    {
                        expected++;
                    }
                }

                var root = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.RoomPrefabPath(anchor.Prefab));
                var kit = root.transform.Find(CozyKitSetup.RoomKitPath(anchor));
                Assert.IsNotNull(kit, anchor.Id);
                var placed = 0;
                foreach (Transform child in kit)
                {
                    // Seviye modelleri (#156, Tier_) yerleşim değil, Cozy eşyanın yanına eklenir.
                    if (!child.name.StartsWith(VenueTierSetup.TierPrefix, System.StringComparison.Ordinal))
                    {
                        placed++;
                    }
                }

                Assert.AreEqual(expected, placed, anchor.Id);
                Assert.AreEqual(anchor.Origin, kit.localPosition, anchor.Id);
            }
        }

        [Test]
        public void Decor_MovesWithItsRoom()
        {
            // Oda nesnesi taşınınca (mekan büyürken) eşyalar da aynı miktarda gider.
            var config = Config();
            Assert.IsTrue(config.TryGetRoom("depot", out var depot));
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.RoomPrefabPath(depot.Prefab)));
            try
            {
                var room = root.transform.Find(depot.Parent);
                var item = root.transform.Find(CozyKitSetup.RoomKitPath(depot)).GetChild(0);
                var before = item.position;
                room.position += new Vector3(3f, 0f, 2f);
                Assert.That(Vector3.Distance(before + new Vector3(3f, 0f, 2f), item.position), Is.LessThan(1e-4f));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void HiddenParts_KeepTheirColliders()
        {
            foreach (var hidden in Config().HiddenParts)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.RoomPrefabPath(hidden.Room));
                var part = root.transform.Find(hidden.Path);
                Assert.IsNotNull(part, hidden.Path);
                Assert.IsFalse(part.GetComponent<MeshRenderer>().enabled, hidden.Path + " görünür kalmış");
                var collider = part.GetComponent<Collider>();
                Assert.IsTrue(collider != null && collider.enabled, hidden.Path + " collider'ı yok");
            }
        }

        [Test]
        public void CounterModel_SitsUnderTheGameCounterTop()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.RoomPrefabPath(KitRoom.Laundromat));
            var top = root.transform.Find("Shell/Counter_Top");
            Assert.IsTrue(Config().TryGetRoom("laundromat", out var laundromat));
            var counter = root.transform.Find(CozyKitSetup.RoomKitPath(laundromat) + "/Counter");
            Assert.IsNotNull(top);
            Assert.IsNotNull(counter);
            var topY = CozyKitSetup.BoxBounds(top).max.y;
            var filter = counter.GetComponentInChildren<MeshFilter>();
            // Oyun düğmeleri greybox tezgahın üstünde durur; modelin tezgah yüzeyi o yükseklikte olmalı
            // (üstündeki kasa vb. daha yüksek olabilir).
            var nearTop = 0;
            foreach (var v in filter.sharedMesh.vertices)
            {
                var y = filter.transform.TransformPoint(v).y;
                if (y >= topY - 0.12f && y <= topY + 0.03f)
                {
                    nearTop++;
                }
            }

            Assert.That(nearTop, Is.GreaterThanOrEqualTo(8), "tezgah yüzeyi oyun tezgahı yüksekliğinde değil");
        }

        [Test]
        public void KitMaterials_MatchBlenderSpec()
        {
            var specs = CozyKitSetup.LoadSpecs();
            Assert.IsNotEmpty(specs);
            foreach (var spec in specs)
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>(CozyKitSetup.KitMaterialPath(spec.name));
                Assert.IsNotNull(material, spec.name);
                if (CozyKitSetup.PatternOf(spec.kind) == KitPattern.Flat)
                {
                    var c = material.GetColor("_BaseColor");
                    Assert.That(Mathf.Abs(c.r - spec.Color.r) + Mathf.Abs(c.g - spec.Color.g) + Mathf.Abs(c.b - spec.Color.b),
                        Is.LessThan(1e-3f), spec.name);
                }
                else
                {
                    Assert.IsNotNull(material.GetTexture("_BaseMap"), spec.name);
                }
            }
        }

        [Test]
        public void Surfaces_HaveRepeatingTextures()
        {
            foreach (var s in Config().Surfaces)
            {
                var importer = AssetImporter.GetAtPath(CozyKitSetup.TexturePath(s.Material)) as TextureImporter;
                Assert.IsNotNull(importer, s.Material);
                Assert.AreEqual(TextureWrapMode.Repeat, importer.wrapMode, s.Material);
                var normal = AssetImporter.GetAtPath(CozyKitSetup.NormalPath(s.Material)) as TextureImporter;
                Assert.IsNotNull(normal, s.Material + " normal haritası yok");
                Assert.AreEqual(TextureImporterType.NormalMap, normal.textureType, s.Material);
                Assert.IsNotNull(AssetImporter.GetAtPath(CozyKitSetup.MaskPath(s.Material)), s.Material + " parlaklık haritası yok");
            }
        }

        [Test]
        public void LaundromatWalls_HaveWainscot()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.RoomPrefabPath(KitRoom.Laundromat));
            foreach (var wall in new[] { "Shell/Wall_Left", "Shell/Wall_Right" })
            {
                Assert.IsNotNull(root.transform.Find(wall + "/" + CozyKitSetup.WainscotName), wall);
            }
        }

        [TestCase(KitPattern.Checker)]
        [TestCase(KitPattern.Tiles)]
        [TestCase(KitPattern.Plaster)]
        [TestCase(KitPattern.Wood)]
        [TestCase(KitPattern.Fabric)]
        [TestCase(KitPattern.Noise)]
        [TestCase(KitPattern.Carpet)]
        [TestCase(KitPattern.Wallpaper)]
        public void Patterns_AreDeterministic(KitPattern pattern)
        {
            var a = CozyTextures.Generate(pattern, Color.white, Color.black, 4, 32);
            var b = CozyTextures.Generate(pattern, Color.white, Color.black, 4, 32);
            Assert.AreEqual(a, b);
        }

        [Test]
        public void GroutIsMatteAndRecessed()
        {
            const int size = 256;
            CozyTextures.GenerateMaps(KitPattern.Tiles, 4, size, 4f, 0.25f, out var normal, out var mask);
            // (0,0) derz köşesi, (32,32) karonun ortası (256 px / 4 karo = 64 px).
            var center = 32 * size + 32;
            Assert.Less(mask[0].a, mask[center].a);
            Assert.AreEqual(128, normal[center].r, 3);
            Assert.AreEqual(128, normal[center].g, 3);
        }

        [Test]
        public void Noise_TilesAcrossEdges()
        {
            const int period = 8;
            Assert.AreEqual(CozyTextures.Noise(0f, 0.37f, period, 5), CozyTextures.Noise(1f, 0.37f, period, 5), 1e-4f);
            Assert.AreEqual(CozyTextures.Noise(0.61f, 0f, period, 5), CozyTextures.Noise(0.61f, 1f, period, 5), 1e-4f);
        }
    }
}
