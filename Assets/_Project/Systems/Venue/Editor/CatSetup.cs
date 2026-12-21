using FishNet.Object;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Mekan kedisi kurulumu (#145, docs/30). Tekrar çalıştırmak güvenli. Menü <c>MrWashee/Kurulum/Mekan Kedisi</c>;
    /// kapalıyken <c>-batchmode -executeMethod MrWashee.Venue.Editor.CatSetup.Run -quit</c>. Görünüş greybox (ilkel şekiller).
    /// </summary>
    public static class CatSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string ConfigPath = "Assets/_Project/Systems/Venue/Data/CatConfig.asset";
        public const string FurPath = CozyStyleSetup.MaterialFolder + "/Cozy_CatFur.mat";
        public const string AccentPath = CozyStyleSetup.MaterialFolder + "/Cozy_CatAccent.mat";
        public const string RootName = "Venue_Cat";

        private static readonly string[][] UiTexts =
        {
            new[] { "venue.cat.pet", "Kediyi sev", "Pet the cat" }
        };

        [MenuItem("MrWashee/Kurulum/Mekan Kedisi")]
        public static void Run()
        {
            // Sahne önce açılır: Single açılış kullanılmayan asset'leri boşaltır, önceden yüklenen referanslar kopar.
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (AssetDatabase.LoadAssetAtPath<CatConfig>(ConfigPath) == null)
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CatConfig>(), ConfigPath);
                AssetDatabase.SaveAssets();
            }

            var config = AssetDatabase.LoadAssetAtPath<CatConfig>(ConfigPath);
            var fur = EnsureMaterial(FurPath, config.FurColor, 0.15f);
            var accent = EnsureMaterial(AccentPath, config.AccentColor, 0.3f);

            var root = FindOrCreate(scene, RootName);
            GetOrAdd<NetworkObject>(root);
            var controller = GetOrAdd<CatController>(root);
            var trigger = GetOrAdd<SphereCollider>(root);
            trigger.isTrigger = true;
            trigger.radius = config.InteractRadius;
            trigger.center = new Vector3(0f, config.InteractRadius * 0.6f, 0f);
            var start = config.Spots.Count > 0 ? config.Spots[Mathf.Clamp(config.StartSpot, 0, config.Spots.Count - 1)].Position : Vector3.zero;
            root.transform.SetPositionAndRotation(start, Quaternion.identity);

            var old = root.transform.Find("Visual");
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            var visual = BuildVisual(root.transform, fur, accent);
            var so = new SerializedObject(controller);
            so.FindProperty("_config").objectReferenceValue = config;
            so.FindProperty("_visual").objectReferenceValue = visual;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureTexts();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[CatSetup] Tamam");
        }

        /// <summary>Oturan bir kedi: gövde, baş, kulaklar, kuyruk, gözler, bacaklar (yaklaşık 0,45 m boy).</summary>
        private static Transform BuildVisual(Transform parent, Material fur, Material accent)
        {
            var visual = new GameObject("Visual").transform;
            visual.SetParent(parent, false);
            Part(visual, "Body", PrimitiveType.Sphere, new Vector3(0f, 0.17f, 0f), new Vector3(0.24f, 0.2f, 0.42f), Vector3.zero, fur);
            Part(visual, "Head", PrimitiveType.Sphere, new Vector3(0f, 0.3f, 0.22f), new Vector3(0.18f, 0.17f, 0.17f), Vector3.zero, fur);
            Part(visual, "Ear_L", PrimitiveType.Cube, new Vector3(-0.05f, 0.39f, 0.22f), new Vector3(0.05f, 0.06f, 0.03f), new Vector3(0f, 0f, 45f), fur);
            Part(visual, "Ear_R", PrimitiveType.Cube, new Vector3(0.05f, 0.39f, 0.22f), new Vector3(0.05f, 0.06f, 0.03f), new Vector3(0f, 0f, 45f), fur);
            Part(visual, "Tail", PrimitiveType.Capsule, new Vector3(0f, 0.27f, -0.27f), new Vector3(0.04f, 0.14f, 0.04f), new Vector3(-35f, 0f, 0f), fur);
            Part(visual, "Eye_L", PrimitiveType.Sphere, new Vector3(-0.04f, 0.32f, 0.3f), Vector3.one * 0.025f, Vector3.zero, accent);
            Part(visual, "Eye_R", PrimitiveType.Sphere, new Vector3(0.04f, 0.32f, 0.3f), Vector3.one * 0.025f, Vector3.zero, accent);
            Part(visual, "Nose", PrimitiveType.Sphere, new Vector3(0f, 0.29f, 0.31f), Vector3.one * 0.018f, Vector3.zero, accent);
            foreach (var x in new[] { -0.07f, 0.07f })
            {
                foreach (var z in new[] { -0.12f, 0.12f })
                {
                    Part(visual, $"Leg_{(x < 0 ? "L" : "R")}{(z < 0 ? "B" : "F")}", PrimitiveType.Cube, new Vector3(x, 0.05f, z),
                        new Vector3(0.05f, 0.1f, 0.05f), Vector3.zero, fur);
                }
            }

            return visual;
        }

        private static void Part(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Vector3 euler, Material material)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.transform.localRotation = Quaternion.Euler(euler);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.receiveGI = ReceiveGI.LightProbes;
        }

        private static Material EnsureMaterial(string path, Color color, float smoothness)
        {
            if (!AssetDatabase.IsValidFolder(CozyStyleSetup.MaterialFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Systems/Venue/Materials", "Cozy");
            }

            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", color);
            material.color = color;
            material.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void EnsureTexts()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            if (collection == null)
            {
                Debug.LogError("[CatSetup] UI tablosu yok.");
                return;
            }

            foreach (var row in UiTexts)
            {
                if (collection.SharedData.GetEntry(row[0]) == null)
                {
                    collection.SharedData.AddKey(row[0]);
                }

                foreach (var table in collection.StringTables)
                {
                    var value = table.LocaleIdentifier.Code == "tr" ? row[1] : row[2];
                    var entry = table.GetEntry(row[0]);
                    if (entry == null)
                    {
                        table.AddEntry(row[0], value);
                    }
                    else if (string.IsNullOrEmpty(entry.Value))
                    {
                        entry.Value = value;
                    }

                    EditorUtility.SetDirty(table);
                }
            }

            EditorUtility.SetDirty(collection.SharedData);
        }

        private static GameObject FindOrCreate(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }

            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component =>
            go.TryGetComponent<T>(out var existing) ? existing : go.AddComponent<T>();
    }
}
