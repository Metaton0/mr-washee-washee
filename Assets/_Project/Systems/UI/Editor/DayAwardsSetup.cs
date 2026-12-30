using System.Collections.Generic;
using MrWashee.DayCycle;
using MrWashee.Shared;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrWashee.UI.Editor
{
    /// <summary>
    /// Gün sonu gazetesini (ödül ekranı, docs/27) kurar (docs/17 "Kurulum scriptleri"). Tekrar çalıştırılabilir.
    /// Unity açıkken <c>MrWashee/Kurulum/Gun Sonu Gazetesi</c>, kapalıyken
    /// <c>Unity.exe -batchmode -nographics -projectPath . -executeMethod MrWashee.UI.Editor.DayAwardsSetup.Run -quit</c>.
    /// </summary>
    /// <remarks>
    /// Kurulan: <c>DayCycle/Data/AwardsConfig.asset</c> (yoksa) ve <c>SessionConfig._awards</c> bağı; <c>UI</c> ve <c>Ledger</c>
    /// tablolarına TR+EN metinler (var olan değer korunur); <c>UI/Prefabs/DayAwardsPaper.prefab</c> (baştan); Venue'de örneği.
    /// Öneri: greybox gazete; Cozy stil (#145) gelince görünüş değişir.
    /// </remarks>
    public static class DayAwardsSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string PrefabPath = "Assets/_Project/Systems/UI/Prefabs/DayAwardsPaper.prefab";
        public const string AwardsConfigPath = "Assets/_Project/Systems/DayCycle/Data/AwardsConfig.asset";
        public const string SessionConfigPath = "Assets/_Project/Systems/Session/Data/SessionConfig.asset";
        public const string DayReportConfigPath = "Assets/_Project/Systems/UI/Data/DayReportConfig.asset";
        public const string RootName = "DayAwardsPaper";

        private const string FontGuid = "5ce2f249f1caa164ca289e1d6b3f6b9f";

        /// <summary>Defterin (10) üstünde, baskın ekranının (20) altında.</summary>
        private const int SortingOrder = 15;

        private static readonly Color Ink = new Color(0.12f, 0.11f, 0.1f);
        private static readonly Color Newsprint = new Color(0.96f, 0.93f, 0.85f);

        /// <summary>Metinler: tablo, anahtar, Türkçe, İngilizce.</summary>
        public static readonly string[][] Texts =
        {
            new[] { LocTables.UI, "awards.screen.title", "ÇAMAŞIR POSTASI · {0}. GÜN", "THE LAUNDRY POST · DAY {0}" },
            new[] { LocTables.UI, "awards.screen.skip", "Geç", "Skip" },
            new[] { LocTables.UI, "awards.screen.photo", "Fotoğraf çek", "Take photo" },
            new[] { LocTables.UI, "awards.screen.player", "Oyuncu {0}", "Player {0}" },
            new[] { LocTables.UI, "awards.screen.empty", "Bugün kimse manşete çıkmadı.", "Nobody made the papers today." },
            new[] { LocTables.UI, "awards.screen.row", "<b>{0}</b> — {1}\n<size=75%><i>{2}</i></size>", "<b>{0}</b> — {1}\n<size=75%><i>{2}</i></size>" },

            // Defter bölümü: aklanan para gelir değil, kirlinin temize dönmesi (oyun testi: çamaşırhane geliri sanılıyordu).
            new[] { LocTables.Ledger, "section.laundering", "Aklama (kirliden temize)", "Laundering (dirty to clean)" },

            new[] { LocTables.Ledger, "ledger.headline.raided", "BASKIN! Polis çamaşırhaneyi bastı", "RAID! Police storm the laundromat" },
            new[] { LocTables.Ledger, "ledger.headline.gang_won", "Çete kapı önüne kondu!", "Gang thrown out on the street!" },
            new[] { LocTables.Ledger, "ledger.headline.gang_lost", "Çete kasayı soydu", "Gang cleans out the till" },
            new[] { LocTables.Ledger, "ledger.headline.gang_paid", "Haraç ödendi, mahalle sessiz", "Protection paid, the street goes quiet" },
            new[] { LocTables.Ledger, "ledger.headline.props_smashed", "Mekanda kırılmadık eşya kalmadı", "Not a chair left standing" },
            new[] { LocTables.Ledger, "ledger.headline.cheaters_caught", "Hileciler suçüstü yakalandı", "Cheaters caught red-handed" },
            new[] { LocTables.Ledger, "ledger.headline.brawls", "Gazinoda yumruklar konuştu", "Fists fly at the casino" },
            new[] { LocTables.Ledger, "ledger.headline.quiet", "Sakin bir gece, tertemiz çamaşırlar", "A quiet night, spotless laundry" },

            new[] { LocTables.Ledger, "award.mvp.name", "Günün Yıldızı", "Star of the Day" },
            new[] { LocTables.Ledger, "award.mvp.stamp", "{0} puan", "{0} points" },
            new[] { LocTables.Ledger, "award.breaker.name", "Fil Dükkanda", "Bull in a China Shop" },
            new[] { LocTables.Ledger, "award.breaker.stamp", "{0} eşya kırdı", "Broke {0} items" },
            new[] { LocTables.Ledger, "award.brawler.name", "Mahallenin Kabadayısı", "Neighborhood Tough" },
            new[] { LocTables.Ledger, "award.brawler.stamp", "{0} kişiyi yere serdi", "Knocked down {0}" },
            new[] { LocTables.Ledger, "award.cheat_hunter.name", "Kartal Göz", "Eagle Eye" },
            new[] { LocTables.Ledger, "award.cheat_hunter.stamp", "{0} hileci yakaladı", "Caught {0} cheaters" },
            new[] { LocTables.Ledger, "award.bouncer.name", "Kapı Görevlisi", "Bouncer" },
            new[] { LocTables.Ledger, "award.bouncer.stamp", "{0} kişiyi dışarı attı", "Threw out {0}" },
            new[] { LocTables.Ledger, "award.big_loser.name", "Pahalı Dost", "Expensive Friend" },
            new[] { LocTables.Ledger, "award.big_loser.stamp", "{0} ₺ hasar", "₺{0} in damage" },
            new[] { LocTables.Ledger, "award.fixer.name", "Usta Eller", "Handyman" },
            new[] { LocTables.Ledger, "award.fixer.stamp", "{0} makine tamir etti", "Fixed {0} machines" },
            new[] { LocTables.Ledger, "award.zen.name", "Zen Ustası", "Zen Master" },
            new[] { LocTables.Ledger, "award.zen.stamp", "Hiç kavgaya karışmadı", "Stayed out of trouble" }
        };

        [MenuItem("MrWashee/Kurulum/Gun Sonu Gazetesi")]
        public static void Run()
        {
            EnsureAwardsConfig();
            EnsureTexts();
            var prefab = BuildPrefab();
            if (prefab == null)
            {
                return;
            }

            var scene = OpenVenue();
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == RootName)
                {
                    Object.DestroyImmediate(root);
                }
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = RootName;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[DayAwardsSetup] Tamam: {PrefabPath}, {RootName} ({ScenePath}).");
        }

        private static void EnsureAwardsConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<AwardsConfig>(AwardsConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<AwardsConfig>();
                AssetDatabase.CreateAsset(config, AwardsConfigPath);
            }

            var session = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SessionConfigPath);
            if (session == null)
            {
                Debug.LogError($"[DayAwardsSetup] {SessionConfigPath} yok.");
                return;
            }

            var so = new SerializedObject(session);
            so.FindProperty("_awards").objectReferenceValue = config;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(session);
        }

        /// <summary>Yalnızca metinler; ekrana dokunmaz.</summary>
        [MenuItem("MrWashee/Kurulum/Gun Sonu metinleri")]
        public static void RunTexts()
        {
            EnsureTexts();
            AssetDatabase.SaveAssets();
            Debug.Log("[DayAwardsSetup] Metinler tamam");
        }

        private static void EnsureTexts()
        {
            var collections = new Dictionary<string, StringTableCollection>();
            foreach (var row in Texts)
            {
                if (!collections.TryGetValue(row[0], out var collection))
                {
                    collection = LocalizationEditorSettings.GetStringTableCollection(row[0]);
                    if (collection == null)
                    {
                        Debug.LogError($"[DayAwardsSetup] Tablo yok: {row[0]}.");
                        continue;
                    }

                    collections.Add(row[0], collection);
                }

                if (collection.SharedData.GetEntry(row[1]) == null)
                {
                    collection.SharedData.AddKey(row[1]);
                }

                foreach (var table in collection.StringTables)
                {
                    var value = table.LocaleIdentifier.Code == "tr" ? row[2] : row[3];
                    var entry = table.GetEntry(row[1]);
                    if (entry == null)
                    {
                        table.AddEntry(row[1], value);
                    }
                    else if (string.IsNullOrEmpty(entry.Value))
                    {
                        entry.Value = value;
                    }

                    EditorUtility.SetDirty(table);
                }

                EditorUtility.SetDirty(collection.SharedData);
            }
        }

        private static GameObject BuildPrefab()
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
            var reportConfig = AssetDatabase.LoadAssetAtPath<DayReportConfig>(DayReportConfigPath);
            if (font == null || reportConfig == null)
            {
                Debug.LogError("[DayAwardsSetup] Yazı tipi ya da DayReportConfig eksik.");
                return null;
            }

            var canvasGo = new GameObject(RootName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            try
            {
                var canvas = canvasGo.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = SortingOrder;
                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;

                var sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");

                // Kök: ekranı karartır, tıklamayı alttaki deftere geçirmez.
                var root = MakeImage("Root", canvasGo.transform, null, new Color(0f, 0f, 0f, 0.55f));
                Stretch(root.rectTransform);

                var paper = MakeImage("Paper", root.transform, sprite, Newsprint);
                var paperRect = paper.rectTransform;
                paperRect.anchorMin = paperRect.anchorMax = paperRect.pivot = new Vector2(0.5f, 0.5f);
                paperRect.sizeDelta = new Vector2(980f, 860f);
                var outline = paper.gameObject.AddComponent<Outline>();
                outline.effectColor = Ink;
                outline.effectDistance = new Vector2(6f, -6f);
                var layout = paper.gameObject.AddComponent<VerticalLayoutGroup>();
                layout.padding = new RectOffset(56, 56, 40, 40);
                layout.spacing = 18f;
                layout.childControlWidth = layout.childControlHeight = true;
                layout.childForceExpandWidth = true;
                layout.childForceExpandHeight = false;

                var title = MakeText("Title", paper.transform, font, 30f, FontStyles.Bold, TextAlignmentOptions.Center);
                Rule(paper.transform);
                var headline = MakeText("Headline", paper.transform, font, 58f, FontStyles.Bold, TextAlignmentOptions.Center);
                headline.enableAutoSizing = true;
                headline.fontSizeMin = 30f;
                headline.fontSizeMax = 58f;
                Height(headline.gameObject, 150f);
                Rule(paper.transform);

                var rows = new GameObject("Rows", typeof(RectTransform)).GetComponent<RectTransform>();
                rows.SetParent(paper.transform, false);
                var rowsLayout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
                rowsLayout.spacing = 10f;
                rowsLayout.childControlWidth = rowsLayout.childControlHeight = true;
                rowsLayout.childForceExpandWidth = true;
                rowsLayout.childForceExpandHeight = false;
                rows.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1f;

                var rowTemplate = MakeText("RowTemplate", rows, font, 30f, FontStyles.Normal, TextAlignmentOptions.Left);
                rowTemplate.gameObject.SetActive(false);
                var empty = MakeText("Empty", rows, font, 30f, FontStyles.Italic, TextAlignmentOptions.Center);

                var buttons = new GameObject("Buttons", typeof(RectTransform)).GetComponent<RectTransform>();
                buttons.SetParent(paper.transform, false);
                var buttonsLayout = buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
                buttonsLayout.spacing = 24f;
                buttonsLayout.childAlignment = TextAnchor.MiddleCenter;
                buttonsLayout.childControlWidth = buttonsLayout.childControlHeight = true;
                buttonsLayout.childForceExpandWidth = false;
                Height(buttons.gameObject, 70f);

                var photo = MakeButton("Button_photo", buttons, sprite, font, out var photoLabel);
                var skip = MakeButton("Button_skip", buttons, sprite, font, out var skipLabel);

                var view = canvasGo.AddComponent<DayAwardsView>();
                var viewSo = new SerializedObject(view);
                viewSo.FindProperty("_root").objectReferenceValue = root.gameObject;
                viewSo.FindProperty("_paper").objectReferenceValue = paperRect;
                viewSo.FindProperty("_title").objectReferenceValue = title;
                viewSo.FindProperty("_headline").objectReferenceValue = headline;
                viewSo.FindProperty("_rows").objectReferenceValue = rows;
                viewSo.FindProperty("_rowTemplate").objectReferenceValue = rowTemplate;
                viewSo.FindProperty("_empty").objectReferenceValue = empty;
                viewSo.FindProperty("_skipButton").objectReferenceValue = skip;
                viewSo.FindProperty("_skipLabel").objectReferenceValue = skipLabel;
                viewSo.FindProperty("_photoButton").objectReferenceValue = photo;
                viewSo.FindProperty("_photoLabel").objectReferenceValue = photoLabel;
                viewSo.ApplyModifiedPropertiesWithoutUndo();

                var controller = canvasGo.AddComponent<DayAwardsController>();
                var controllerSo = new SerializedObject(controller);
                controllerSo.FindProperty("_config").objectReferenceValue = reportConfig;
                controllerSo.FindProperty("_view").objectReferenceValue = view;
                controllerSo.ApplyModifiedPropertiesWithoutUndo();

                root.gameObject.SetActive(false);
                return PrefabUtility.SaveAsPrefabAsset(canvasGo, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(canvasGo);
            }
        }

        private static Image MakeImage(string name, Transform parent, Sprite sprite, Color color)
        {
            var image = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.sprite = sprite;
            image.type = sprite != null ? Image.Type.Sliced : Image.Type.Simple;
            image.color = color;
            return image;
        }

        private static TMP_Text MakeText(string name, Transform parent, TMP_FontAsset font, float size, FontStyles style, TextAlignmentOptions alignment)
        {
            var text = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            text.transform.SetParent(parent, false);
            text.font = font;
            text.fontSize = size;
            text.fontStyle = style;
            text.alignment = alignment;
            text.color = Ink;
            text.raycastTarget = false;
            text.text = string.Empty;
            return text;
        }

        private static void Rule(Transform parent)
        {
            var rule = MakeImage("Rule", parent, null, Ink);
            Height(rule.gameObject, 4f);
            rule.raycastTarget = false;
        }

        private static Button MakeButton(string name, Transform parent, Sprite sprite, TMP_FontAsset font, out TMP_Text label)
        {
            var image = MakeImage(name, parent, sprite, Ink);
            var element = image.gameObject.AddComponent<LayoutElement>();
            element.preferredWidth = 260f;
            element.preferredHeight = 64f;
            var button = image.gameObject.AddComponent<Button>();
            label = MakeText("Label", image.transform, font, 28f, FontStyles.Bold, TextAlignmentOptions.Center);
            label.color = Newsprint;
            Stretch(label.rectTransform);
            return button;
        }

        private static void Height(GameObject go, float height)
        {
            var element = go.GetComponent<LayoutElement>();
            if (element == null)
            {
                element = go.AddComponent<LayoutElement>();
            }

            element.preferredHeight = height;
            element.minHeight = height;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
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
    }
}
