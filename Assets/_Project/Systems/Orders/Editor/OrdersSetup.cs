using System.Collections.Generic;
using FishNet.Object;
using MrWashee.Player;
using MrWashee.Shared;
using MrWashee.Venue;
using MrWashee.Venue.Editor;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrWashee.Orders.Editor
{
    /// <summary>
    /// Online siparişi kurar (docs/26 §4, #142). Tekrar çalıştırılabilir. Unity açıkken <c>MrWashee/Kurulum/Siparis</c>,
    /// kapalıyken <c>-batchmode -executeMethod MrWashee.Orders.Editor.OrdersSetup.Run</c>.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item><c>Data/OrdersConfig.asset</c>; UI metinleri (<c>orders.*</c>) ve defter kalemleri (<c>category.order*</c>).</item>
    /// <item>Prefab'lar: kurye ve hırsız (<c>Gang/Prefabs/GangMember</c>'ın gövdesi: ragdoll + <c>CombatBody</c>; çeteci beyni yerine
    /// <see cref="OrderNpc"/> ve <see cref="OrderHands"/>), paket (<c>Player/Testing/GrabbableCube</c>'ın gövdesi +
    /// <see cref="OrderPackage"/>).</item>
    /// <item>Venue sahnesine <c>Orders_Terminal</c> (tezgahın üstünde bilgisayar: <see cref="OrdersController"/> + <see cref="OrderTerminal"/>,
    /// ekranı ve noktaları: sokakta doğma, depoda teslim, sokağın iki ucu).</item>
    /// </list>
    /// </remarks>
    public static class OrdersSetup
    {
        public const string Root = "Assets/_Project/Systems/Orders/";
        public const string ConfigPath = Root + "Data/OrdersConfig.asset";
        public const string CourierPath = Root + "Prefabs/OrderCourier.prefab";
        public const string ThiefPath = Root + "Prefabs/OrderThief.prefab";
        public const string PackagePath = Root + "Prefabs/OrderPackage.prefab";
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string TerminalName = "Orders_Terminal";

        private const string GangMemberPath = "Assets/_Project/Systems/Gang/Prefabs/GangMember.prefab";
        private const string GrabbableCubePath = "Assets/_Project/Systems/Player/Testing/GrabbableCube.prefab";
        private const string VenueLayoutPath = "Assets/_Project/Systems/Venue/Data/VenueLayoutConfig.asset";
        private const string LaundromatScene = "Assets/_Project/Scenes/Venue_Laundromat.unity";
        private const string FontGuid = "5ce2f249f1caa164ca289e1d6b3f6b9f";

        /// <summary>UI tablosu: anahtar, Türkçe, İngilizce.</summary>
        public static readonly string[][] UiTexts =
        {
            new[] { "orders.terminal.prompt", "Bilgisayardan sipariş ver", "Order on the computer" },
            new[] { "orders.terminal.title", "Toptan sipariş · {0}-{1} dk'da depoya teslim", "Wholesale orders · to the storeroom in {0}-{1} min" },
            new[] { "orders.terminal.hint", "Tıkla: sipariş ver · E/Esc: kalk", "Click: order · E/Esc: leave" },
            new[] { "orders.terminal.row", "{0} ₺ temiz · {1}", "₺{0} clean · {1}" },
            new[] { "orders.terminal.order", "Sipariş ver", "Order" },
            new[] { "orders.terminal.close", "Kalk", "Leave" },
            new[] { "orders.terminal.insurance_on", "Sigorta: açık (+%{0})", "Insurance: on (+{0}%)" },
            new[] { "orders.terminal.insurance_off", "Sigorta: kapalı", "Insurance: off" },
            new[] { "orders.terminal.insured", "sigortalı", "insured" },
            new[] { "orders.terminal.orders", "Siparişler", "Orders" },
            new[] { "orders.terminal.none", "Sipariş yok", "No orders" },
            new[] { "orders.terminal.stock", "Depoda: {0}", "In stock: {0}" },
            new[] { "orders.terminal.pending", "Yerleştirilecek eşya: {0}", "Items to place: {0}" },
            new[] { "orders.state.in_transit", "yolda · {0} sn", "on the way · {0}s" },
            new[] { "orders.state.courier", "kurye geliyor", "courier arriving" },
            new[] { "orders.state.waiting", "depoda bekliyor", "waiting in the storeroom" },
            new[] { "orders.state.secured", "teslim alındı", "picked up" },
            new[] { "orders.state.stolen", "çalındı!", "stolen!" },
            new[] { "orders.state.opened", "açıldı", "opened" },
            new[] { "orders.state.lost", "kayıp", "lost" },
            new[] { "orders.result.ok", "Sipariş verildi.", "Order placed." },
            new[] { "orders.result.money", "Temiz para yetmiyor.", "Not enough clean money." },
            new[] { "orders.result.full", "Çok fazla açık sipariş var.", "Too many open orders." },
            new[] { "orders.result.unknown", "Bu ürün yok.", "Unknown item." },
            new[] { "orders.package.open", "Paketi aç", "Open the package" },
            new[] { "orders.package.stocked", "Paketten çıktı: {0} x{1}. Depoya girdi.", "Inside: {0} x{1}. Added to stock." },
            new[] { "orders.package.placeable", "Paketten çıktı: {0} x{1}. Yapı modunda yerleştir.", "Inside: {0} x{1}. Place it in build mode." },
            new[] { "orders.item.drinks_crate", "İçki kasası", "Drinks crate" },
            new[] { "orders.item.detergent", "Deterjan", "Detergent" },
            new[] { "orders.item.chip_set", "Çip takımı", "Chip set" },
            new[] { "orders.item.stool", "Tabure", "Stool" },
            new[] { "orders.gives.drinks_crate", "{0} pahalı içki", "{0} pricier drinks" },
            new[] { "orders.gives.detergent", "{0} pahalı yıkama", "{0} pricier washes" },
            new[] { "orders.gives.chip_set", "{0} yüksek bahis", "{0} higher bets" },
            new[] { "orders.gives.stool", "yerleştirilir", "place it yourself" },
            new[] { "orders.left.drinks_crate", "{0} iyi içki", "{0} good drinks" },
            new[] { "orders.left.detergent", "{0} yıkamalık deterjan", "detergent for {0} washes" },
            new[] { "orders.left.chip_set", "{0} ellik çip", "chips for {0} hands" },
            new[] { "orders.effect.drinks_crate", "Sıradaki {0} içki daha pahalıya satılır.", "The next {0} drinks sell for more." },
            new[] { "orders.effect.detergent", "Sıradaki {0} yıkama daha çok kazandırır.", "The next {0} washes earn more." },
            new[] { "orders.effect.chip_set", "Masalarda sıradaki {0} el daha çok kazandırır.", "The next {0} hands at the tables earn more." }
        };

        /// <summary>Kuryenin paketi bırakınca söyledikleri (Dialogue tablosu).</summary>
        public static readonly string[][] CourierTexts =
        {
            new[] { "orders.courier.line1", "Siparişiniz geldi. Açarsanız görürsünüz.", "Your order's here. Open it and see." },
            new[] { "orders.courier.line2", "Paket burada. Göz önünde bırakmayın, bu sokakta kaybolur.", "Package is here. Don't leave it out, things vanish on this street." },
            new[] { "orders.courier.line3", "İmza lazım değil. Bahşiş olurdu.", "No signature needed. A tip would do." }
        };

        /// <summary>Defter tablosu: kalem adları.</summary>
        public static readonly string[][] LedgerTexts =
        {
            new[] { "category." + OrderBook.CategoryOrder, "Siparişler", "Orders" },
            new[] { "category." + OrderBook.CategoryInsurance, "Sipariş sigortası", "Order insurance" },
            new[] { "category." + OrderBook.CategoryRefund, "Sigorta ödemesi", "Insurance payout" }
        };

        [MenuItem("MrWashee/Kurulum/Siparis")]
        public static void Run()
        {
            EnsureFolder(Root + "Prefabs");
            var config = AssetDatabase.LoadAssetAtPath<OrdersConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<OrdersConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
                AssetDatabase.SaveAssets();
            }

            var courierMat = EnsureMaterial("OrderCourier", new Color(0.95f, 0.72f, 0.2f));
            var thiefMat = EnsureMaterial("OrderThief", new Color(0.18f, 0.18f, 0.22f));
            var packageMat = EnsureMaterial("OrderPackage", new Color(0.72f, 0.55f, 0.36f));

            var courier = BuildNpc(CourierPath, OrderNpc.NpcRole.Courier, "courier", courierMat);
            var thief = BuildNpc(ThiefPath, OrderNpc.NpcRole.Thief, "thief", thiefMat);
            var package = BuildPackage(packageMat);

            EnsureTexts(LocTables.UI, UiTexts);
            EnsureTexts(LocTables.Ledger, LedgerTexts);
            BindSpeech();

            var scene = OpenVenue();
            var layout = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(VenueLayoutPath);
            BuildTerminal(scene, AssetDatabase.LoadAssetAtPath<OrdersConfig>(ConfigPath), layout, courier, thief, package);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[OrdersSetup] Tamam: sipariş bilgisayarı, kurye, hırsız ve paket kuruldu.");
        }

        /// <summary>
        /// Kuryenin sözleri ve açılan paketin mesajı: metinler, yazı tipi ve balon (öneri, oyun testi). Sahneye dokunmaz.
        /// Menü <c>MrWashee/Kurulum/Siparis sozleri</c>.
        /// </summary>
        [MenuItem("MrWashee/Kurulum/Siparis sozleri")]
        public static void BindSpeech()
        {
            EnsureTexts(LocTables.UI, UiTexts);
            EnsureTexts(LocTables.Dialogue, CourierTexts);
            var config = new SerializedObject(AssetDatabase.LoadAssetAtPath<OrdersConfig>(ConfigPath));
            var lines = config.FindProperty("_courierLines");
            lines.arraySize = CourierTexts.Length;
            for (var i = 0; i < CourierTexts.Length; i++)
            {
                lines.GetArrayElementAtIndex(i).stringValue = CourierTexts[i][0];
            }

            // Sokaktaki yayanın balonuyla aynı yazı tipi ve malzeme.
            var street = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>("Assets/_Project/Systems/Street/Data/StreetLifeConfig.asset"));
            config.FindProperty("_speechFont").objectReferenceValue = street.FindProperty("_speechFont").objectReferenceValue;
            config.FindProperty("_speechBubble").objectReferenceValue = street.FindProperty("_speechBubble").objectReferenceValue;
            config.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("[OrdersSetup] Sipariş sözleri kuruldu.");
        }

        /// <summary>Kurye ve hırsızın ellerini bağlar (#187); kurye, paketin kendi modelini taşır.</summary>
        [MenuItem("MrWashee/Kurulum/Siparis Elleri")]
        public static void BindHands()
        {
            foreach (var path in new[] { CourierPath, ThiefPath })
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    AddHands(root, path == CourierPath);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[OrdersSetup] Tamam: kurye ve hırsızın elleri bağlandı.");
        }

        private static void AddHands(GameObject root, bool courier)
        {
            var hands = root.GetComponent<OrderHands>();
            hands = hands != null ? hands : root.AddComponent<OrderHands>();
            var so = new SerializedObject(hands);
            so.FindProperty("_boxModel").objectReferenceValue = courier
                ? AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath("Dev_Package"))
                : null;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---- Prefab'lar ----

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
            }
        }

        private static Material EnsureMaterial(string name, Color color)
        {
            var path = Root + "Prefabs/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                var source = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Systems/Gang/Prefabs/GangMember.mat");
                material = source != null ? new Material(source) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            material.color = color;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static OrderNpc BuildNpc(string path, OrderNpc.NpcRole role, string typeId, Material material)
        {
            var root = PrefabUtility.LoadPrefabContents(GangMemberPath);
            try
            {
                root.name = System.IO.Path.GetFileNameWithoutExtension(path);
                foreach (var behaviour in root.GetComponents<MonoBehaviour>())
                {
                    if (behaviour != null && behaviour.GetType().Name == "GangMember")
                    {
                        Object.DestroyImmediate(behaviour);
                    }
                }

                var npc = root.GetComponent<OrderNpc>() ?? root.AddComponent<OrderNpc>();
                var so = new SerializedObject(npc);
                so.FindProperty("_role").enumValueIndex = (int)role;
                so.FindProperty("_agent").objectReferenceValue = root.GetComponent<NavMeshAgent>();
                so.FindProperty("_typeId").stringValue = typeId;
                so.ApplyModifiedPropertiesWithoutUndo();
                AddHands(root, role == OrderNpc.NpcRole.Courier);
                Paint(root, material);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return AssetDatabase.LoadAssetAtPath<OrderNpc>(path);
        }

        private static OrderPackage BuildPackage(Material material)
        {
            var root = PrefabUtility.LoadPrefabContents(GrabbableCubePath);
            try
            {
                root.name = "OrderPackage";
                root.transform.localScale = new Vector3(0.6f, 0.4f, 0.45f);
                var package = root.GetComponent<OrderPackage>() ?? root.AddComponent<OrderPackage>();
                var so = new SerializedObject(package);
                so.FindProperty("_grab").objectReferenceValue = root.GetComponent<GrabbableBody>();
                so.ApplyModifiedPropertiesWithoutUndo();
                var body = root.GetComponent<Rigidbody>();
                if (body != null)
                {
                    body.mass = 6f;
                }

                Paint(root, material);
                PrefabUtility.SaveAsPrefabAsset(root, PackagePath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            return AssetDatabase.LoadAssetAtPath<OrderPackage>(PackagePath);
        }

        private static void Paint(GameObject root, Material material)
        {
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                renderer.sharedMaterial = material;
            }
        }

        // ---- Sahne ----

        private static void BuildTerminal(Scene scene, OrdersConfig config, VenueLayoutConfig layout, OrderNpc courier, OrderNpc thief,
            OrderPackage package)
        {
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name == TerminalName)
                {
                    Object.DestroyImmediate(go);
                }
            }

            var counter = CounterTop(out var counterBounds);
            var top = counter ? counterBounds.max.y : 1f;
            var spot = counter
                ? new Vector3(counterBounds.center.x, top, counterBounds.center.z + counterBounds.extents.z * 0.55f)
                : new Vector3(-2.5f, top, 3.2f);

            var root = new GameObject(TerminalName);
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = spot;
            root.transform.rotation = Quaternion.LookRotation(Vector3.left); // ekran tezgahın arkasındaki çalışana bakar
            root.AddComponent<NetworkObject>();
            var collider = root.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.25f, 0f);
            collider.size = new Vector3(0.55f, 0.5f, 0.45f);

            var dark = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Systems/Venue/Materials/Greybox_Machine.mat");
            var screenMat = EnsureMaterial("OrderScreen", new Color(0.35f, 0.75f, 0.45f));
            Cube(root.transform, "Monitor", new Vector3(0f, 0.27f, -0.05f), new Vector3(0.5f, 0.38f, 0.32f), dark);
            Cube(root.transform, "Screen", new Vector3(0f, 0.28f, 0.115f), new Vector3(0.42f, 0.3f, 0.01f), screenMat);
            Cube(root.transform, "Keyboard", new Vector3(0f, 0.015f, 0.25f), new Vector3(0.44f, 0.03f, 0.15f), dark);

            var venue = layout != null ? layout.CreateLayout() : null;
            var w = venue != null ? venue.HalfWidth : 6f;
            var depotZ = venue != null ? venue.DepotStartZ : 10f;
            var passageX = venue != null ? venue.PassageX : 3f;
            var street = Point(root.transform, "StreetSpawn", new Vector3(w + 2f, 0f, -4f));
            var drop = Point(root.transform, "DropPoint", new Vector3(passageX - 1.8f, 0f, depotZ + 1.2f));
            var escapeLeft = Point(root.transform, "EscapeLeft", new Vector3(-w - 2.5f, 0f, -4.5f));
            var escapeRight = Point(root.transform, "EscapeRight", new Vector3(w + 2.5f, 0f, -4.5f));

            var controller = root.AddComponent<OrdersController>();
            var cso = new SerializedObject(controller);
            cso.FindProperty("_config").objectReferenceValue = config;
            cso.FindProperty("_packagePrefab").objectReferenceValue = package;
            cso.FindProperty("_courierPrefab").objectReferenceValue = courier;
            cso.FindProperty("_thiefPrefab").objectReferenceValue = thief;
            cso.FindProperty("_streetSpawn").objectReferenceValue = street;
            cso.FindProperty("_dropPoint").objectReferenceValue = drop;
            var escapes = cso.FindProperty("_escapePoints");
            escapes.arraySize = 2;
            escapes.GetArrayElementAtIndex(0).objectReferenceValue = escapeLeft;
            escapes.GetArrayElementAtIndex(1).objectReferenceValue = escapeRight;
            cso.ApplyModifiedPropertiesWithoutUndo();

            var view = BuildScreen(root.transform);
            var terminal = root.AddComponent<OrderTerminal>();
            var tso = new SerializedObject(terminal);
            tso.FindProperty("_controller").objectReferenceValue = controller;
            tso.FindProperty("_view").objectReferenceValue = view;
            tso.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Tezgahın üst tablası (Venue_Laundromat alt sahnesinde): yalnızca konum okunur, sahne kaydedilmeden kapanır.</summary>
        private static bool CounterTop(out Bounds bounds)
        {
            bounds = default;
            var existing = SceneManager.GetSceneByPath(LaundromatScene);
            var opened = !existing.IsValid() || !existing.isLoaded;
            var scene = opened ? EditorSceneManager.OpenScene(LaundromatScene, OpenSceneMode.Additive) : existing;
            try
            {
                foreach (var go in scene.GetRootGameObjects())
                {
                    foreach (var t in go.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name == "Counter_Top" && t.TryGetComponent<Renderer>(out var renderer))
                        {
                            bounds = renderer.bounds;
                            return true;
                        }
                    }
                }

                return false;
            }
            finally
            {
                if (opened)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }

        private static Transform Point(Transform parent, string name, Vector3 world)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, true);
            t.position = world;
            return t;
        }

        private static void Cube(Transform parent, string name, Vector3 local, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = local;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = scale;
            if (material != null)
            {
                go.GetComponent<MeshRenderer>().sharedMaterial = material;
            }
        }

        // ---- Ekran (greybox) ----

        private static OrderTerminalView BuildScreen(Transform parent)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
            var canvasGo = new GameObject("Orders_Screen", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 14;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var root = Rect("Root", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var panel = Rect("Panel", root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1100f, 760f));
            var bg = panel.gameObject.AddComponent<Image>();
            bg.color = new Color(0.04f, 0.09f, 0.06f, 0.95f);

            var title = Text("Title", panel, font, 40, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(1000f, 56f));
            var rows = Rect("Rows", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -110f), new Vector2(620f, 360f));
            rows.pivot = new Vector2(0f, 1f);
            var layout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 10f;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;

            var template = BuildRow(rows, font);

            var insurance = Button("Insurance", panel, font, new Vector2(0f, 0f), new Vector2(40f, 150f), new Vector2(380f, 60f), out var insuranceLabel);
            var close = Button("Close", panel, font, new Vector2(1f, 0f), new Vector2(-40f, 40f), new Vector2(200f, 60f), out var closeLabel);
            var orders = Text("Orders", panel, font, 26, TextAlignmentOptions.TopLeft, new Vector2(1f, 1f), new Vector2(-40f, -110f), new Vector2(380f, 360f));
            var stock = Text("Stock", panel, font, 26, TextAlignmentOptions.TopLeft, new Vector2(0f, 0f), new Vector2(460f, 150f), new Vector2(600f, 70f));
            var status = Text("Status", panel, font, 30, TextAlignmentOptions.Left, new Vector2(0f, 0f), new Vector2(40f, 90f), new Vector2(700f, 44f));
            var hint = Text("Hint", panel, font, 24, TextAlignmentOptions.BottomLeft, new Vector2(0f, 0f), new Vector2(40f, 30f), new Vector2(700f, 40f));

            var view = canvasGo.AddComponent<OrderTerminalView>();
            var so = new SerializedObject(view);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_hint").objectReferenceValue = hint;
            so.FindProperty("_rowsParent").objectReferenceValue = rows;
            so.FindProperty("_rowTemplate").objectReferenceValue = template;
            so.FindProperty("_insuranceButton").objectReferenceValue = insurance;
            so.FindProperty("_insuranceLabel").objectReferenceValue = insuranceLabel;
            so.FindProperty("_closeButton").objectReferenceValue = close;
            so.FindProperty("_closeLabel").objectReferenceValue = closeLabel;
            so.FindProperty("_orders").objectReferenceValue = orders;
            so.FindProperty("_stock").objectReferenceValue = stock;
            so.FindProperty("_status").objectReferenceValue = status;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return view;
        }

        private static OrderTerminalRow BuildRow(Transform parent, TMP_FontAsset font)
        {
            var row = Rect("RowTemplate", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(620f, 78f));
            var bg = row.gameObject.AddComponent<Image>();
            bg.color = new Color(0.1f, 0.2f, 0.13f, 1f);
            var name = Text("Name", row, font, 30, TextAlignmentOptions.Left, new Vector2(0f, 1f), new Vector2(16f, -6f), new Vector2(360f, 38f));
            var info = Text("Info", row, font, 22, TextAlignmentOptions.Left, new Vector2(0f, 0f), new Vector2(16f, 6f), new Vector2(360f, 30f));
            var button = Button("Order", row, font, new Vector2(1f, 0.5f), new Vector2(-12f, 0f), new Vector2(200f, 56f), out var label);
            var component = row.gameObject.AddComponent<OrderTerminalRow>();
            var so = new SerializedObject(component);
            so.FindProperty("_name").objectReferenceValue = name;
            so.FindProperty("_info").objectReferenceValue = info;
            so.FindProperty("_button").objectReferenceValue = button;
            so.FindProperty("_buttonLabel").objectReferenceValue = label;
            so.ApplyModifiedPropertiesWithoutUndo();
            row.gameObject.SetActive(false);
            return component;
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
            text.color = new Color(0.82f, 1f, 0.84f);
            text.raycastTarget = false;
            return text;
        }

        private static Button Button(string name, Transform parent, TMP_FontAsset font, Vector2 anchor, Vector2 position, Vector2 size,
            out TextMeshProUGUI label)
        {
            var rect = Rect(name, parent, anchor, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.22f, 0.5f, 0.3f, 1f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            label = Text("Label", rect, font, 26, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, size);
            return button;
        }

        // ---- Metinler ----

        private static void EnsureTexts(string tableName, string[][] rows)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(tableName);
            if (collection == null)
            {
                Debug.LogError($"[OrdersSetup] {tableName} tablosu yok.");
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
    }
}
