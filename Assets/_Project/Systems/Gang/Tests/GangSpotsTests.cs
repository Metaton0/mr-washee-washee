using System.Collections.Generic;
using System.Linq;
using FishNet.Component.Transforming;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace MrWashee.Gang.Tests
{
    /// <summary>Lider ve zarf gerçek sahnede (#187): zarf tezgahın boş yerinde, lider sıranın başındakinin yerinde değil.</summary>
    public sealed class GangSpotsTests
    {
        private const int Layer = 31;
        private const float CounterTop = 1.115f;
        private const float Tolerance = 0.01f;
        private const string PrefabFolder = "Assets/_Project/Systems/Gang/Prefabs/";

        private static readonly string[] ScenePaths = { "Assets/_Project/Scenes/Venue.unity", "Assets/_Project/Scenes/Venue_Laundromat.unity" };

        private readonly List<Scene> _scenes = new List<Scene>();
        private readonly List<GameObject> _things = new List<GameObject>();
        private Transform _leaderSpot;
        private Transform _paySpot;

        [OneTimeSetUp]
        public void OpenVenue()
        {
            foreach (var path in ScenePaths)
            {
                _scenes.Add(EditorSceneManager.OpenScene(path, OpenSceneMode.Additive));
            }

            var gang = new SerializedObject(All<GangController>().First());
            _leaderSpot = (Transform)gang.FindProperty("_leaderSpot").objectReferenceValue;
            _paySpot = (Transform)gang.FindProperty("_paySpot").objectReferenceValue;
            var near = new Bounds(_paySpot.position, Vector3.one * 3f);
            foreach (var renderer in All<MeshRenderer>().Where(r => r.enabled && r.bounds.Intersects(near)))
            {
                var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh != null)
                {
                    var copy = new GameObject(renderer.name) { hideFlags = HideFlags.HideAndDontSave, layer = Layer };
                    copy.transform.SetPositionAndRotation(renderer.transform.position, renderer.transform.rotation);
                    copy.transform.localScale = renderer.transform.lossyScale;
                    copy.AddComponent<MeshCollider>().sharedMesh = mesh;
                    _things.Add(copy);
                }
            }

            Physics.SyncTransforms();
        }

        [OneTimeTearDown]
        public void CloseVenue()
        {
            _things.ForEach(Object.DestroyImmediate);
            _things.Clear();
            _scenes.ForEach(scene => EditorSceneManager.CloseScene(scene, true));
            _scenes.Clear();
        }

        [Test]
        public void Envelope_LiesOnTheEmptyCounter()
        {
            var envelope = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "GangPayEnvelope.prefab"), _paySpot.position, _paySpot.rotation);
            var size = envelope.GetComponentsInChildren<Renderer>().First(r => r.enabled).bounds;
            Object.DestroyImmediate(envelope);
            Assert.AreEqual(CounterTop, size.min.y, Tolerance, "zarf tezgahın üstünde yatar");
            for (var x = 0; x <= 4; x++)
            {
                for (var z = 0; z <= 4; z++)
                {
                    AssertCounter(new Vector3(Mathf.Lerp(size.min.x, size.max.x, x / 4f), 0f, Mathf.Lerp(size.min.z, size.max.z, z / 4f)));
                }
            }
        }

        [Test]
        public void Leader_LeansOnTheCounter_BesideTheQueue()
        {
            var leader = new SerializedObject(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "GangLeader.prefab").GetComponent<GangLeader>());
            var palm = _leaderSpot.TransformPoint(leader.FindProperty("_palm").vector3Value);
            Assert.AreEqual(CounterTop, palm.y, Tolerance, "avucu tezgahın üstünde");
            AssertCounter(palm);

            var queueHead = All<Transform>().First(t => t.name == "CounterCustomer").position;
            Assert.Greater(Vector3.Distance(queueHead, _leaderSpot.position), 0.8f, "sıranın başındaki müşterinin yerinde durmaz");
        }

        [Test]
        public void Leader_IsWalkedByTheHost()
        {
            var leader = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabFolder + "GangLeader.prefab");
            Assert.IsFalse(leader.GetComponent<NavMeshAgent>().enabled, "istemcide NavMesh yok");
            Assert.IsFalse(new SerializedObject(leader.GetComponent<NetworkTransform>()).FindProperty("_clientAuthoritative").boolValue);
        }

        private IEnumerable<T> All<T>() where T : Component =>
            _scenes.SelectMany(s => s.GetRootGameObjects()).SelectMany(r => r.GetComponentsInChildren<T>(true));

        private static void AssertCounter(Vector3 at)
        {
            at.y = CounterTop + 0.5f;
            Assert.IsTrue(Physics.Raycast(at, Vector3.down, out var hit, 1f, 1 << Layer), at + " altında tezgah yok");
            Assert.AreEqual(CounterTop, hit.point.y, Tolerance, $"{at} yerinde {hit.collider.name} duruyor");
        }
    }
}
