using FishNet.Object;
using MrWashee.Shared;
using MrWashee.Venue;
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
    /// ekran üstü greybox panel <c>Upgrades_Screen</c> (<see cref="UpgradeScreenView"/>), gazinoda 3 dekor yeri
    /// <c>Upgrades_Decor</c> (<see cref="DecorSpot"/>, #134). Bağlamayı <c>VenueSession</c> yapar.
    /// </remarks>
    public static class UpgradesSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string CatalogPath = "Assets/_Project/Systems/Upgrades/Data/UpgradeCatalog.asset";
        public const string LogicName = "Upgrades_Logic";
        public const string ScreenName = "Upgrades_Screen";
        public const string DecorConfigPath = "Assets/_Project/Systems/Upgrades/Data/DecorConfig.asset";
        public const string DecorRootName = "Upgrades_Decor";
        public const string LayoutConfigPath = "Assets/_Project/Systems/Venue/Data/VenueLayoutConfig.asset";
        public const string KitModelFolder = "Assets/_Project/Systems/Venue/Art/Kit/Models/";

        /// <summary>Satın alınan parça → kit modeli.</summary>
        public static readonly (string id, string model)[] DecorModels =
        {
            (UpgradeIds.DecorLamp, "Decor_Lamp"), (UpgradeIds.DecorRug, "Decor_Rug"), (UpgradeIds.DecorPainting, "Painting")
        };

        private const string MaterialFolder = "Assets/_Project/Systems/Upgrades/Data";

        // Öneri: dekor yerleri tasarımda yok. Hepsi gazinonun baştan açık ön bölümünde (z 14 - 19,3; arka bölüm ve yan oda
        // kapalıyken de görünür, duvar yıkılınca yerinde kalır). Lamba sol duvarda koridorun başında, halı dolap girişinin
        // önünde, tablo girişin yanındaki ön duvarda. Yer işaretlerine göre: oda ölçüsü VenueLayoutConfig'ten.
        private const float LampFromPassage = -5.5f;
        private const float LampFromStart = 0.6f;
        private const float RugFromStart = 1.15f;
        private const float PaintingFromPassage = 1.95f;
        private const float PaintingHeight = 1.85f;

        /// <summary>Dekor parçasının Venue'deki yeri (dünya).</summary>
        public static Pose DecorPose(string id, VenueLayoutConfig config)
        {
            var l = config.CreateLayout();
            switch (id)
            {
                case UpgradeIds.DecorLamp:
                    return new Pose(new Vector3(l.PassageX + LampFromPassage, 0f, l.CasinoStartZ + LampFromStart), Quaternion.identity);
                case UpgradeIds.DecorRug:
                    return new Pose(new Vector3(l.PassageX, 0f, l.CasinoStartZ + RugFromStart), Quaternion.identity);
                case UpgradeIds.DecorPainting:
                    // Ön duvarın gazino yüzü; tablo odaya (+Z) bakar.
                    return new Pose(new Vector3(l.PassageX + PaintingFromPassage, PaintingHeight, l.CasinoStartZ + config.WallThickness), Quaternion.identity);
                default:
                    throw new System.ArgumentException(id);
            }
        }

        // DayReportBook'un kullandığı TMP font (Shared/Localization/Fonts): Türkçe harfler var.
        private const string FontGuid = "5ce2f249f1caa164ca289e1d6b3f6b9f";

        private static readonly string[][] ScreenTexts =
        {
            new[] { "upgrades.buy_for", "Satın al ({0} ₺)", "Buy (₺{0})" },
            new[] { "upgrades.missing", "{0} ₺ eksik", "₺{0} short" },
            new[] { "upgrades.needs", "Önce: {0}", "First: {0}" },
            new[] { "upgrades.goal", "Sıradaki hedef: {0} · {1} / {2} ₺", "Next goal: {0} · ₺{1} / {2}" },
            new[] { "upgrades.goal.locked", "Sırada: {0} · {1} ₺ · {2}", "Up next: {0} · ₺{1} · {2}" },
            new[] { "upgrades.goal.none", "Her şeye paran yetiyor!", "You can afford everything!" },
            new[] { "upgrades.renewed", "Mekanın %{0} kadarı yenilendi", "{0}% of the venue refurbished" }
        };

        /// <summary>Yalnızca gün sonu ekranını yeniden kurar; dekor yerlerine dokunmaz.</summary>
        [MenuItem("MrWashee/Kurulum/Upgrades (yalnızca ekran)")]
        public static void RunScreen()
        {
            var scene = OpenVenue();
            var logic = FindOrCreate(scene, LogicName);
            RebuildScreen(logic, GetOrAdd<UpgradesController>(logic));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[UpgradesSetup] Ekran tamam: {ScreenName} ({ScenePath}). Renkler için Menüler (yalnızca mekan ekranları).");
        }

        private static void RebuildScreen(GameObject logic, UpgradesController controller)
        {
            // Ekran her seferinde baştan kurulur (elle değiştirilmez, greybox).
            var old = logic.transform.Find(ScreenName);
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            var so = new SerializedObject(controller);
            so.FindProperty("_view").objectReferenceValue = BuildScreen(logic.transform, AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid)));
            so.ApplyModifiedPropertiesWithoutUndo();
            BuildSetup.EnsureTexts(LocTables.UI, ScreenTexts);
        }

        /// <summary>Yalnızca dekor yerlerini kurar (<see cref="DecorRootName"/>); ekrana ve öteki bağlantılara dokunmaz.</summary>
        [MenuItem("MrWashee/Kurulum/Upgrades (yalnızca dekor)")]
        public static void RunDecor()
        {
            var scene = OpenVenue();
            var logic = FindOrCreate(scene, LogicName);
            var controller = GetOrAdd<UpgradesController>(logic);
            var so = new SerializedObject(controller);
            so.FindProperty("_decor").objectReferenceValue = AssetDatabase.LoadAssetAtPath<DecorConfig>(DecorConfigPath);
            so.ApplyModifiedPropertiesWithoutUndo();
            BuildDecor(scene, controller);
            EnsureSceneIds(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[UpgradesSetup] Dekor tamam: {DecorRootName} ({ScenePath}).");
        }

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

            var logic = FindOrCreate(scene, LogicName);
            GetOrAdd<NetworkObject>(logic);
            var controller = GetOrAdd<UpgradesController>(logic);

            RebuildScreen(logic, controller);

            var so = new SerializedObject(controller);
            so.FindProperty("_catalog").objectReferenceValue = catalog;
            so.FindProperty("_decor").objectReferenceValue = AssetDatabase.LoadAssetAtPath<DecorConfig>(DecorConfigPath);
            so.ApplyModifiedPropertiesWithoutUndo();

            BuildDecor(scene, controller);
            EnsureSceneIds(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[UpgradesSetup] Tamam: {LogicName} ({ScenePath}).");
        }

        /// <summary>
        /// Gazinoya 3 dekor yeri (<see cref="DecorSpot"/>): lamba, halı, tablo. Her biri kendi <see cref="NetworkObject"/>'i,
        /// soluk renkli "hayalet" ve gerçek renkli parça. Her seferinde baştan kurulur.
        /// </summary>
        private static void BuildDecor(Scene scene, UpgradesController controller)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == DecorRootName)
                {
                    Object.DestroyImmediate(root);
                    break;
                }
            }

            var decorRoot = new GameObject(DecorRootName);
            SceneManager.MoveGameObjectToScene(decorRoot, scene);

            var ghost = MakeMaterial("DecorGhost", new Color(0.75f, 0.85f, 0.9f));
            var config = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(LayoutConfigPath);

            // Görünüş mekanın kendi kit modelleri (#198): greybox küpler döşenmiş gazinoda eşya gibi durmuyordu.
            foreach (var (id, model) in DecorModels)
            {
                var spot = Spot(decorRoot.transform, controller, id, DecorPose(id, config));
                AddModel(spot.Placed, model, null);
                AddModel(spot.Ghost, model, ghost);
                FitCollider(spot.Placed);
            }
        }

        /// <summary>
        /// FishNet sahne kimliğini en çok 0,25 sn'de bir üretir; art arda eklenen nesneler 0 kalır ve istemcide görünmez.
        /// Aynı üretici burada bir kez, bütün sahne için çağrılır; var olan kimlikler değişmez.
        /// </summary>
        private static void EnsureSceneIds(Scene scene)
        {
            var create = typeof(NetworkObject).GetMethod("CreateSceneId", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
            if (create == null)
            {
                throw new System.MissingMethodException("NetworkObject.CreateSceneId yok (FishNet sürümü değişti mi?)");
            }

            create.Invoke(null, new object[] { scene, false, 0 });
        }

        private static void AddModel(Transform parent, string model, Material material)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(KitModelFolder + model + ".fbx");
            if (asset == null)
            {
                Debug.LogError($"[UpgradesSetup] Model yok: {model}");
                return;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
                r.receiveGI = ReceiveGI.LightProbes;
                if (material != null)
                {
                    var slots = new Material[r.sharedMaterials.Length];
                    System.Array.Fill(slots, material);
                    r.sharedMaterials = slots;
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
        }

        /// <summary>Bakış kutusu modelin ölçüsünde; ince parçada (halı, tablo) nişan alınabilsin diye en az 10 cm.</summary>
        private static void FitCollider(Transform placed)
        {
            var root = placed.parent;
            var box = root.GetComponent<BoxCollider>();
            var min = Vector3.positiveInfinity;
            var max = Vector3.negativeInfinity;
            foreach (var filter in placed.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = filter.sharedMesh.bounds;
                for (var i = 0; i < 8; i++)
                {
                    var corner = mesh.center + Vector3.Scale(mesh.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    var p = root.InverseTransformPoint(filter.transform.TransformPoint(corner));
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
            }

            box.isTrigger = true; // Yalnızca bakış için: soluk parça kimseyi ya da sandalyeyi itmesin.
            box.center = (min + max) / 2f;
            box.size = Vector3.Max(max - min, Vector3.one * 0.1f);
        }

        private readonly struct SpotParts
        {
            public SpotParts(Transform ghost, Transform placed)
            {
                Ghost = ghost;
                Placed = placed;
            }

            public Transform Ghost { get; }

            public Transform Placed { get; }
        }

        private static SpotParts Spot(Transform parent, UpgradesController controller, string id, Pose pose)
        {
            var go = new GameObject("Decor_" + id);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pose.position, pose.rotation);
            go.AddComponent<NetworkObject>();
            var box = go.AddComponent<BoxCollider>();
            var ghost = new GameObject("Ghost").transform;
            ghost.SetParent(go.transform, false);
            var placed = new GameObject("Placed").transform;
            placed.SetParent(go.transform, false);

            var spot = go.AddComponent<DecorSpot>();
            var so = new SerializedObject(spot);
            so.FindProperty("_upgradeId").stringValue = id;
            so.FindProperty("_controller").objectReferenceValue = controller;
            so.FindProperty("_ghost").objectReferenceValue = ghost.gameObject;
            so.FindProperty("_placed").objectReferenceValue = placed.gameObject;
            so.FindProperty("_lookCollider").objectReferenceValue = box;
            so.ApplyModifiedPropertiesWithoutUndo();
            ghost.gameObject.SetActive(false);
            placed.gameObject.SetActive(false);
            box.enabled = false;
            return new SpotParts(ghost, placed);
        }

        private static Material MakeMaterial(string name, Color color)
        {
            var path = $"{MaterialFolder}/{name}.mat";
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

            var root = MakePanel("Root", canvasGo.transform, new Vector2(980, 900), new Color(0.08f, 0.07f, 0.06f, 0.94f));
            var title = MakeText("Title", root, font, 44, TextAlignmentOptions.Center);
            Place(title.rectTransform, new Vector2(0, 400), new Vector2(900, 60));

            var balance = MakeText("Balance", root, font, 30, TextAlignmentOptions.Center);
            Place(balance.rectTransform, new Vector2(0, 350), new Vector2(900, 40));

            // Sıradaki hedef: yazı ve dolan çubuk.
            var goal = MakeText("Goal", root, font, 26, TextAlignmentOptions.Center);
            Place(goal.rectTransform, new Vector2(0, 302), new Vector2(900, 36));
            goal.enableAutoSizing = true;
            goal.fontSizeMin = 18;
            goal.fontSizeMax = 26;
            goal.textWrappingMode = TextWrappingModes.NoWrap;
            var track = MakePanel("GoalTrack", root, new Vector2(860, 18), new Color(0.35f, 0.28f, 0.2f, 0.45f));
            Place(track, new Vector2(0, 274), new Vector2(860, 18));
            var fill = MakePanel("GoalFill", track, Vector2.zero, new Color(0.3f, 0.6f, 0.32f));
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(0f, 1f);
            fill.offsetMin = fill.offsetMax = Vector2.zero;
            var renewed = MakeText("Renewed", root, font, 22, TextAlignmentOptions.Center);
            Place(renewed.rectTransform, new Vector2(0, 244), new Vector2(900, 30));

            var content = BuildSetup.BuildScroll(root, new Vector2(50, -228), new Vector2(880, 500));
            var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 8;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var row = MakePanel("RowTemplate", content, new Vector2(860, 66), new Color(0.2f, 0.15f, 0.1f));
            row.gameObject.AddComponent<LayoutElement>().preferredHeight = 66;
            var label = MakeText("Label", row, font, 27, TextAlignmentOptions.MidlineLeft);
            label.rectTransform.anchorMin = new Vector2(0, 0.4f);
            label.rectTransform.anchorMax = new Vector2(0.68f, 1);
            label.rectTransform.offsetMin = new Vector2(14, 0);
            label.rectTransform.offsetMax = Vector2.zero;
            label.enableAutoSizing = true;
            label.fontSizeMin = 18;
            label.fontSizeMax = 27;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            var info = MakeText("Info", row, font, 19, TextAlignmentOptions.MidlineLeft);
            info.rectTransform.anchorMin = Vector2.zero;
            info.rectTransform.anchorMax = new Vector2(0.68f, 0.42f);
            info.rectTransform.offsetMin = new Vector2(14, 2);
            info.rectTransform.offsetMax = Vector2.zero;
            info.textWrappingMode = TextWrappingModes.NoWrap;
            var buy = MakeButton("BuyButton", row, font, new Color(0.25f, 0.55f, 0.3f));
            buy.anchorMin = new Vector2(0.7f, 0.1f);
            buy.anchorMax = new Vector2(0.99f, 0.9f);
            buy.offsetMin = Vector2.zero;
            buy.offsetMax = Vector2.zero;
            var buyText = buy.GetComponentInChildren<TextMeshProUGUI>();
            buyText.enableAutoSizing = true;
            buyText.fontSizeMin = 16;
            buyText.fontSizeMax = 24;
            buyText.textWrappingMode = TextWrappingModes.NoWrap;
            row.gameObject.SetActive(false);

            var status = MakeText("Status", root, font, 28, TextAlignmentOptions.Center);
            Place(status.rectTransform, new Vector2(0, -306), new Vector2(900, 40));

            var waiting = MakeText("WaitingForHost", root, font, 28, TextAlignmentOptions.Center);
            Place(waiting.rectTransform, new Vector2(0, -346), new Vector2(900, 40));

            var done = MakeButton("DoneButton", root, font, new Color(0.35f, 0.3f, 0.25f));
            Place(done, new Vector2(0, -402), new Vector2(260, 60));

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
            so.FindProperty("_goal").objectReferenceValue = goal;
            so.FindProperty("_goalFill").objectReferenceValue = fill;
            so.FindProperty("_renewed").objectReferenceValue = renewed;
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
