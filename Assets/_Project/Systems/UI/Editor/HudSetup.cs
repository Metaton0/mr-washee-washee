using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrWashee.UI.Editor
{
    /// <summary>HUD prefab'ı, ayarı, metinleri ve sahnedeki yeri (#178). Tekrar çalıştırılabilir.</summary>
    public static class HudSetup
    {
        public const string PrefabPath = "Assets/_Project/Systems/UI/Prefabs/PlayerHud.prefab";
        public const string ConfigPath = "Assets/_Project/Systems/UI/Data/HudConfig.asset";
        private const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        private const string FontPath = "Assets/_Project/Shared/Localization/Fonts/NotoSans-Regular SDF.asset";
        private const string RootName = "PlayerHud";
        private const int ChoiceRows = 4;

        // Çamaşır etiketi: krem kumaş, kahve yazı, kırmızı tuş kutucuğu.
        private static readonly Color Tag = new Color(0.965f, 0.91f, 0.79f, 0.94f);
        private static readonly Color Ink = new Color(0.13f, 0.08f, 0.05f);
        private static readonly Color KeyCap = new Color(0.72f, 0.2f, 0.16f);

        private static readonly string[][] Texts =
        {
            new[] { HudPrompt.GrabKey, "Tut", "Grab" }, new[] { HudPrompt.DropKey, "Bırak", "Drop" },
            new[] { HudPrompt.ThrowKey, "Fırlat", "Throw" }, new[] { HudPrompt.SwingKey, "Vur", "Swing" },
            new[] { "player.prompt.use", "Kullan", "Use" }, new[] { "player.key.mouse_left", "Sol tık", "Left click" },
            new[] { HudPrompt.CarryKey, "Taşı", "Carry" }, new[] { HudPrompt.PutDownKey, "İçkiyi bırak", "Put the drink down" },
            new[] { HudPrompt.HoldFormatKey, "{0} basılı tut", "Hold {0}" },
            new[] { "bar.prompt.return_drink", "İçkiyi geri koy", "Put the drink back" }
        };

        [MenuItem("MrWashee/Kurulum/HUD")]
        public static void Run()
        {
            AddTexts();
            var config = AssetDatabase.LoadAssetAtPath<HudConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<HudConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            var prefab = BuildPrefab(config);
            Place(prefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[HudSetup] Tamam: " + PrefabPath);
        }

        private static GameObject BuildPrefab(HudConfig config)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var round = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            var knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            var root = new GameObject(RootName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 4;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var reticle = MakeImage("Reticle", root.transform, knob, config.ReticleColor);
            reticle.rectTransform.sizeDelta = Vector2.one * config.ReticleSize;
            var ring = reticle.gameObject.AddComponent<Outline>();
            ring.effectColor = new Color(0f, 0f, 0f, 0.45f);
            ring.effectDistance = new Vector2(1.5f, -1.5f);

            // Etiket: nişangâhın altında, içeriğine göre genişler.
            var tag = MakeImage("Prompt", root.transform, round, Tag);
            tag.type = Image.Type.Sliced;
            tag.pixelsPerUnitMultiplier = 0.45f;
            var body = tag.rectTransform;
            body.pivot = new Vector2(0.5f, 1f);
            body.anchoredPosition = new Vector2(0f, -54f);
            var group = tag.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            var column = tag.gameObject.AddComponent<VerticalLayoutGroup>();
            Layout(column, 6f, new RectOffset(16, 22, 10, 10));
            Fit(tag.gameObject);

            var note = MakeText("Note", tag.transform, font, 24f, Ink);
            note.fontStyle = FontStyles.Italic;

            var row = new GameObject("Hints", typeof(RectTransform), typeof(HorizontalLayoutGroup)).transform;
            row.SetParent(tag.transform, false);
            Layout(row.GetComponent<HorizontalLayoutGroup>(), 26f, new RectOffset());
            var hints = Enumerable.Range(0, 2).Select(i => MakeHint("Hint" + (i + 1), row, font, round)).ToArray();

            var choices = MakeChoices(root.transform, font, round);
            var view = root.AddComponent<HudView>();
            var so = new SerializedObject(view);
            so.FindProperty("_config").objectReferenceValue = config;
            so.FindProperty("_reticle").objectReferenceValue = reticle;
            so.FindProperty("_prompt").objectReferenceValue = group;
            so.FindProperty("_promptBody").objectReferenceValue = body;
            so.FindProperty("_note").objectReferenceValue = note;
            so.FindProperty("_choices").objectReferenceValue = choices;
            Fill(so.FindProperty("_hints"), hints);

            so.ApplyModifiedPropertiesWithoutUndo();
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Seçenek listesi: nişangâhın sağ altında alt alta satırlar (kişinin yüzünü ve balonunu kapatmaz).</summary>
        private static HudChoiceView MakeChoices(Transform root, TMP_FontAsset font, Sprite round)
        {
            var panel = new GameObject("Choices", typeof(RectTransform), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
            panel.transform.SetParent(root, false);
            var body = panel.GetComponent<RectTransform>();
            body.pivot = new Vector2(0f, 1f);
            body.anchoredPosition = new Vector2(70f, -40f);
            var group = panel.GetComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            var column = panel.GetComponent<VerticalLayoutGroup>();
            Layout(column, 10f, new RectOffset());
            column.childAlignment = TextAnchor.UpperLeft;
            column.childForceExpandWidth = true;
            Fit(panel);

            var plates = new Image[ChoiceRows];
            var rows = new HudHintView[ChoiceRows];
            var fades = new CanvasGroup[ChoiceRows];
            for (var i = 0; i < ChoiceRows; i++)
            {
                rows[i] = MakeHint("Choice" + (i + 1), panel.transform, font, round);
                var layout = rows[i].GetComponent<HorizontalLayoutGroup>();
                Layout(layout, 14f, new RectOffset(12, 24, 9, 9));
                layout.childAlignment = TextAnchor.MiddleLeft;
                plates[i] = rows[i].gameObject.AddComponent<Image>();
                plates[i].sprite = round;
                plates[i].type = Image.Type.Sliced;
                plates[i].pixelsPerUnitMultiplier = 0.45f;
                plates[i].color = Tag;
                plates[i].raycastTarget = false;
                fades[i] = rows[i].gameObject.AddComponent<CanvasGroup>();
            }

            var view = panel.AddComponent<HudChoiceView>();
            var so = new SerializedObject(view);
            so.FindProperty("_group").objectReferenceValue = group;
            so.FindProperty("_body").objectReferenceValue = body;
            Fill(so.FindProperty("_rows"), rows);
            Fill(so.FindProperty("_plates"), plates);
            Fill(so.FindProperty("_fades"), fades);
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static void Fill(SerializedProperty list, Object[] items)
        {
            list.arraySize = items.Length;
            for (var i = 0; i < items.Length; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
            }
        }

        private static HudHintView MakeHint(string name, Transform parent, TMP_FontAsset font, Sprite round)
        {
            var hint = new GameObject(name, typeof(RectTransform), typeof(HorizontalLayoutGroup));
            hint.transform.SetParent(parent, false);
            Layout(hint.GetComponent<HorizontalLayoutGroup>(), 12f, new RectOffset());

            var cap = MakeImage("Key", hint.transform, round, KeyCap);
            cap.type = Image.Type.Sliced;
            cap.pixelsPerUnitMultiplier = 0.6f;
            Layout(cap.gameObject.AddComponent<HorizontalLayoutGroup>(), 0f, new RectOffset(13, 13, 3, 4));
            var key = MakeText("Text", cap.transform, font, 28f, Tag);
            key.fontStyle = FontStyles.Bold;
            var text = MakeText("Text", hint.transform, font, 30f, Ink);
            text.fontStyle = FontStyles.Bold;

            var view = hint.AddComponent<HudHintView>();
            var so = new SerializedObject(view);
            so.FindProperty("_key").objectReferenceValue = key;
            so.FindProperty("_text").objectReferenceValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static void Place(GameObject prefab)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            if (scene.GetRootGameObjects().Any(r => r.name == RootName))
            {
                return; // Prefab bağlantısı kendiliğinden güncellenir.
            }

            PrefabUtility.InstantiatePrefab(prefab, scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        private static void Layout(HorizontalOrVerticalLayoutGroup layout, float spacing, RectOffset padding)
        {
            layout.spacing = spacing;
            layout.padding = padding;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        }

        private static void Fit(GameObject target)
        {
            var fitter = target.AddComponent<ContentSizeFitter>();
            fitter.horizontalFit = fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        private static TextMeshProUGUI MakeText(string name, Transform parent, TMP_FontAsset font, float size, Color color)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.font = font;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAlignmentOptions.Center;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.raycastTarget = false;
            return text;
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

        private static void AddTexts()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            foreach (var row in Texts)
            {
                if (collection.SharedData.GetEntry(row[0]) == null)
                {
                    collection.SharedData.AddKey(row[0]);
                }

                foreach (var table in collection.StringTables)
                {
                    if (string.IsNullOrEmpty(table.GetEntry(row[0])?.Value))
                    {
                        table.AddEntry(row[0], table.LocaleIdentifier.Code == "tr" ? row[1] : row[2]);
                        EditorUtility.SetDirty(table);
                    }
                }
            }

            EditorUtility.SetDirty(collection.SharedData);
        }
    }
}
