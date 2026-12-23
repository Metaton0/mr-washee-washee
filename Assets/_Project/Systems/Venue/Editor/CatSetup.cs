using FishNet.Object;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Mekan kedisi kurulumu (#145, docs/30). Tekrar çalıştırmak güvenli. Menü <c>MrWashee/Kurulum/Mekan Kedisi</c>;
    /// kapalıyken <c>-batchmode -executeMethod MrWashee.Venue.Editor.CatSetup.Run -quit</c>. Görünüş: CC0 kedi modeli (<c>Venue/Art/Cat</c>).
    /// </summary>
    public static class CatSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string ConfigPath = "Assets/_Project/Systems/Venue/Data/CatConfig.asset";
        public const string FurPath = CozyStyleSetup.MaterialFolder + "/Cozy_CatFur.mat";
        public const string ArtFolder = "Assets/_Project/Systems/Venue/Art/Cat";
        public const string ModelPath = ArtFolder + "/animal_cat.fbx";
        public const string ControllerPath = ArtFolder + "/Cat.controller";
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

            var animator = BuildVisual(root.transform, config);
            var so = new SerializedObject(controller);
            so.FindProperty("_config").objectReferenceValue = config;
            so.FindProperty("_visual").objectReferenceValue = animator.transform.parent;
            so.FindProperty("_animator").objectReferenceValue = animator;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureTexts();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[CatSetup] Tamam");
        }

        /// <summary>Kedi modeli (CC0, bkz. ASSETS.md): malzeme, animasyon ve ölçek.</summary>
        private static Animator BuildVisual(Transform parent, CatConfig config)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ModelPath);
            importer.animationType = ModelImporterAnimationType.Generic;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                clip.name = clip.name.Substring(clip.name.LastIndexOf('|') + 1);
                clip.loopTime = true;
            }

            importer.clipAnimations = clips;
            importer.SaveAndReimport();

            var visual = new GameObject("Visual").transform;
            visual.SetParent(parent, false);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath));
            go.name = "Cat";
            go.transform.SetParent(visual, false);
            go.transform.localScale = Vector3.one * config.ModelScale;
            var material = EnsureMaterial(FurPath, Color.white, 0.2f);
            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(ArtFolder + "/animal_cat_albedo.png"));
            foreach (var renderer in go.GetComponentsInChildren<Renderer>(true))
            {
                var shared = renderer.sharedMaterials;
                for (var i = 0; i < shared.Length; i++)
                {
                    shared[i] = material;
                }

                renderer.sharedMaterials = shared;
            }

            var animator = go.GetComponent<Animator>();
            animator = animator != null ? animator : go.AddComponent<Animator>();
            animator.runtimeAnimatorController = BuildController();
            animator.applyRootMotion = false;
            return animator;
        }

        // CatState adı (ve zıplama) → modeldeki klip.
        private static readonly string[][] StateClips =
        {
            new[] { "Idle", "idle" }, new[] { "Walking", "walk" }, new[] { "Sleeping", "sleep" },
            new[] { "Knocking", "attack" }, new[] { "Guarding", "sit" }, new[] { "Purring", "idle_alt" },
            new[] { CatController.JumpState, "jump" }
        };

        /// <summary>Animatör durumlarını kliplere bağlar; tek başına da çağrılabilir (sahneye dokunmaz).</summary>
        public static AnimatorController BuildController()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            }

            var machine = controller.layers[0].stateMachine;
            foreach (var row in StateClips)
            {
                AnimatorState state = null;
                foreach (var child in machine.states)
                {
                    state = child.state.name == row[0] ? child.state : state;
                }

                state = state != null ? state : machine.AddState(row[0]);
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(ModelPath))
                {
                    if (asset is AnimationClip clip && clip.name == row[1])
                    {
                        state.motion = clip;
                    }
                }

                if (state.motion == null)
                {
                    Debug.LogError("[CatSetup] Klip yok: " + row[1]);
                }
            }

            EditorUtility.SetDirty(controller);
            return controller;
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
