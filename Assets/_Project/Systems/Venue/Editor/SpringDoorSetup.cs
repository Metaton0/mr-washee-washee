using System;
using System.Linq;
using FishNet.Object;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Yaylı kapıları kurar (#199): Laundromat'taki sabit açık kapının yerine yalnızca kasayı koyar, kanadı ağ nesnesi olarak
    /// Venue sahnesine ekler. Tekrar çalıştırılabilir; başka nesneye dokunmaz.
    /// </summary>
    public static class SpringDoorSetup
    {
        public const string ConfigPath = "Assets/_Project/Systems/Venue/Data/SpringDoorConfig.asset";
        public const string EntranceName = "Door_Entrance";
        public const string LeafModel = "Ext_DoorLeaf";
        public const string FrameModel = "Ext_DoorFrame";
        private const string OldModel = "Ext_Door";

        /// <summary>Kasanın iç genişliği ve kanat; menteşe kasanın sol içinde.</summary>
        public const float LeafWidth = 1.19f;

        private const float LeafHeight = 2.2f;
        private const float LeafThickness = 0.06f;

        /// <summary>Kapılar: ad, boşluğun ortası (x), duvarın orta düzlemi (z). Depo girişinde perde (<c>CurtainDoor</c>) durur.</summary>
        public static readonly (string name, float x, float z)[] Doors =
        {
            (EntranceName, 0f, -0.1f)
        };

        [MenuItem("MrWashee/Kurulum/Yaylı Kapılar")]
        public static void Run()
        {
            CozyKitSetup.PrepareModels();
            var config = AssetDatabase.LoadAssetAtPath<SpringDoorConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SpringDoorConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            SwapEntranceFrame();
            var scene = EditorSceneManager.OpenScene(VenueLayoutSetup.ScenePath, OpenSceneMode.Single);
            // Tekil sahne açılışı yeni oluşturulan asset'in başvurusunu düşürür; açılıştan sonra yeniden yüklenir.
            config = AssetDatabase.LoadAssetAtPath<SpringDoorConfig>(ConfigPath);
            foreach (var door in Doors)
            {
                foreach (var old in scene.GetRootGameObjects().Where(g => g.name == door.name).ToArray())
                {
                    UnityEngine.Object.DestroyImmediate(old);
                }

                Build(scene, config, door.name, new Vector3(door.x - LeafWidth / 2f, 0f, door.z));
            }

            EnsureSceneIds(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[SpringDoorSetup] Tamam: " + Doors.Length + " kapı");
        }

        /// <summary>
        /// FishNet sahne kimliğini en çok 0,25 sn'de bir üretir; art arda eklenen nesneler 0 kalır ve istemcide görünmez.
        /// Aynı üretici burada bir kez, bütün sahne için çağrılır; var olan kimlikler değişmez.
        /// </summary>
        private static void EnsureSceneIds(Scene scene)
        {
            var create = typeof(NetworkObject).GetMethod("CreateSceneId", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            if (create == null)
            {
                throw new System.MissingMethodException("NetworkObject.CreateSceneId yok (FishNet sürümü değişti mi?)");
            }

            create.Invoke(null, new object[] { scene, false, 0 });
        }

        private static void SwapEntranceFrame()
        {
            var path = CozyKitSetup.RoomPrefabPath(KitRoom.Laundromat);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var scenery = root.transform.Find(StreetSetup.RootName);
                if (scenery == null)
                {
                    throw new InvalidOperationException("Önce MrWashee/Kurulum/Sokak ve Cephe çalışmalı.");
                }

                var old = scenery.Find(OldModel);
                if (old == null)
                {
                    return; // Kasa zaten yerinde.
                }

                var position = old.localPosition;
                UnityEngine.Object.DestroyImmediate(old.gameObject);
                StreetSetup.Place(scenery, FrameModel, position, 180f, true);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Build(Scene scene, SpringDoorConfig config, string name, Vector3 hinge)
        {
            var root = new GameObject(name);
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = hinge;
            // Ağ nesnesi: müşteri NavMesh'i (RuntimeNavMesh) kapıyı engel saymaz.
            root.AddComponent<NetworkObject>();
            var door = root.AddComponent<SpringDoor>();

            var leaf = new GameObject("Leaf");
            leaf.transform.SetParent(root.transform, false);
            StreetSetup.Place(leaf.transform, LeafModel, Vector3.zero, 180f, true);
            var bounds = leaf.GetComponentsInChildren<MeshRenderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            if (bounds.min.x < hinge.x - 0.1f || bounds.max.x < hinge.x + LeafWidth - 0.1f)
            {
                throw new InvalidOperationException("Kanat menteşeden +X'e uzanmıyor: " + bounds);
            }

            var box = leaf.AddComponent<BoxCollider>();
            box.center = new Vector3(LeafWidth / 2f, 0.03f + LeafHeight / 2f, 0f);
            box.size = new Vector3(LeafWidth - 0.02f, LeafHeight, LeafThickness);

            var body = leaf.AddComponent<Rigidbody>();
            body.mass = config.Mass;
            body.useGravity = false;
            body.isKinematic = true; // Host açınca SpringDoor serbest bırakır.
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

            var joint = leaf.AddComponent<HingeJoint>();
            joint.axis = Vector3.up;
            joint.anchor = Vector3.zero;
            joint.useLimits = true;
            joint.limits = new JointLimits { min = -config.MaxAngle, max = config.MaxAngle };
            joint.useSpring = true;
            joint.spring = new JointSpring { spring = config.ReturnSpring, damper = config.ReturnDamper, targetPosition = 0f };

            var so = new SerializedObject(door);
            so.FindProperty("_config").objectReferenceValue = config;
            so.FindProperty("_leaf").objectReferenceValue = body;
            so.FindProperty("_hinge").objectReferenceValue = joint;
            so.FindProperty("_leafCollider").objectReferenceValue = box;
            so.FindProperty("_width").floatValue = LeafWidth;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
