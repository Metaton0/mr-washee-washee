using System.Linq;
using FishNet.Object;
using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue.Tests
{
    /// <summary>Yaylı kapı (#199): itme kuralı, gerçek menteşe fiziği ve sahne bağlantıları.</summary>
    public sealed class SpringDoorTests
    {
        private static readonly SpringDoorRules Rules = new SpringDoorRules(0.9f, 0.45f, 0.3f, 0.12f, 2.5f);

        private static int Step(SpringDoorLogic logic, params (float depth, float speed)[] people)
        {
            logic.Begin();
            foreach (var (depth, speed) in people)
            {
                logic.Add(depth, speed, Rules);
            }

            return logic.End();
        }

        [Test]
        public void Opens_AwayFromWhoeverWalksIn()
        {
            Assert.AreEqual(1, Step(new SpringDoorLogic(), (-0.8f, 2f)), "sokaktan gelen içeri iter");
            Assert.AreEqual(-1, Step(new SpringDoorLogic(), (0.8f, -2f)), "içeriden çıkan dışarı iter");
        }

        [Test]
        public void StaysShut_ForPassersBy()
        {
            var logic = new SpringDoorLogic();
            Assert.AreEqual(0, Step(logic, (-0.8f, 0f)), "duran");
            Assert.AreEqual(0, Step(logic, (-0.8f, -2f)), "uzaklaşan");
            Assert.AreEqual(0, Step(logic, (-2f, 2f)), "henüz uzakta");
        }

        [Test]
        public void KeepsDirection_UntilTheDoorwayIsEmpty()
        {
            var logic = new SpringDoorLogic();
            Step(logic, (-0.8f, 2f));
            Assert.AreEqual(1, Step(logic, (0.3f, 2f)), "eşiği geçti");
            Assert.AreEqual(1, Step(logic, (0.7f, 2f), (0.8f, -2f)), "karşıdan gelen yönü çevirmez");
            Assert.AreEqual(0, Step(logic, (1.2f, 2f)), "geçti: yay kapatır");
        }

        [Test]
        public void ThrownBody_OpensFromFurtherAway()
        {
            Assert.AreEqual(0, Step(new SpringDoorLogic(), (1.6f, -2f)));
            Assert.AreEqual(-1, Step(new SpringDoorLogic(), (1.6f, -8f)));
        }

        [Test]
        public void Hinge_OpensBothWays_AndSwingsBack()
        {
            WithDoor((door, scene) =>
            {
                foreach (var direction in new[] { 1, -1 })
                {
                    door.Drive(direction);
                    var widest = 0f;
                    for (var i = 0; i < 40; i++)
                    {
                        scene.GetPhysicsScene().Simulate(0.02f);
                        widest = Mathf.Max(widest, door.Angle * direction);
                    }

                    Assert.Greater(widest, 80f, "yön " + direction + ": yeterince açılmadı, açı " + door.Angle);
                    door.Drive(0);
                    var crossed = false;
                    for (var i = 0; i < 250; i++)
                    {
                        scene.GetPhysicsScene().Simulate(0.02f);
                        crossed |= door.Angle * direction < -1f;
                    }

                    Assert.IsTrue(crossed, "yay kapıyı öbür yana da sallar");
                    Assert.Less(Mathf.Abs(door.Angle), 3f, "kapı kapalı duruşa dönmedi");
                }
            });
        }

        [Test]
        public void ThrownProp_KnocksTheLeafOpen()
        {
            WithDoor((door, scene) =>
            {
                var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                SceneManager.MoveGameObjectToScene(ball, scene);
                ball.transform.localScale = Vector3.one * 0.3f;
                ball.transform.position = door.transform.position + new Vector3(0.9f, 1.2f, -0.6f);
                var body = ball.AddComponent<Rigidbody>();
                body.useGravity = false;
                body.mass = 2f;
                body.linearVelocity = new Vector3(0f, 0f, 8f);
                var widest = 0f;
                for (var i = 0; i < 50; i++)
                {
                    scene.GetPhysicsScene().Simulate(0.02f);
                    widest = Mathf.Max(widest, door.Angle);
                }

                Assert.Greater(widest, 10f);
            });
        }

        [Test]
        public void Client_LeafIsOnlyAPicture()
        {
            WithDoor((door, _) =>
            {
                door.Simulate(false);
                Assert.IsTrue(door.GetComponentInChildren<Rigidbody>().isKinematic);
                Assert.IsTrue(door.GetComponentInChildren<BoxCollider>().isTrigger, "istemcide oyuncu tahmini kanada takılmamalı");
            });
        }

        [Test]
        public void VenueScene_HasWiredDoors_ThatFitTheOpening()
        {
            var scene = EditorSceneManager.OpenScene(VenueLayoutSetup.ScenePath, OpenSceneMode.Additive);
            try
            {
                foreach (var expected in SpringDoorSetup.Doors)
                {
                    var root = scene.GetRootGameObjects().SingleOrDefault(g => g.name == expected.name);
                    Assert.IsNotNull(root, expected.name + " yok: MrWashee/Kurulum/Yaylı Kapılar çalıştır.");
                    var door = root.GetComponent<SpringDoor>();
                    Assert.IsNotNull(door.Config, "ayar bağlı değil");
                    Assert.AreNotEqual(0L, new SerializedObject(root.GetComponent<NetworkObject>()).FindProperty("SceneId").longValue, "ağ sahne kimliği yok");
                    Assert.IsNotNull(root.GetComponent<NetworkObject>(), "NavMesh ağ nesnesi olmayan kapıyı duvar sayar");
                    Assert.IsTrue(root.GetComponentInChildren<Rigidbody>().isKinematic);
                    Assert.IsNotNull(root.GetComponentInChildren<HingeJoint>());
                    Assert.AreEqual(0f, door.Angle, 0.01f, "kapalı başlar");
                    var layout = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(VenueLayoutSetup.ConfigPath);
                    foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
                    {
                        CollectionAssert.AllItemsAreNotNull(r.sharedMaterials);
                        Assert.Less(Mathf.Abs(r.bounds.center.x - expected.x), 0.05f, "kanat boşluğun ortasında değil");
                        Assert.Less(r.bounds.max.x, root.transform.position.x + SpringDoorSetup.LeafWidth, "kol serbest kenardan dışarı taşıyor (#213)");
                        Assert.Less(r.bounds.max.y, layout.DoorHeight);
                        Assert.Greater(r.bounds.min.y, 0.01f, "kanat zemine sürtüyor");
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void WithDoor(System.Action<SpringDoor, Scene> check)
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var venue = EditorSceneManager.OpenScene(VenueLayoutSetup.ScenePath, OpenSceneMode.Additive);
                GameObject copy;
                try
                {
                    copy = Object.Instantiate(venue.GetRootGameObjects().Single(g => g.name == SpringDoorSetup.EntranceName));
                    SceneManager.MoveGameObjectToScene(copy, scene);
                }
                finally
                {
                    EditorSceneManager.CloseScene(venue, true);
                }

                var door = copy.GetComponent<SpringDoor>();
                door.Simulate(true);
                check(door, scene);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }
    }
}
