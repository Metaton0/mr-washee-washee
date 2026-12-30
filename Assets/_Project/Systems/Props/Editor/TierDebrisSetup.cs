using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Props.Editor
{
    /// <summary>
    /// Gazino masası ve sandalyesinin enkazını o an görünen seviye modelinden yapar (hata: köhne plastik masa kırılınca
    /// Cozy masanın yeşil çuha kutuları düşüyordu, masa "yok oluyor" gibi görünüyordu). Tekrar çalıştırılabilir.
    /// Menü <c>MrWashee/Kurulum/Props (seviye enkazı)</c>. Sıra: Props (mekan eşyaları) → Venue seviyeleri
    /// (<c>VenueTierSetup</c>, <c>Tier_N_*</c> modellerini koyar) → bu.
    /// </summary>
    /// <remarks>
    /// Parçalar aynı kit modelinden Blender'da kesilir (<c>Venue/Art/Kit/~Source/kit_fracture.py</c>,
    /// <c>Venue/Art/Kit/Models/Fractured</c>). Her parçaya kutu çarpıştırıcı ve <c>Rigidbody</c>; malzemeler kit malzemeleri.
    /// <c>Venue.unity</c>'deki her <see cref="BreakableProp"/>'un <c>Intact/Tier_N_Model</c> çocukları için
    /// <see cref="BreakableProp.DebrisVariant"/> yazılır; kırılınca görünen modelinki seçilir.
    /// </remarks>
    public static class TierDebrisSetup
    {
        public const string TierPrefix = "Tier_";
        public const string PrefabDir = "Assets/_Project/Systems/Props/Prefabs/Fractured/Tier/";

        private const string KitDir = "Assets/_Project/Systems/Venue/Art/Kit/";
        private const string FracturedModelDir = KitDir + "Models/Fractured/";
        private const string KitMaterialDir = KitDir + "Materials/";

        /// <summary>Seviye modeli → kırık kopyanın toplam kütlesi (kg). Masa ve sandalyenin sağlam kütlesine yakın.</summary>
        public static readonly Dictionary<string, float> Models = new Dictionary<string, float>
        {
            { "CasinoTable_Plastic", 12f },
            { "CasinoTable_Wood", 20f },
            { "CasinoTable_Cozy", 24f },
            { "Chair_Folding", 3f },
            { "Chair_Wood", 5f },
            { "Chair_Cozy", 6f },
        };

        public static string FracturedPath(string model) => PrefabDir + model + "_Fractured.prefab";

        public static string FracturedModelPath(string model) => FracturedModelDir + model + "_Fractured.fbx";

        [MenuItem("MrWashee/Kurulum/Props (seviye enkazı)")]
        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(PrefabDir.TrimEnd('/')))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Systems/Props/Prefabs/Fractured", "Tier");
            }

            var built = new Dictionary<string, GameObject>();
            foreach (var pair in Models)
            {
                Remap(FracturedModelPath(pair.Key));
                var prefab = BuildFractured(pair.Key, pair.Value);
                if (prefab != null)
                {
                    built[pair.Key] = prefab;
                }
            }

            var wired = WireScene(built);
            AssetDatabase.SaveAssets();
            Debug.Log($"[TierDebrisSetup] Tamam: {built.Count} kırık kopya, {wired} eşyaya seviye enkazı bağlandı.");
        }

        private static void Remap(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
            {
                return;
            }

            var changed = importer.animationType != ModelImporterAnimationType.None || importer.importAnimation ||
                          importer.importCameras || importer.importLights;
            importer.animationType = ModelImporterAnimationType.None;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            var map = importer.GetExternalObjectMap();
            foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (!(asset is Material embedded))
                {
                    continue;
                }

                var kit = AssetDatabase.LoadAssetAtPath<Material>(KitMaterialDir + embedded.name + ".mat");
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name);
                if (kit != null && (!map.TryGetValue(id, out var current) || current != kit))
                {
                    importer.AddRemap(id, kit);
                    changed = true;
                }
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        private static GameObject BuildFractured(string model, float mass)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(FracturedModelPath(model));
            if (source == null)
            {
                Debug.LogError($"[TierDebrisSetup] Kırık model yok: {FracturedModelPath(model)} (kit_fracture.py çalıştır).");
                return null;
            }

            var root = new GameObject(model + "_Fractured");
            try
            {
                var renderers = source.GetComponentsInChildren<MeshRenderer>(true);
                var volumes = new float[renderers.Length];
                var total = 0f;
                for (var i = 0; i < renderers.Length; i++)
                {
                    var size = renderers[i].GetComponent<MeshFilter>().sharedMesh.bounds.size;
                    volumes[i] = Mathf.Max(size.x * size.y * size.z, 1e-4f);
                    total += volumes[i];
                }

                for (var i = 0; i < renderers.Length; i++)
                {
                    var r = renderers[i];
                    var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                    var piece = new GameObject(r.name);
                    piece.transform.SetParent(root.transform, false);
                    // Sağlam modelle aynı çerçeve: parçanın yeri FBX kökene göre.
                    piece.transform.localPosition = source.transform.InverseTransformPoint(r.transform.position);
                    piece.transform.localRotation = Quaternion.Inverse(source.transform.rotation) * r.transform.rotation;
                    piece.transform.localScale = r.transform.lossyScale;
                    piece.AddComponent<MeshFilter>().sharedMesh = mesh;
                    piece.AddComponent<MeshRenderer>().sharedMaterials = r.sharedMaterials;
                    var box = piece.AddComponent<BoxCollider>();
                    box.center = mesh.bounds.center;
                    box.size = Vector3.Max(mesh.bounds.size, Vector3.one * 0.02f);
                    var body = piece.AddComponent<Rigidbody>();
                    body.mass = Mathf.Max(0.1f, mass * volumes[i] / total);
                    body.interpolation = RigidbodyInterpolation.Interpolate;
                    body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
                }

                return PrefabUtility.SaveAsPrefabAsset(root, FracturedPath(model));
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary><c>Tier_N_Model</c> çocuğunun model adı (N tek hane, VenueTierSetup).</summary>
        public static string ModelOf(string childName)
        {
            if (!childName.StartsWith(TierPrefix, System.StringComparison.Ordinal))
            {
                return null;
            }

            var underscore = childName.IndexOf('_', TierPrefix.Length);
            return underscore < 0 ? null : childName.Substring(underscore + 1);
        }

        private static int WireScene(Dictionary<string, GameObject> built)
        {
            var scene = OpenVenue();
            var count = 0;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var prop in root.GetComponentsInChildren<BreakableProp>(true))
                {
                    var intact = prop.transform.Find("Intact");
                    var so = new SerializedObject(prop);
                    var list = so.FindProperty("_variants");
                    list.ClearArray();
                    if (intact != null)
                    {
                        foreach (Transform child in intact)
                        {
                            var model = ModelOf(child.name);
                            if (model == null || !built.TryGetValue(model, out var fractured))
                            {
                                continue;
                            }

                            list.InsertArrayElementAtIndex(list.arraySize);
                            var item = list.GetArrayElementAtIndex(list.arraySize - 1);
                            item.FindPropertyRelative("Model").objectReferenceValue = child;
                            item.FindPropertyRelative("Fractured").objectReferenceValue = fractured;
                        }
                    }

                    so.ApplyModifiedPropertiesWithoutUndo();
                    if (list.arraySize > 0)
                    {
                        count++;
                    }
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            return count;
        }

        private static Scene OpenVenue()
        {
            const string path = VenuePropsSetup.ScenePath;
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var open = SceneManager.GetSceneAt(i);
                if (open.path == path)
                {
                    return open;
                }
            }

            return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
        }
    }
}
