using System.Collections.Generic;
using System.Linq;
using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Venue.Tests
{
    /// <summary>Çamaşırhanenin ortası (#182): dekor kurulu, yollar ve durak noktaları boş.</summary>
    public sealed class LaundromatCenterTests
    {
        private const float BodyRadius = 0.35f;

        private static readonly Vector3 OldManSpot = new Vector3(0.5f, 0f, 3.8f);

        private static Transform Look() =>
            AssetDatabase.LoadAssetAtPath<GameObject>(LaundromatCenterSetup.PrefabPath).transform.Find(LaundromatCenterSetup.LookName);

        private static CatConfig Cat() => AssetDatabase.LoadAssetAtPath<CatConfig>(CatSetup.ConfigPath);

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        [Test]
        public void Prefab_HasIslandWithCollidersAndTwoAirers()
        {
            var look = Look();
            Assert.IsNotNull(look, "Kurulum çalışmamış: MrWashee/Kurulum/Çamaşırhane ortası");
            var island = look.Find(LaundromatCenterSetup.IslandName);
            Assert.IsNotNull(island);
            Assert.AreEqual(4, island.GetComponentsInChildren<BoxCollider>().Length);
            Assert.IsNotNull(island.GetComponent<CapsuleCollider>());
            var airers = look.Cast<Transform>().Where(t => t.name == LaundromatCenterSetup.AirerName).ToList();
            Assert.AreEqual(2, airers.Count);
            foreach (var r in look.GetComponentsInChildren<MeshRenderer>())
            {
                Assert.IsNotNull(r.GetComponent<MeshFilter>().sharedMesh, r.name);
                Assert.IsTrue(r.sharedMaterials.All(m => m != null), r.name);
            }
        }

        [Test]
        public void Airers_HangAboveHeads()
        {
            foreach (Transform airer in Look())
            {
                if (airer.name != LaundromatCenterSetup.AirerName)
                {
                    continue;
                }

                foreach (var r in airer.GetComponentsInChildren<Renderer>())
                {
                    Assert.Greater(r.bounds.min.y, 2.1f);
                    Assert.Less(r.bounds.max.y, 3.25f, "tavanın altında");
                }
            }
        }

        [Test]
        public void Island_LeavesSpotsAndRoutesFree()
        {
            var obstacle = Cat().Obstacles.Single();
            var island = Look().Find(LaundromatCenterSetup.IslandName).position;
            Assert.Less(Flat(island, obstacle.Position), 0.01f, "kedi engeli adanın yerinde");

            var spots = Cat().Spots.Select(s => s.Position).Append(OldManSpot).ToList();
            foreach (var spot in spots)
            {
                Assert.Greater(Flat(island, spot), obstacle.Radius + BodyRadius, "durak adanın dibinde: " + spot);
            }

            // Kapı-tezgah, kapı-depo kapısı ve tezgah-depo kapısı düz yürünür.
            var door = new Vector3(0f, 0f, 0.4f);
            var counter = new Vector3(-1.6f, 0f, 2.5f);
            var depot = new Vector3(3f, 0f, 9.8f);
            foreach (var (a, b) in new List<(Vector3, Vector3)> { (door, counter), (door, depot) })
            {
                var path = b - a;
                var t = Mathf.Clamp01(Vector3.Dot(island - a, path) / path.sqrMagnitude);
                Assert.Greater(Flat(island, a + (path * t)), obstacle.Radius + BodyRadius, a + " - " + b);
            }
        }
    }
}
