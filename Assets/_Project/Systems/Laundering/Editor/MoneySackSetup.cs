using MrWashee.Player;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Laundering.Editor
{
    /// <summary>
    /// Para çuvalının prefab'ını kurar ve aklama ayarına bağlar (docs/04 "Para çuvalı"). Sahneye dokunmaz, tekrar
    /// çalıştırılabilir. Unity açıkken <c>MrWashee/Kurulum/Para Cuvali</c>, kapalıyken
    /// <c>-batchmode -executeMethod MrWashee.Laundering.Editor.MoneySackSetup.Run</c>.
    /// </summary>
    public static class MoneySackSetup
    {
        public const string PrefabPath = "Assets/_Project/Systems/Laundering/Prefabs/MoneySack.prefab";
        private const string ConfigPath = "Assets/_Project/Systems/Laundering/Data/LaunderingConfig.asset";
        private const string ModelPath = "Assets/_Project/Systems/Venue/Art/Kit/Models/Dev_MoneySack.fbx";
        private const string GrabbableCubePath = "Assets/_Project/Systems/Player/Testing/GrabbableCube.prefab";

        private static readonly Vector3 BoxSize = new Vector3(0.46f, 0.56f, 0.38f);
        private static readonly Vector3 BoxCenter = new Vector3(0f, -0.03f, 0f);
        private const float Mass = 5f;

        [MenuItem("MrWashee/Kurulum/Para Cuvali")]
        public static void Run()
        {
            if (AssetDatabase.LoadAssetAtPath<MoneySack>(PrefabPath) == null)
            {
                Build();
            }

            var config = new SerializedObject(AssetDatabase.LoadAssetAtPath<LaunderingConfig>(ConfigPath));
            config.FindProperty("_sackPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<MoneySack>(PrefabPath);
            config.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            // Ağ prefab listesi: yeni prefab'ın numarası her makinede aynı olsun.
            EditorApplication.ExecuteMenuItem("Tools/Fish-Networking/Utility/Refresh Default Prefabs");
            Debug.Log("[MoneySackSetup] Tamam: para çuvalı prefab'ı ve aklama ayarı hazır.");
        }

        private static void Build()
        {
            var root = PrefabUtility.LoadPrefabContents(GrabbableCubePath);
            try
            {
                root.name = "MoneySack";
                root.transform.localScale = Vector3.one;
                Object.DestroyImmediate(root.GetComponent<MeshRenderer>());
                Object.DestroyImmediate(root.GetComponent<MeshFilter>());
                var box = root.GetComponent<BoxCollider>();
                box.size = BoxSize;
                box.center = BoxCenter;
                root.GetComponent<Rigidbody>().mass = Mass;

                var model = new GameObject("Model");
                model.transform.SetParent(root.transform, false);
                PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath), model.transform);

                var sack = new SerializedObject(root.AddComponent<MoneySack>());
                sack.FindProperty("_grab").objectReferenceValue = root.GetComponent<GrabbableBody>();
                sack.FindProperty("_model").objectReferenceValue = model.transform;
                sack.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
