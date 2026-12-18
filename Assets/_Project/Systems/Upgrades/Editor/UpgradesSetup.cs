using FishNet.Object;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrWashee.Upgrades.Editor
{
    /// <summary>
    /// Geliştirmeleri Venue'ye kurar (docs/17 "Kurulum scriptleri"). Tekrar çalıştırılabilir: var olanı günceller.
    /// Unity açıkken <c>MrWashee/Kurulum/Upgrades</c>, kapalıyken
    /// <c>Unity.exe -batchmode -nographics -projectPath . -executeMethod MrWashee.Upgrades.Editor.UpgradesSetup.Run -quit</c>.
    /// </summary>
    /// <remarks>
    /// Kurulan: <c>Upgrades_Logic</c> (<see cref="NetworkObject"/> + <see cref="UpgradesController"/> + katalog) ve altında
    /// ekran üstü greybox panel <c>Upgrades_Screen</c> (<see cref="UpgradeScreenView"/>). Bağlamayı <c>VenueSession</c> yapar.
    /// </remarks>
    public static class UpgradesSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string CatalogPath = "Assets/_Project/Systems/Upgrades/Data/UpgradeCatalog.asset";
        public const string LogicName = "Upgrades_Logic";
        public const string ScreenName = "Upgrades_Screen";

        // DayReportBook'un kullandığı TMP font (Shared/Localization/Fonts): Türkçe harfler var.
        private const string FontGuid = "5ce2f249f1caa164ca289e1d6b3f6b9f";

        [MenuItem("MrWashee/Kurulum/Upgrades")]
        public static void Run()
        {
            var scene = OpenVenue();
            var catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CatalogPath);
            if (catalog == null)
            {
                Debug.LogError($"[UpgradesSetup] Eksik: {CatalogPath}.");
                return;
            }

            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
            var logic = FindOrCreate(scene, LogicName);
            GetOrAdd<NetworkObject>(logic);
            var controller = GetOrAdd<UpgradesController>(logic);

            // Ekran her seferinde baştan kurulur (elle değiştirilmez, greybox).
            var old = logic.transform.Find(ScreenName);
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            var view = BuildScreen(logic.transform, font);

            var so = new SerializedObject(controller);
            so.FindProperty("_catalog").objectReferenceValue = catalog;
            so.FindProperty("_view").objectReferenceValue = view;
            so.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[UpgradesSetup] Tamam: {LogicName} ({ScenePath}).");
        }

        private static UpgradeScreenView BuildScreen(Transform parent, TMP_FontAsset font)
        {
            var canvasGo = new GameObject(ScreenName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var root = MakePanel("Root", canvasGo.transform, new Vector2(900, 720), new Color(0.08f, 0.07f, 0.06f, 0.94f));
            var title = MakeText("Title", root, font, 44, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0, 300), new Vector2(820, 70));

            var balance = MakeText("Balance", root, font, 30, TextAlignmentOptions.Center);
            Place(balance.rectTransform, new Vector2(0, 235), new Vector2(820, 44));

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup)).GetComponent<RectTransform>();
            content.SetParent(root, false);
            Place(content, new Vector2(0, 20), new Vector2(820, 360));
            var layout = content.GetComponent<VerticalLayoutGroup>();
            layout.spacing = 12;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            var row = new GameObject("RowTemplate", typeof(RectTransform), typeof(LayoutElement)).GetComponent<RectTransform>();
            row.SetParent(content, false);
            row.sizeDelta = new Vector2(820, 64);
            row.GetComponent<LayoutElement>().preferredHeight = 64;
            var label = MakeText("Label", row, font, 32, TextAlignmentOptions.MidlineLeft);
            label.rectTransform.anchorMin = new Vector2(0, 0);
            label.rectTransform.anchorMax = new Vector2(0.68f, 1);
            label.rectTransform.offsetMin = new Vector2(10, 0);
            label.rectTransform.offsetMax = Vector2.zero;
            var buy = MakeButton("BuyButton", row, font, new Color(0.25f, 0.55f, 0.3f));
            buy.anchorMin = new Vector2(0.7f, 0.1f);
            buy.anchorMax = new Vector2(1f, 0.9f);
            buy.offsetMin = Vector2.zero;
            buy.offsetMax = Vector2.zero;
            row.gameObject.SetActive(false);

            var status = MakeText("Status", root, font, 28, TextAlignmentOptions.Center);
            Place(status.rectTransform, new Vector2(0, -220), new Vector2(820, 44));

            var waiting = MakeText("WaitingForHost", root, font, 28, TextAlignmentOptions.Center);
            Place(waiting.rectTransform, new Vector2(0, -270), new Vector2(820, 44));

            var done = MakeButton("DoneButton", root, font, new Color(0.35f, 0.3f, 0.25f));
            Place(done, new Vector2(0, -320), new Vector2(260, 60));

            var view = canvasGo.AddComponent<UpgradeScreenView>();
            var so = new SerializedObject(view);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_content").objectReferenceValue = content;
            so.FindProperty("_rowTemplate").objectReferenceValue = row.gameObject;
            so.FindProperty("_balance").objectReferenceValue = balance;
            so.FindProperty("_status").objectReferenceValue = status;
            so.FindProperty("_doneButton").objectReferenceValue = done.GetComponent<Button>();
            so.FindProperty("_waitingForHost").objectReferenceValue = waiting.gameObject;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return view;
        }

        private static RectTransform MakePanel(string name, Transform parent, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            var rect = go.GetComponent<RectTransform>();
            Place(rect, Vector2.zero, size);
            return rect;
        }

        private static TextMeshProUGUI MakeText(string name, Transform parent, TMP_FontAsset font, float size, TextAlignmentOptions align)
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
            text.color = new Color(0.95f, 0.92f, 0.85f);
            text.text = string.Empty;
            text.raycastTarget = false;
            return text;
        }

        private static RectTransform MakeButton(string name, Transform parent, TMP_FontAsset font, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            var label = MakeText("Text", go.transform, font, 28, TextAlignmentOptions.Center);
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = Vector2.zero;
            label.rectTransform.offsetMax = Vector2.zero;
            return go.GetComponent<RectTransform>();
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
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
            go.TryGetComponent<T>(out var found) ? found : go.AddComponent<T>();
    }
}
