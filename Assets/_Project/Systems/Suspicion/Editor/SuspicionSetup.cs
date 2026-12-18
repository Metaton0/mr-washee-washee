using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrWashee.Suspicion.Editor
{
    /// <summary>
    /// Şüphe barını (HUD) ve baskın ekranını Venue'ye kurar (docs/17 "Kurulum scriptleri"). Tekrar çalıştırılabilir:
    /// var olanı silip baştan kurar. Unity açıkken <c>MrWashee/Kurulum/Suspicion</c>, kapalıyken
    /// <c>Unity.exe -batchmode -nographics -projectPath . -executeMethod MrWashee.Suspicion.Editor.SuspicionSetup.Run -quit</c>.
    /// </summary>
    /// <remarks>
    /// Kurulan: <c>Suspicion_Hud</c> (ekran üstü, sağ üst köşede greybox bar; 4. günden önce gizli, <see cref="SuspicionBarView"/>)
    /// ve <c>RaidScreen</c> (<c>Prefabs/RaidScreen.prefab</c> örneği). İkisini de oturum (<c>VenueSession</c>) bağlar.
    /// Öneri: barın yeri ve rengi geçici, görsel stil seçilince değişir.
    /// </remarks>
    public static class SuspicionSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string RaidPrefabPath = "Assets/_Project/Systems/Suspicion/Prefabs/RaidScreen.prefab";
        public const string HudName = "Suspicion_Hud";
        public const string RaidName = "RaidScreen";

        private const string FontGuid = "5ce2f249f1caa164ca289e1d6b3f6b9f";
        private static readonly Vector2 BarSize = new Vector2(360f, 26f);

        [MenuItem("MrWashee/Kurulum/Suspicion")]
        public static void Run()
        {
            var raidPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(RaidPrefabPath);
            if (raidPrefab == null)
            {
                Debug.LogError($"[SuspicionSetup] Eksik: {RaidPrefabPath}.");
                return;
            }

            var scene = OpenVenue();
            DestroyRoot(scene, HudName);
            DestroyRoot(scene, RaidName);

            BuildHud(scene);

            var raid = (GameObject)PrefabUtility.InstantiatePrefab(raidPrefab, scene);
            raid.name = RaidName;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[SuspicionSetup] Tamam: {HudName}, {RaidName} ({ScenePath}).");
        }

        private static void BuildHud(Scene scene)
        {
            var canvasGo = new GameObject(HudName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            SceneManager.MoveGameObjectToScene(canvasGo, scene);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Kök: sağ üst köşe.
            var root = new GameObject("Root", typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvasGo.transform, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(1f, 1f);
            root.anchoredPosition = new Vector2(-40f, -40f);
            root.sizeDelta = new Vector2(BarSize.x, BarSize.y + 40f);

            var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

            var frame = MakeImage("Frame", root, sprite, new Color(0f, 0f, 0f, 0.6f));
            var frameRect = frame.rectTransform;
            frameRect.anchorMin = frameRect.anchorMax = frameRect.pivot = new Vector2(1f, 0f);
            frameRect.anchoredPosition = Vector2.zero;
            frameRect.sizeDelta = BarSize + new Vector2(6f, 6f);

            var fill = MakeImage("Fill", frame.transform, sprite, new Color(0.85f, 0.2f, 0.15f));
            fill.type = Image.Type.Filled;
            fill.fillMethod = Image.FillMethod.Horizontal;
            fill.fillOrigin = (int)Image.OriginHorizontal.Left;
            fill.fillAmount = 0f;
            var fillRect = fill.rectTransform;
            fillRect.anchorMin = Vector2.zero;
            fillRect.anchorMax = Vector2.one;
            fillRect.offsetMin = new Vector2(3f, 3f);
            fillRect.offsetMax = new Vector2(-3f, -3f);

            var label = new GameObject("Label", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.transform.SetParent(root, false);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
            if (font != null)
            {
                label.font = font;
            }

            label.fontSize = 26;
            label.alignment = TextAlignmentOptions.BottomRight;
            label.color = Color.white;
            label.raycastTarget = false;
            var labelRect = label.rectTransform;
            labelRect.anchorMin = labelRect.anchorMax = labelRect.pivot = new Vector2(1f, 1f);
            labelRect.anchoredPosition = Vector2.zero;
            labelRect.sizeDelta = new Vector2(BarSize.x, 34f);

            var view = canvasGo.AddComponent<SuspicionBarView>();
            var so = new SerializedObject(view);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_fill").objectReferenceValue = fill;
            so.FindProperty("_label").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
        }

        private static Image MakeImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            return image;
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
    }
}
