using FishNet.Object;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrWashee.Economy.Editor
{
    /// <summary>
    /// Büyük mafya vadesi kurulumu (#144). Tekrar çalıştırmak güvenli. Unity açıkken menü <c>MrWashee/Kurulum/Mafya Vadesi</c>;
    /// kapalıyken <c>-batchmode -executeMethod MrWashee.Economy.Editor.DebtSetup.Run -quit</c>.
    /// </summary>
    public static class DebtSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string ConfigPath = "Assets/_Project/Systems/Economy/Data/DebtConfig.asset";
        public const string LogicName = "Economy_Debt";
        public const string ScreenName = "Mafia_Notice";
        private const string FontGuid = "5ce2f249f1caa164ca289e1d6b3f6b9f";

        private static readonly string[][] UiTexts =
        {
            new[] { "report.debt.next", "Mafya vadesine {0} gün: {1} ₺ (temiz)", "Mafia payment in {0} days: ₺{1} (clean)" },
            new[] { "mafia.notice.title.announced", "Büyük mafyanın adamları geldi", "The big mafia's men are here" },
            new[] { "mafia.notice.announced", "\"Bu mekan bize borçlu. İhtiyar söylemedi mi? İlk vade {0}. gün sonu: {1} ₺, temiz para. Kirli para getirme. Her 5 günde bir uğrayacağız.\"", "\"This place owes us. Didn't the old man tell you? First payment at the end of day {0}: ₺{1}, clean money. Don't bring dirty cash. We'll drop by every 5 days.\"" },
            new[] { "mafia.notice.title.paid", "Vade ödendi", "Payment made" },
            new[] { "mafia.notice.paid", "{0} ₺ temiz para alındı. Sıradaki vade {1}. gün sonu: {2} ₺.", "₺{0} clean money taken. Next payment at the end of day {1}: ₺{2}." },
            new[] { "mafia.notice.title.partial", "Vade ödenemedi!", "Payment missed!" },
            new[] { "mafia.notice.partial", "Kasada yalnızca {0} ₺ temiz para vardı. Kalan {1} ₺ sonraki vadeye iki katıyla eklendi (+{2} ₺). Bir daha olursa mekan bizim.", "Only ₺{0} clean money in the till. The remaining ₺{1} is added to the next payment, doubled (+₺{2}). Next time, the place is ours." },
            new[] { "mafia.notice.title.penalty", "Mafyanın cezası", "The mafia's penalty" },
            new[] { "mafia.notice.room_locked", "Gazinonun bir köşesi {0}. gün sonuna kadar kilitli.", "Part of the casino is locked until the end of day {0}." },
            new[] { "mafia.notice.machine_seized", "Bir çamaşır makinesine {0}. gün sonuna kadar el konuldu.", "A washing machine is seized until the end of day {0}." },
            new[] { "mafia.notice.title.lost", "Mekan mafyaya geçti", "The mafia took the place" },
            new[] { "mafia.notice.lost", "İkinci vade de ödenemedi. Anahtarları teslim ettiniz. Oyun bitti.", "Another payment missed. You handed over the keys. Game over." },
            new[] { "mafia.notice.ok", "Tamam", "OK" },
            new[] { "mafia.notice.menu", "Ana menü", "Main menu" }
        };

        private static readonly string[][] LedgerTexts =
        {
            new[] { "category." + MafiaDebt.Category, "Mafya vadesi", "Mafia payment" }
        };

        [MenuItem("MrWashee/Kurulum/Mafya Vadesi")]
        public static void Run()
        {
            if (AssetDatabase.LoadAssetAtPath<DebtConfig>(ConfigPath) == null)
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<DebtConfig>(), ConfigPath);
                AssetDatabase.SaveAssets();
            }

            var scene = OpenVenue();
            var config = AssetDatabase.LoadAssetAtPath<DebtConfig>(ConfigPath);
            var logic = FindOrCreate(scene, LogicName);
            GetOrAdd<NetworkObject>(logic);
            var controller = GetOrAdd<DebtController>(logic);
            var old = logic.transform.Find(ScreenName);
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            var view = BuildScreen(logic.transform);
            var so = new SerializedObject(controller);
            so.FindProperty("_config").objectReferenceValue = config;
            so.FindProperty("_view").objectReferenceValue = view;
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureTexts("UI", UiTexts);
            EnsureTexts("Ledger", LedgerTexts);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[DebtSetup] Tamam");
        }

        private static MafiaNoticeView BuildScreen(Transform parent)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
            var canvasGo = new GameObject(ScreenName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 30;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var root = Rect("Root", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            root.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.82f);
            var panel = Rect("Panel", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 520f));
            panel.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.02f, 0.02f, 0.97f);
            var title = Text("Title", panel, font, 56, TextAlignmentOptions.Top, new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(1000f, 80f));
            title.color = new Color(0.95f, 0.3f, 0.25f);
            var body = Text("Body", panel, font, 32, TextAlignmentOptions.Top, new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(980f, 240f));
            var button = Button("Button", panel, font, new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(260f, 70f), out var label);

            var view = canvasGo.AddComponent<MafiaNoticeView>();
            var so = new SerializedObject(view);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_body").objectReferenceValue = body;
            so.FindProperty("_button").objectReferenceValue = button;
            so.FindProperty("_buttonLabel").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return view;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = anchorMin == anchorMax ? anchorMin : new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            if (anchorMin == anchorMax)
            {
                rect.sizeDelta = size;
            }
            else
            {
                rect.offsetMin = rect.offsetMax = Vector2.zero;
            }

            return rect;
        }

        private static TextMeshProUGUI Text(string name, Transform parent, TMP_FontAsset font, float size, TextAlignmentOptions align,
            Vector2 anchor, Vector2 position, Vector2 box)
        {
            var rect = Rect(name, parent, anchor, anchor, position, box);
            var text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (font != null)
            {
                text.font = font;
            }

            text.fontSize = size;
            text.alignment = align;
            text.color = new Color(1f, 0.92f, 0.88f);
            text.raycastTarget = false;
            return text;
        }

        private static Button Button(string name, Transform parent, TMP_FontAsset font, Vector2 anchor, Vector2 position, Vector2 size,
            out TextMeshProUGUI label)
        {
            var rect = Rect(name, parent, anchor, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.55f, 0.12f, 0.1f, 1f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            label = Text("Label", rect, font, 30, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return button;
        }

        private static void EnsureTexts(string tableName, string[][] rows)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(tableName);
            if (collection == null)
            {
                Debug.LogError($"[DebtSetup] {tableName} tablosu yok.");
                return;
            }

            foreach (var row in rows)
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
            go.TryGetComponent<T>(out var existing) ? existing : go.AddComponent<T>();
    }
}
