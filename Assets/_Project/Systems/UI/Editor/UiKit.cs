using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization.Components;
using UnityEngine.UI;

namespace MrWashee.UI.Editor
{
    /// <summary>Menü ekranlarının ortak parçaları: HUD'daki "çamaşır etiketi" renkleri ve yazı tipi.</summary>
    internal static class UiKit
    {
        public static readonly Color Cream = new Color(0.965f, 0.91f, 0.79f, 1f);
        public static readonly Color CreamDark = new Color(0.89f, 0.80f, 0.64f, 1f);
        public static readonly Color Ink = new Color(0.13f, 0.08f, 0.05f, 1f);
        public static readonly Color Red = new Color(0.72f, 0.2f, 0.16f, 1f);
        public static readonly Color Dim = new Color(0.07f, 0.045f, 0.03f, 0.72f);

        private const string FontPath = "Assets/_Project/Shared/Localization/Fonts/NotoSans-Regular SDF.asset";

        public static TMP_FontAsset Font => AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);

        public static Sprite Round => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

        public static Sprite Knob => AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        public static RectTransform Rect(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        public static RectTransform Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            return rect;
        }

        public static Image Plate(Image image, Color color, float corner = 0.45f)
        {
            image.sprite = Round;
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = corner;
            image.color = color;
            return image;
        }

        public static Image Panel(string name, Transform parent, Vector2 position, Vector2 size, Color color) =>
            Plate(Rect(name, parent, position, size).gameObject.AddComponent<Image>(), color, 0.3f);

        public static Image Backdrop(string name, Transform parent, Color color)
        {
            var image = Stretch(Rect(name, parent, Vector2.zero, Vector2.zero)).gameObject.AddComponent<Image>();
            image.color = color;
            return image;
        }

        public static TextMeshProUGUI Text(string name, Transform parent, Vector2 position, Vector2 size, float fontSize,
            Color color, string key = null, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var text = Rect(name, parent, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            Style(text, fontSize, color);
            text.alignment = align;
            if (key != null)
            {
                Localize(text, key);
            }

            return text;
        }

        public static void Style(TMP_Text text, float size, Color color, bool bold = false)
        {
            text.font = Font;
            text.enableAutoSizing = true;
            text.fontSizeMax = size;
            text.fontSizeMin = size * 0.6f;
            text.fontSize = size;
            text.color = color;
            text.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            text.raycastTarget = false;
        }

        public static void Localize(TMP_Text text, string key)
        {
            var localize = text.gameObject.GetComponent<LocalizeStringEvent>();
            if (localize == null)
            {
                localize = text.gameObject.AddComponent<LocalizeStringEvent>();
                var set = (UnityEngine.Events.UnityAction<string>)System.Delegate.CreateDelegate(
                    typeof(UnityEngine.Events.UnityAction<string>), text, typeof(TMP_Text).GetProperty("text").GetSetMethod());
                UnityEditor.Events.UnityEventTools.AddPersistentListener(localize.OnUpdateString, set);
                localize.OnUpdateString.SetPersistentListenerState(0, UnityEngine.Events.UnityEventCallState.EditorAndRuntime);
            }

            localize.StringReference.SetReference("UI", key);
        }

        public static Button Button(string name, Transform parent, Vector2 position, Vector2 size, string key, bool primary = false)
        {
            var button = Rect(name, parent, position, size).gameObject.AddComponent<Image>().gameObject.AddComponent<Button>();
            var label = Text("Label", button.transform, Vector2.zero, Vector2.zero, 32f, Ink, key);
            Stretch(label.rectTransform);
            Style(button, primary);
            return button;
        }

        /// <summary>Var olan düğmeyi aynı görünüme getirir; bağlantılarına dokunmaz.</summary>
        public static void Style(Button button, bool primary = false, float fontSize = 32f)
        {
            var image = button.GetComponent<Image>();
            Plate(image, primary ? Red : CreamDark);
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            button.colors = Tint();
            foreach (var label in button.GetComponentsInChildren<TMP_Text>(true))
            {
                Style(label, fontSize, primary ? Cream : Ink, true);
                label.margin = new Vector4(18f, 4f, 18f, 4f);
            }

            if (button.GetComponent<ButtonFeel>() == null)
            {
                button.gameObject.AddComponent<ButtonFeel>();
            }
        }

        public static ColorBlock Tint()
        {
            var colors = ColorBlock.defaultColorBlock;
            colors.highlightedColor = new Color(1f, 0.93f, 0.8f);
            colors.pressedColor = new Color(0.8f, 0.72f, 0.62f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
            colors.fadeDuration = 0.08f;
            return colors;
        }

        public static Slider Slider(string name, Transform parent, Vector2 position, Vector2 size)
        {
            var root = Rect(name, parent, position, size);
            var track = Plate(Stretch(Rect("Track", root, Vector2.zero, Vector2.zero)).gameObject.AddComponent<Image>(), CreamDark, 0.7f);
            track.rectTransform.offsetMin = new Vector2(0f, size.y * 0.3f);
            track.rectTransform.offsetMax = new Vector2(0f, -size.y * 0.3f);
            var area = Stretch(Rect("Fill Area", root, Vector2.zero, Vector2.zero));
            area.offsetMin = new Vector2(0f, size.y * 0.3f);
            area.offsetMax = new Vector2(0f, -size.y * 0.3f);
            var fill = Plate(Stretch(Rect("Fill", area, Vector2.zero, Vector2.zero)).gameObject.AddComponent<Image>(), Red, 0.7f);
            var slide = Stretch(Rect("Handle Slide Area", root, Vector2.zero, Vector2.zero));
            slide.offsetMin = new Vector2(size.y * 0.4f, 0f);
            slide.offsetMax = new Vector2(-size.y * 0.4f, 0f);
            var handle = Rect("Handle", slide, Vector2.zero, new Vector2(size.y * 0.8f, 0f)).gameObject.AddComponent<Image>();
            handle.sprite = Knob;
            handle.color = Ink;
            handle.preserveAspect = true;

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.value = 1f;
            return slider;
        }

        public static Toggle Toggle(string name, Transform parent, Vector2 position, float size)
        {
            var box = Plate(Rect(name, parent, position, Vector2.one * size).gameObject.AddComponent<Image>(), CreamDark);
            var mark = Plate(Rect("Mark", box.transform, Vector2.zero, Vector2.one * size * 0.6f).gameObject.AddComponent<Image>(), Red);
            var toggle = box.gameObject.AddComponent<Toggle>();
            toggle.targetGraphic = box;
            toggle.graphic = mark;
            toggle.colors = Tint();
            return toggle;
        }

        public static void Hint(Component target, string key, TMP_Text label)
        {
            var hint = target.gameObject.GetComponent<HoverHint>();
            Set(hint != null ? hint : target.gameObject.AddComponent<HoverHint>(), ("_key", key), ("_label", label));
        }

        public static GameObject Canvas(string name, int order)
        {
            var root = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            Scale(root.GetComponent<CanvasScaler>());
            return root;
        }

        public static void Scale(CanvasScaler scaler)
        {
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; // Geniş ve dar ekranda düzen kesilmez.
        }

        /// <summary>Seri alanları doldurur: metin, nesne ya da nesne dizisi.</summary>
        public static void Set(Object target, params (string Field, object Value)[] values)
        {
            var so = new SerializedObject(target);
            foreach (var (field, value) in values)
            {
                var property = so.FindProperty(field);
                if (value is string text)
                {
                    property.stringValue = text;
                }
                else if (value is IReadOnlyList<Object> list)
                {
                    property.arraySize = list.Count;
                    for (var i = 0; i < list.Count; i++)
                    {
                        property.GetArrayElementAtIndex(i).objectReferenceValue = list[i];
                    }
                }
                else if (value is Color color)
                {
                    property.colorValue = color;
                }
                else
                {
                    property.objectReferenceValue = (Object)value;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>UI tablosuna TR+EN metin ekler; var olan değer korunur.</summary>
        public static void AddTexts(IEnumerable<string[]> rows)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            foreach (var row in rows)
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
