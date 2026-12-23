using System.Collections.Generic;
using System.Linq;
using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue.Tests
{
    /// <summary>
    /// Kedinin yerleri ve yolları gerçek sahnede (#187): eşyanın üstünde durur; içinde, havada ya da duvarda değildir. Çamaşırhanenin
    /// ara duvarı (#155) dururken de, yıkılınca da.
    /// </summary>
    public sealed class CatSpotsTests
    {
        private const int Layer = 31;
        private const float Look = 1f;
        private const float Tolerance = 0.03f;
        private const float HalfLength = 0.2f;
        private const float HalfWidth = 0.1f;
        private const float Dt = 0.05f;

        private static readonly string[] ScenePaths = { CatSetup.ScenePath, "Assets/_Project/Scenes/Venue_Laundromat.unity" };

        private readonly List<Scene> _scenes = new List<Scene>();
        private readonly List<GameObject> _furniture = new List<GameObject>();
        private readonly List<GameObject> _wall = new List<GameObject>();
        private CatConfig _config;

        [OneTimeSetUp]
        public void OpenVenue()
        {
            _config = AssetDatabase.LoadAssetAtPath<CatConfig>(CatSetup.ConfigPath);
            foreach (var path in ScenePaths)
            {
                _scenes.Add(EditorSceneManager.OpenScene(path, OpenSceneMode.Additive));
            }

            var rooms = new Bounds(_config.Door.A, Vector3.zero);
            foreach (var spot in _config.Spots)
            {
                rooms.Encapsulate(spot.Position);
                rooms.Encapsulate(spot.Foot);
            }

            foreach (var renderer in _scenes.SelectMany(s => s.GetRootGameObjects()).SelectMany(r => r.GetComponentsInChildren<MeshRenderer>()))
            {
                // İtilen, taşınan eşya (koli, şişe) hep aynı yerde durmaz.
                var filter = renderer.GetComponent<MeshFilter>();
                if (!renderer.enabled || filter == null || filter.sharedMesh == null || !renderer.bounds.Intersects(rooms)
                    || renderer.GetComponentInParent<Rigidbody>() != null)
                {
                    continue;
                }

                var copy = new GameObject(renderer.name) { hideFlags = HideFlags.HideAndDontSave, layer = Layer };
                copy.transform.SetPositionAndRotation(renderer.transform.position, renderer.transform.rotation);
                copy.transform.localScale = renderer.transform.lossyScale;
                copy.AddComponent<MeshCollider>().sharedMesh = filter.sharedMesh;
                _furniture.Add(copy);
                if (IsPartOf(renderer.transform, VenueRooms.WallObjectName(VenueRooms.LaundromatLeft)))
                {
                    _wall.Add(copy);
                }
            }

            Physics.SyncTransforms();
        }

        [OneTimeTearDown]
        public void CloseVenue()
        {
            _furniture.ForEach(Object.DestroyImmediate);
            _furniture.Clear();
            _wall.Clear();
            _scenes.ForEach(scene => EditorSceneManager.CloseScene(scene, true));
            _scenes.Clear();
        }

        [TearDown]
        public void PutTheWallBack() => ShowWall(true);

        [Test]
        public void SpotsBehindTheWall_NameTheirRoom()
        {
            var closed = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(VenueLayoutSetup.ConfigPath).LaundromatLeftArea();
            foreach (var spot in _config.Spots)
            {
                var inside = closed.Contains(new Vector2(spot.Position.x, spot.Position.z)) || closed.Contains(new Vector2(spot.Foot.x, spot.Foot.z));
                Assert.AreEqual(inside ? VenueRooms.LaundromatLeft : "", spot.Room ?? "", spot.Kind + " " + spot.Position);
            }

            Assert.IsTrue(string.IsNullOrEmpty(_config.Spots[_config.StartSpot].Room), "kedi açık yerde başlar");
        }

        [Test]
        public void EverySpot_IsOnTopOfSomething_WithRoomForTheCat()
        {
            foreach (var spot in _config.Spots)
            {
                AssertStands(spot.Position, spot.Yaw, spot.Kind + " " + spot.Position);
            }
        }

        [Test]
        public void EveryFoot_IsOnFreeFloor()
        {
            foreach (var spot in _config.Spots.Where(s => s.IsHigh))
            {
                var jump = spot.Position - spot.Foot;
                AssertStands(spot.Foot, Mathf.Atan2(jump.x, jump.z) * Mathf.Rad2Deg, spot.Kind + " dibi " + spot.Foot);
            }
        }

        /// <summary>Duvar dururken yalnızca açık yerler arasında gezer; yıkılınca hepsine gider.</summary>
        [TestCase(true)]
        [TestCase(false)]
        public void EveryRoute_PassesThroughNothing(bool wall)
        {
            Assert.IsNotEmpty(_wall, "ara duvar yok: MrWashee/Kurulum/Venue Kucuk Baslangic");
            ShowWall(wall);
            var spots = Enumerable.Range(0, _config.Spots.Count).Where(i => !wall || string.IsNullOrEmpty(_config.Spots[i].Room)).ToList();
            foreach (var from in spots)
            {
                foreach (var to in spots)
                {
                    if (from != to)
                    {
                        AssertFreeRoute(from, to);
                    }
                }
            }
        }

        private void ShowWall(bool show)
        {
            _wall.ForEach(piece => piece.SetActive(show));
            Physics.SyncTransforms();
        }

        private static bool IsPartOf(Transform t, string name)
        {
            for (; t != null; t = t.parent)
            {
                if (t.name == name)
                {
                    return true;
                }
            }

            return false;
        }

        private void AssertFreeRoute(int from, int to)
        {
            var body = new CatBody(_config.CreateRules(), _config.Spots, _config.Obstacles, _config.Door);
            body.Place(_config.Spots[from].Position, _config.Spots[from].Yaw, from);
            body.WalkTo(to);
            var last = body.Position;
            for (var t = 0f; t < 60f && body.Walking; t += Dt)
            {
                body.Tick(Dt);
                var step = body.Position - last;
                var side = Quaternion.Euler(0f, body.Yaw, 0f) * Vector3.right * HalfWidth;
                foreach (var height in new[] { 0.1f, 0.4f })
                {
                    foreach (var offset in new[] { -side, Vector3.zero, side })
                    {
                        var hit = Physics.Raycast(last + offset + Vector3.up * height, step.normalized, out var what, step.magnitude, 1 << Layer);
                        Assert.IsFalse(hit, $"{_config.Spots[from].Position} → {_config.Spots[to].Position}: {last} yerinde {(hit ? what.collider.name : "")} içinden geçti");
                    }
                }

                last = body.Position;
            }

            Assert.IsFalse(body.Walking, "varamadı: " + _config.Spots[to].Position);
        }

        /// <summary>Yukarıdan bakınca kedinin altındaki ilk yüzey bastığı yerdir; gövdesinin içine bir şey girmez.</summary>
        private static void AssertStands(Vector3 at, float yaw, string name)
        {
            var body = Quaternion.Euler(0f, yaw, 0f);
            var held = 0;
            var samples = 0;
            for (var along = -1; along <= 1; along++)
            {
                for (var across = -1; across <= 1; across++)
                {
                    var from = at + body * new Vector3(across * HalfWidth, 0f, along * HalfLength) + Vector3.up * Look;
                    var found = Physics.Raycast(from, Vector3.down, out var hit, Look + 0.5f, 1 << Layer);
                    var top = found ? hit.point.y : float.MinValue;
                    samples++;
                    held += Mathf.Abs(top - at.y) <= Tolerance ? 1 : 0;
                    Assert.LessOrEqual(top, at.y + Tolerance, name + ": içine giren eşya " + (found ? hit.collider.name : ""));
                }
            }

            Assert.GreaterOrEqual(held, samples * 2 / 3, name + ": altı boş");
        }
    }
}
