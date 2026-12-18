using FishNet.Object;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Laundering.Editor
{
    /// <summary>
    /// Aklamayı ve yazar kasayı Venue'ye kurar (docs/17 "Kurulum scriptleri"). Tekrar çalıştırılabilir.
    /// Unity açıkken <c>MrWashee/Kurulum/Laundering</c>, kapalıyken
    /// <c>Unity.exe -batchmode -nographics -projectPath . -executeMethod MrWashee.Laundering.Editor.LaunderingSetup.Run -quit</c>.
    /// </summary>
    /// <remarks>
    /// Kurulan: <c>Laundering_Logic</c> (<see cref="LaunderingController"/> + <see cref="LaunderingConfig"/>) ve gazino tarafında,
    /// perde geçidinin yanında greybox yazar kasa <c>Laundering_CashRegister</c> (<see cref="CashRegisterInteractable"/>; fiş
    /// beklerken üstünde yeşil ekran yanar). Makinedeki aklama eylemini <c>VenueSession</c> bağlar, burada iş yok.
    /// Öneri: kasanın yeri tasarımda yok; gazinodan çıkan müşterinin geçtiği perdenin gazino tarafına kondu.
    /// </remarks>
    public static class LaunderingSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string ConfigPath = "Assets/_Project/Systems/Laundering/Data/LaunderingConfig.asset";
        public const string LogicName = "Laundering_Logic";
        public const string RegisterName = "Laundering_CashRegister";
        public const string DisplayName = "PendingDisplay";

        private const string CurtainAnchor = "CurtainPassage";
        private static readonly Vector3 RegisterOffset = new Vector3(1.4f, 0f, 1.0f);

        [MenuItem("MrWashee/Kurulum/Laundering")]
        public static void Run()
        {
            var scene = OpenVenue();
            var anchorScenes = OpenAnchorScenes();
            try
            {
                RunIn(scene);
            }
            finally
            {
                foreach (var opened in anchorScenes)
                {
                    EditorSceneManager.CloseScene(opened, true);
                }
            }
        }

        private static void RunIn(Scene scene)
        {
            var config = AssetDatabase.LoadAssetAtPath<LaunderingConfig>(ConfigPath);
            var curtain = FindAnchor(scene, CurtainAnchor);
            if (config == null || curtain == null)
            {
                Debug.LogError($"[LaunderingSetup] Eksik: {(config == null ? ConfigPath : CurtainAnchor)}.");
                return;
            }

            var logic = FindOrCreate(scene, LogicName);
            var controller = GetOrAdd<LaunderingController>(logic);
            var so = new SerializedObject(controller);
            so.FindProperty("_config").objectReferenceValue = config;
            so.ApplyModifiedPropertiesWithoutUndo();

            var register = FindOrCreate(scene, RegisterName);
            register.transform.SetPositionAndRotation(curtain.position + curtain.rotation * RegisterOffset, curtain.rotation);
            GetOrAdd<NetworkObject>(register);

            // Greybox gövde: 0,8 x 1,1 x 0,6 kutu (çarpıştırıcısı bakınca vurulur).
            var body = GetOrAdd<BoxCollider>(register);
            body.center = new Vector3(0f, 0.55f, 0f);
            body.size = new Vector3(0.8f, 1.1f, 0.6f);
            var visual = FindChild(register.transform, "Body") ?? CreatePrimitiveChild(register.transform, "Body");
            visual.localPosition = new Vector3(0f, 0.55f, 0f);
            visual.localScale = new Vector3(0.8f, 1.1f, 0.6f);

            var display = FindChild(register.transform, DisplayName) ?? CreatePrimitiveChild(register.transform, DisplayName);
            display.localPosition = new Vector3(0f, 1.2f, 0f);
            display.localScale = new Vector3(0.4f, 0.2f, 0.05f);
            var renderer = display.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = GreenMaterial();
            }

            var interactable = GetOrAdd<CashRegisterInteractable>(register);
            var iso = new SerializedObject(interactable);
            iso.FindProperty("_controller").objectReferenceValue = controller;
            iso.FindProperty("_pendingDisplay").objectReferenceValue = display.gameObject;
            iso.ApplyModifiedPropertiesWithoutUndo();
            display.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[LaunderingSetup] Tamam: {LogicName}, {RegisterName} ({ScenePath}).");
        }

        private static Material GreenMaterial()
        {
            const string path = "Assets/_Project/Systems/Laundering/Data/CashRegisterPending.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { color = new Color(0.2f, 0.8f, 0.3f) };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static Transform CreatePrimitiveChild(Transform parent, string name)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static Transform FindChild(Transform parent, string name)
        {
            var child = parent.Find(name);
            return child;
        }

        // Çapalar (TableSlot_N, Counter_Top, CurtainPassage, Bar_Top) Venue'nin alt sahnelerindeki prefab'larda
        // (Venue_Laundromat, Venue_BackRoom, Venue_Bar). Kurulum onları geçici açar, yalnızca konum okur, kaydetmeden kapatır.
        private static readonly string[] AnchorScenes =
        {
            "Assets/_Project/Scenes/Venue_Laundromat.unity",
            "Assets/_Project/Scenes/Venue_BackRoom.unity",
            "Assets/_Project/Scenes/Venue_Bar.unity",
        };

        private static System.Collections.Generic.List<Scene> OpenAnchorScenes()
        {
            var opened = new System.Collections.Generic.List<Scene>();
            foreach (var path in AnchorScenes)
            {
                var existing = SceneManager.GetSceneByPath(path);
                if ((!existing.IsValid() || !existing.isLoaded) && System.IO.File.Exists(path))
                {
                    opened.Add(EditorSceneManager.OpenScene(path, OpenSceneMode.Additive));
                }
            }

            return opened;
        }

        /// <summary>Çapayı önce Venue'de, yoksa açık alt sahnelerde arar.</summary>
        private static Transform FindAnchor(Scene scene, string name)
        {
            var found = FindInScene(scene, name);
            for (var i = 0; found == null && i < SceneManager.sceneCount; i++)
            {
                var other = SceneManager.GetSceneAt(i);
                if (other != scene && other.isLoaded)
                {
                    found = FindInScene(other, name);
                }
            }

            return found;
        }

        private static Scene OpenVenue()
        {
            for (var i = 0; i < SceneManager.sceneCount; i++)
            {
                var open = SceneManager.GetSceneAt(i);
                if (open.path == ScenePath)
                {
                    return open;
                }
            }

            return EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        private static GameObject FindOrCreate(Scene scene, string name)
        {
            var existing = FindInScene(scene, name);
            if (existing != null)
            {
                return existing.gameObject;
            }

            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component =>
            go.TryGetComponent<T>(out var found) ? found : go.AddComponent<T>();

        private static Transform FindInScene(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == name)
                    {
                        return t;
                    }
                }
            }

            return null;
        }
    }
}
