using FishNet.Object;
using MrWashee.Tables;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrWashee.Cctv.Editor
{
    /// <summary>
    /// CCTV'yi Venue'ye kurar (docs/17 "Kurulum scriptleri"). Tekrar çalıştırılabilir: var olanı baştan kurar.
    /// Unity açıkken <c>MrWashee/Kurulum/Cctv</c>, kapalıyken
    /// <c>Unity.exe -batchmode -nographics -projectPath . -executeMethod MrWashee.Cctv.Editor.CctvSetup.Run -quit</c>.
    /// </summary>
    /// <remarks>
    /// Kurulan: arka odada sağ duvar dibinde greybox masa + monitör <c>Cctv_Monitor</c> (<see cref="CctvMonitor"/>;
    /// CCTV alınınca ekranı yeşil yanar), 3 kamera <c>Cctv_Cameras</c> (masa 1-2, masa 3, çamaşırhane tezgahı = kapı) ve
    /// monitördeyken ekran yazıları <c>Cctv_Screen</c>. Öneri: monitörün ve kameraların yeri tasarımda yok
    /// (docs/21 "arka ofiste masa üstünde"); arka odada ofis olmadığı için sağ duvar dibine kondu.
    /// </remarks>
    public static class CctvSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string ConfigPath = "Assets/_Project/Systems/Cctv/Data/CctvConfig.asset";
        public const string MonitorName = "Cctv_Monitor";
        public const string CamerasName = "Cctv_Cameras";
        public const string ScreenName = "Cctv_Screen";

        private const string FontGuid = "5ce2f249f1caa164ca289e1d6b3f6b9f";
        private static readonly Vector3 MonitorPosition = new Vector3(4.4f, 0f, 16.2f);
        private const float MonitorYaw = -90f; // ekran odaya (-X) bakar

        [MenuItem("MrWashee/Kurulum/Cctv")]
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
            var config = AssetDatabase.LoadAssetAtPath<CctvConfig>(ConfigPath);
            var t1 = FindAnchor(scene, "TableSlot_1");
            var t2 = FindAnchor(scene, "TableSlot_2");
            var t3 = FindAnchor(scene, "TableSlot_3");
            var counter = FindAnchor(scene, "Counter_Top");
            var cheating = FindComponent<CheatingController>(scene);
            if (config == null || t1 == null || t2 == null || t3 == null || counter == null || cheating == null)
            {
                Debug.LogError("[CctvSetup] Eksik: CctvConfig, TableSlot_1-3, Counter_Top ya da CheatingController.");
                return;
            }

            DestroyRoot(scene, MonitorName);
            DestroyRoot(scene, CamerasName);
            DestroyRoot(scene, ScreenName);

            // Kameralar: tavana yakın, hedefe bakar.
            var camerasRoot = new GameObject(CamerasName);
            SceneManager.MoveGameObjectToScene(camerasRoot, scene);
            var tablesTarget = (t1.position + t2.position) * 0.5f + Vector3.up * 0.8f;
            var table3Target = t3.position + Vector3.up * 0.8f;
            var doorTarget = counter.position + new Vector3(0.8f, -0.4f, 0f);
            var cameras = new[]
            {
                MakeCamera(camerasRoot.transform, "Cam_1_Tables", tablesTarget + new Vector3(0f, 2.2f, -2.6f), tablesTarget),
                MakeCamera(camerasRoot.transform, "Cam_2_Table3", table3Target + new Vector3(2.6f, 2.2f, 2.2f), table3Target),
                MakeCamera(camerasRoot.transform, "Cam_3_Door", doorTarget + new Vector3(1.5f, 1.8f, -1.8f), doorTarget),
            };

            // Monitör: masa + ekran çerçevesi + CCTV alınınca yanan ekran.
            var monitor = new GameObject(MonitorName);
            SceneManager.MoveGameObjectToScene(monitor, scene);
            monitor.transform.SetPositionAndRotation(MonitorPosition, Quaternion.Euler(0f, MonitorYaw, 0f));
            monitor.AddComponent<NetworkObject>();
            var box = monitor.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, 0.65f, 0f);
            box.size = new Vector3(1.2f, 1.3f, 0.6f);
            Cube(monitor.transform, "Desk", new Vector3(0f, 0.375f, 0f), new Vector3(1.2f, 0.75f, 0.6f), MakeMaterial("CctvDesk", new Color(0.35f, 0.25f, 0.18f)));
            Cube(monitor.transform, "Frame", new Vector3(0f, 1.05f, 0f), new Vector3(0.7f, 0.45f, 0.06f), MakeMaterial("CctvFrame", new Color(0.1f, 0.1f, 0.1f)));
            var screenOn = Cube(monitor.transform, "ScreenOn", new Vector3(0f, 1.05f, 0.035f), new Vector3(0.62f, 0.37f, 0.01f), MakeMaterial("CctvScreenOn", new Color(0.3f, 0.85f, 0.45f)));

            var view = BuildScreen(scene);
            var component = monitor.AddComponent<CctvMonitor>();
            var so = new SerializedObject(component);
            so.FindProperty("_config").objectReferenceValue = config;
            so.FindProperty("_cheating").objectReferenceValue = cheating;
            var cams = so.FindProperty("_cameras");
            cams.arraySize = cameras.Length;
            var keys = so.FindProperty("_cameraNameKeys");
            keys.arraySize = cameras.Length;
            string[] names = { "cctv.camera.tables", "cctv.camera.table3", "cctv.camera.door" };
            for (var i = 0; i < cameras.Length; i++)
            {
                cams.GetArrayElementAtIndex(i).objectReferenceValue = cameras[i];
                keys.GetArrayElementAtIndex(i).stringValue = names[i];
            }

            so.FindProperty("_screenOn").objectReferenceValue = screenOn.gameObject;
            so.FindProperty("_view").objectReferenceValue = view;
            so.ApplyModifiedPropertiesWithoutUndo();
            screenOn.gameObject.SetActive(false);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[CctvSetup] Tamam: {MonitorName}, {CamerasName}, {ScreenName} ({ScenePath}).");
        }

        private static Camera MakeCamera(Transform parent, string name, Vector3 position, Vector3 target)
        {
            var go = new GameObject(name, typeof(Camera));
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.rotation = Quaternion.LookRotation(target - position, Vector3.up);
            var cam = go.GetComponent<Camera>();
            cam.fieldOfView = 70f;
            cam.nearClipPlane = 0.05f;
            cam.depth = 50f; // oyuncu kamerasının üstüne çizer
            cam.enabled = false;
            return cam;
        }

        private static CctvScreenView BuildScreen(Scene scene)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
            var canvasGo = new GameObject(ScreenName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            SceneManager.MoveGameObjectToScene(canvasGo, scene);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 15;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var root = new GameObject("Root", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvasGo.transform, false);
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.one;
            root.offsetMin = root.offsetMax = Vector2.zero;

            var cameraLabel = MakeText("CameraLabel", root, font, 36, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(40f, -30f));
            var hint = MakeText("Hint", root, font, 28, TextAlignmentOptions.Bottom, new Vector2(0.5f, 0f), new Vector2(0f, 40f));
            var status = MakeText("Status", root, font, 40, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), new Vector2(0f, -160f));

            var view = canvasGo.AddComponent<CctvScreenView>();
            var so = new SerializedObject(view);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_cameraLabel").objectReferenceValue = cameraLabel;
            so.FindProperty("_hint").objectReferenceValue = hint;
            so.FindProperty("_status").objectReferenceValue = status;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return view;
        }

        private static TextMeshProUGUI MakeText(string name, Transform parent, TMP_FontAsset font, float size,
            TextAlignmentOptions align, Vector2 anchor, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var text = go.GetComponent<TextMeshProUGUI>();
            if (font != null)
            {
                text.font = font;
            }

            text.fontSize = size;
            text.alignment = align;
            text.color = new Color(0.85f, 1f, 0.85f);
            text.raycastTarget = false;
            var rect = text.rectTransform;
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = anchor;
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(1400f, 60f);
            return text;
        }

        private static Transform Cube(Transform parent, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            return go.transform;
        }

        private static Material MakeMaterial(string name, Color color)
        {
            var path = $"Assets/_Project/Systems/Cctv/Data/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            material = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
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

        private static void DestroyRoot(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    Object.DestroyImmediate(root);
                }
            }
        }

        private static T FindComponent<T>(Scene scene) where T : Component
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var found = root.GetComponentInChildren<T>(true);
                if (found != null)
                {
                    return found;
                }
            }

            return null;
        }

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
