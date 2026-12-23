using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Kapıdan ve vitrinden görünen dünya (#159): sokak, karşı binalar, komşular, park etmiş arabalar; dükkanın kapısı, vitrin
    /// çerçevesi, tabelası ve üst katları. Yalnızca görünüş; tek collider sokağın uçlarındaki görünmez duvarlar (oyuncu boşluğa
    /// düşmesin). Kayık duran vitrin camlarını da boşluğa oturtur. Tekrar çalıştırılabilir, ışık pişirmez.
    /// </summary>
    public static class StreetSetup
    {
        public const string RootName = "Street_Scenery";
        public const string LimitsName = "Street_Limits";
        private const string PropsFolder = "Assets/_Project/Systems/Props/Prefabs/";
        private const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        private const float FrontZ = -0.2f;
        private const float StreetHalf = 9f;
        private const float StreetDepth = 7f;

        private static readonly (string model, Vector3 position, float yaw, bool shadow)[] Pieces =
        {
            ("Ext_Ground", new Vector3(0f, 0f, FrontZ), 180f, false),
            ("Ext_ShopFacade", new Vector3(0f, 0f, FrontZ), 180f, true),
            ("Ext_ShopSign", new Vector3(0f, 2.78f, FrontZ - 0.15f), 180f, false),
            ("Ext_Door", new Vector3(0f, 0f, FrontZ), 180f, true),
            // Karşı sıra
            ("Ext_BuildingC", new Vector3(1.2f, 0f, -13.4f), 0f, false),
            ("Ext_BuildingA", new Vector3(-6.4f, 0f, -13.4f), 0f, false),
            ("Ext_BuildingB", new Vector3(8.3f, 0f, -13.4f), 0f, false),
            ("Ext_BuildingD", new Vector3(14.7f, 0f, -13.4f), 0f, false),
            ("Ext_BuildingE", new Vector3(-13.8f, 0f, -13.4f), 0f, false),
            ("Ext_BuildingB", new Vector3(-20.7f, 0f, -13.4f), 0f, false),
            ("Ext_BuildingA", new Vector3(21.6f, 0f, -13.4f), 0f, false),
            // Komşular
            ("Ext_BuildingD", new Vector3(9.5f, 0f, FrontZ), 180f, false),
            ("Ext_BuildingE", new Vector3(16.6f, 0f, FrontZ), 180f, false),
            ("Ext_BuildingB", new Vector3(-9.3f, 0f, FrontZ), 180f, false),
            ("Ext_BuildingA", new Vector3(-15.9f, 0f, FrontZ), 180f, false),
            // Sokağın iki ucu
            ("Ext_BuildingC", new Vector3(29f, 0f, -7f), -90f, false),
            ("Ext_BuildingE", new Vector3(-29f, 0f, -7f), 90f, false),
            ("Ext_CarTaxi", new Vector3(-4.6f, 0f, -9.1f), 0f, true),
            ("Ext_CarBlue", new Vector3(5.6f, 0f, -9.1f), 180f, true),
            ("Ext_StreetLamp", new Vector3(-1.8f, 0.13f, -10.6f), 0f, true),
            ("Ext_StreetLamp", new Vector3(10.4f, 0.13f, -10.6f), 0f, true),
            ("Ext_Tree", new Vector3(3.6f, 0.13f, -11.2f), 0f, true),
            ("Ext_Tree", new Vector3(-8.4f, 0.13f, -11.2f), 40f, true),
            ("Ext_Tree", new Vector3(13f, 0.13f, -11.2f), 80f, true)
        };

        [MenuItem("MrWashee/Kurulum/Sokak ve Cephe")]
        public static void Run()
        {
            var kit = CozyKitSetup.PrepareModels();
            var path = CozyKitSetup.RoomPrefabPath(KitRoom.Laundromat);
            var windows = new float[2];
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                windows[0] = Center(root, "Shell/Wall_Front/Sill_1");
                windows[1] = Center(root, "Shell/Wall_Front/Sill_3");
                Build(root.transform, windows);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            Glaze(PropsFolder + "ShopWindow.prefab", kit["Kit_Glass"]);
            Glaze(PropsFolder + "Fractured/ShopWindow_Fractured.prefab", kit["Kit_Glass"]);
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            }

            MoveWindow(scene, "ShopWindow_Left", Mathf.Min(windows[0], windows[1]));
            MoveWindow(scene, "ShopWindow_Right", Mathf.Max(windows[0], windows[1]));
            // Deneme kasası (E ile renk değiştiren kutu) oyunun parçası değildi; gerçek eşyalar gelince kalkması yazılıydı.
            var crate = DeviceSetup.FindRoot(scene, "TestInteractableCube");
            if (crate != null)
            {
                UnityEngine.Object.DestroyImmediate(crate.gameObject);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[StreetSetup] Tamam");
        }

        private static float Center(GameObject root, string path)
        {
            var part = root.transform.Find(path);
            if (part == null)
            {
                throw new InvalidOperationException("Laundromat içinde yok: " + path);
            }

            return part.GetComponent<MeshRenderer>().bounds.center.x;
        }

        private static void Build(Transform root, float[] windows)
        {
            foreach (var name in new[] { RootName, LimitsName })
            {
                var old = root.Find(name);
                if (old != null)
                {
                    UnityEngine.Object.DestroyImmediate(old.gameObject);
                }
            }

            var scenery = new GameObject(RootName).transform;
            scenery.SetParent(root, false);
            foreach (var piece in Pieces)
            {
                Place(scenery, piece.model, piece.position, piece.yaw, piece.shadow);
            }

            foreach (var x in windows)
            {
                Place(scenery, "Ext_WindowFrame", new Vector3(x, 0f, FrontZ), 180f, true);
            }

            var limits = new GameObject(LimitsName).transform;
            limits.SetParent(root, false);
            Limit(limits, new Vector3(-StreetHalf, 1.5f, -StreetDepth * 0.5f), new Vector3(0.2f, 3f, StreetDepth));
            Limit(limits, new Vector3(StreetHalf, 1.5f, -StreetDepth * 0.5f), new Vector3(0.2f, 3f, StreetDepth));
            Limit(limits, new Vector3(0f, 1.5f, -StreetDepth), new Vector3(StreetHalf * 2f, 3f, 0.2f));
        }

        private static void Place(Transform parent, string model, Vector3 position, float yaw, bool shadow)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath(model));
            if (asset == null)
            {
                throw new InvalidOperationException("Model yok: " + model + " (Art/Kit/~Source/kit_build.py çalıştır)");
            }

            // FBX kökünün kendi dönüşü bozulmasın diye boş üst nesne.
            var pivot = new GameObject(model).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            pivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, pivot);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.receiveGI = ReceiveGI.LightProbes;
                r.lightProbeUsage = LightProbeUsage.Off; // Prob yalnızca içeride var; dışarısı gökyüzünden aydınlanır.
                // Karşı binalar dükkana gölge düşürmez: içerideki pişmiş güneş lekeleriyle çelişirdi.
                r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }

        private static void Limit(Transform parent, Vector3 center, Vector3 size)
        {
            var go = new GameObject("Limit");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = center;
            go.AddComponent<BoxCollider>().size = size;
        }

        private static void Glaze(string prefabPath, Material glass)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    r.sharedMaterial = glass;
                    r.shadowCastingMode = ShadowCastingMode.Off;
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void MoveWindow(Scene scene, string name, float x)
        {
            var window = DeviceSetup.FindRoot(scene, name);
            if (window == null)
            {
                throw new InvalidOperationException("Venue sahnesinde yok: " + name);
            }

            var p = window.position;
            window.position = new Vector3(x, p.y, p.z);
        }
    }
}
