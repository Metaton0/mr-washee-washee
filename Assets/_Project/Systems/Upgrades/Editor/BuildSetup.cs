using FishNet.Object;
using MrWashee.Venue;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrWashee.Upgrades.Editor
{
    /// <summary>
    /// Build modu kurulumu (#143). Tekrar çalıştırmak güvenli. Unity açıkken menü <c>MrWashee/Kurulum/Build Modu</c>; kapalıyken
    /// <c>-batchmode -executeMethod MrWashee.Upgrades.Editor.BuildSetup.Run -quit</c>. Önce <c>Venue Buyut</c> çalışmış olmalı
    /// (yıkılabilir duvar ve genişletme odası onun işi).
    /// </summary>
    public static class BuildSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string ConfigPath = "Assets/_Project/Systems/Upgrades/Data/BuildConfig.asset";
        public const string LayoutConfigPath = "Assets/_Project/Systems/Venue/Data/VenueLayoutConfig.asset";
        public const string GhostMaterialPath = "Assets/_Project/Systems/Upgrades/Data/BuildGhost.mat";
        public const string StoolMaterialPath = "Assets/_Project/Systems/Upgrades/Data/BuildStool.mat";
        public const string LogicName = "Upgrades_Build";
        public const string ScreenName = "Build_Screen";
        private const string FontGuid = "5ce2f249f1caa164ca289e1d6b3f6b9f";

        private static readonly string[][] UiTexts =
        {
            new[] { "build.title", "Build modu · {0}. gün sonu", "Build mode · end of day {0}" },
            new[] { "build.balance", "Temiz para: {0} ₺", "Clean money: ₺{0}" },
            new[] { "build.close", "Kapat", "Close" },
            new[] { "build.hint", "B · Build modu (yerleştir, taşı, sat, duvar yık)", "B · Build mode (place, move, sell, knock down walls)" },
            new[] { "build.waiting", "Host yerleştiriyor…", "Host is arranging…" },
            new[] { "build.ghost.hint", "E · Koy    R · Döndür    Esc · Vazgeç", "E · Place    R · Rotate    Esc · Cancel" },
            new[] { "build.section.rooms", "Tadilat", "Renovation" },
            new[] { "build.section.inventory", "Yerleşmemiş eşyalar", "Unplaced items" },
            new[] { "build.section.placed", "Yerleşenler", "Placed" },
            new[] { "build.empty", "Yok", "None" },
            new[] { "build.count", "×{0}", "×{0}" },
            new[] { "build.place", "Yerleştir", "Place" },
            new[] { "build.move", "Taşı", "Move" },
            new[] { "build.sell", "Sat (+{0} ₺)", "Sell (+₺{0})" },
            new[] { "build.item.stool", "Bar taburesi", "Bar stool" },
            new[] { "build.room.casino_back", "Gazinonun arka bölümü (duvarı yık)", "Casino back section (knock down wall)" },
            new[] { "build.room.laundromat_left", "Çamaşırhanenin sol bölümü (duvarı yık)", "Laundromat left section (knock down wall)" },
            new[] { "build.room.casino_ext", "Gazino genişletme (duvarı yık)", "Casino extension (knock down wall)" },
            new[] { "upgrades.status.room_required", "Önce gazinonun arka bölümü açılmalı (build modu, B).", "Open the casino back section first (build mode, B)." },
            new[] { "build.room.open", "Duvarı yık ({0} ₺)", "Knock down (₺{0})" },
            new[] { "build.room.locked", "{0}. gün sonu açılır", "Unlocks at end of day {0}" },
            new[] { "build.room.done", "Açıldı", "Opened" },
            new[] { "build.room.warning", "Kalıcı · inşaat gürültüsü şüphe getirir", "Permanent · construction noise raises suspicion" },
            new[] { "build.status.ok", "Tamam.", "Done." },
            new[] { "build.status.closed", "Build modu kapalı.", "Build mode is closed." },
            new[] { "build.status.unknownitem", "Bu eşya tanınmıyor.", "Unknown item." },
            new[] { "build.status.notininventory", "Yerleşecek eşya kalmadı.", "No item left to place." },
            new[] { "build.status.unknownplacement", "Eşya bulunamadı.", "Item not found." },
            new[] { "build.status.outofarea", "Buraya konmaz: gazinonun dışında.", "Can't place: outside the casino." },
            new[] { "build.status.keepclear", "Buraya konmaz: yol ya da kapı önü.", "Can't place: path or doorway." },
            new[] { "build.status.occupied", "Buraya konmaz: başka eşya var.", "Can't place: another item is there." },
            new[] { "build.status.obstructed", "Buraya konmaz: bir şeye çarpıyor.", "Can't place: something is in the way." },
            new[] { "build.room.status.ok", "Duvar yıkıldı, oda açıldı.", "Wall knocked down, room opened." },
            new[] { "build.room.status.closed", "Build modu kapalı.", "Build mode is closed." },
            new[] { "build.room.status.unknownroom", "Oda tanınmıyor.", "Unknown room." },
            new[] { "build.room.status.alreadyopen", "Bu oda zaten açık.", "This room is already open." },
            new[] { "build.room.status.locked", "Henüz açılmadı.", "Not unlocked yet." },
            new[] { "build.room.status.previousroomfirst", "Önce önceki oda açılmalı.", "Open the previous room first." },
            new[] { "build.room.status.notenoughmoney", "Temiz para yetmiyor.", "Not enough clean money." }
        };

        /// <summary>Eşya seviyeleri (#156).</summary>
        private static readonly string[][] TierTexts =
        {
            new[] { "build.section.tiers", "Yenileme", "Refurbish" },
            new[] { "tier.level.1", "Köhne", "Shabby" },
            new[] { "tier.level.2", "Düzgün", "Decent" },
            new[] { "tier.level.3", "Cozy", "Cozy" },
            new[] { "tier.upgrade", "Yenile ({0} ₺)", "Refurbish (₺{0})" },
            new[] { "tier.max", "En iyi hali", "Fully refurbished" },
            new[] { "tier.status.ok", "Yenilendi.", "Refurbished." },
            new[] { "tier.status.closed", "Build modu kapalı.", "Build mode is closed." },
            new[] { "tier.status.unknown", "Bu eşya tanınmıyor.", "Unknown item." },
            new[] { "tier.status.maxtier", "Zaten en iyi hali.", "Already fully refurbished." },
            new[] { "tier.status.locked", "Henüz yenilenemez.", "Can't refurbish yet." },
            new[] { "tier.status.notowned", "Önce geliştirmelerden alınmalı", "Buy it from upgrades first" },
            new[] { "tier.status.notenoughmoney", "Temiz para yetmiyor.", "Not enough clean money." },
            new[] { "tier.item.machine_1", "Makine 1 (yıkama + kurutma)", "Machine 1 (washer + dryer)" },
            new[] { "tier.item.machine_2", "Makine 2 (yıkama + kurutma)", "Machine 2 (washer + dryer)" },
            new[] { "tier.item.machine_3", "Makine 3 (yıkama + kurutma)", "Machine 3 (washer + dryer)" },
            new[] { "tier.item.machine_4", "Makine 4 (yıkama + kurutma)", "Machine 4 (washer + dryer)" },
            new[] { "tier.item.machine_5", "Makine 5 (yıkama + kurutma)", "Machine 5 (washer + dryer)" },
            new[] { "tier.item.machine_6", "Makine 6 (yıkama + kurutma)", "Machine 6 (washer + dryer)" },
            new[] { "tier.item.table_1", "Gazino masası 1 (sandalyeleriyle)", "Casino table 1 (with chairs)" },
            new[] { "tier.item.table_2", "Gazino masası 2 (sandalyeleriyle)", "Casino table 2 (with chairs)" },
            new[] { "tier.item.table_3", "Gazino masası 3 (sandalyeleriyle)", "Casino table 3 (with chairs)" },
            new[] { "tier.item.counter", "Tezgah", "Counter" },
            new[] { "tier.room.laundromat.surface", "Çamaşırhane: duvar ve zemin", "Laundromat: walls and floor" },
            new[] { "tier.room.casino.surface", "Gazino: duvar ve zemin", "Casino: walls and floor" },
            new[] { "tier.room.laundromat.light", "Çamaşırhane: ışık", "Laundromat: lighting" },
            new[] { "tier.room.casino.light", "Gazino: ışık", "Casino: lighting" }
        };

        private static readonly string[][] LedgerTexts =
        {
            new[] { "category." + VenueBuild.SellCategory, "Eşya satışı", "Item sold" },
            new[] { "category." + VenueBuild.RenovationCategory, "Tadilat", "Renovation" }
        };

        [MenuItem("MrWashee/Kurulum/Build Modu")]
        public static void Run()
        {
            var config = EnsureConfig();
            EnsureRoomRequirements();
            var ghost = EnsureGhostMaterial();
            var scene = OpenVenue();
            // Sahne açılınca eski referanslar düşebilir: yeniden yükle.
            config = AssetDatabase.LoadAssetAtPath<BuildConfig>(ConfigPath);
            ghost = AssetDatabase.LoadAssetAtPath<Material>(GhostMaterialPath);

            var logic = FindOrCreate(scene, LogicName);
            logic.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            GetOrAdd<NetworkObject>(logic);
            var controller = GetOrAdd<BuildController>(logic);

            var oldScreen = logic.transform.Find(ScreenName);
            if (oldScreen != null)
            {
                Object.DestroyImmediate(oldScreen.gameObject);
            }

            var view = BuildScreen(logic.transform);
            var so = new SerializedObject(controller);
            so.FindProperty("_config").objectReferenceValue = config;
            so.FindProperty("_view").objectReferenceValue = view;
            so.FindProperty("_ghostMaterial").objectReferenceValue = ghost;
            so.FindProperty("_tierConfig").objectReferenceValue = EnsureTierConfig();
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureTexts("UI", UiTexts);
            EnsureTexts("UI", TierTexts);
            EnsureTexts("Ledger", LedgerTexts);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[BuildSetup] Tamam");
        }

        private const string Table3Upgrade = "table_3";

        public const string TierConfigPath = "Assets/_Project/Systems/Upgrades/Data/ItemTierConfig.asset";

        /// <summary>
        /// Eşya seviyeleri (#156, docs/10 "Eşya seviyeleri"): makine 250/600, masa 300/800, tezgah 200/500, oda duvar ve zemini
        /// 400/900, oda ışığı 150/400. Yalnızca asset yoksa doldurur; sonra asset'ten ayarlanır.
        /// </summary>
        public static ItemTierConfig EnsureTierConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<ItemTierConfig>(TierConfigPath);
            if (config != null)
            {
                EnsureTable3Requirement(config);
                return config;
            }

            config = ScriptableObject.CreateInstance<ItemTierConfig>();
            AssetDatabase.CreateAsset(config, TierConfigPath);
            var so = new SerializedObject(config);
            var entries = so.FindProperty("_entries");
            void Add(string id, int to2, int to3)
            {
                entries.InsertArrayElementAtIndex(entries.arraySize);
                var e = entries.GetArrayElementAtIndex(entries.arraySize - 1);
                e.FindPropertyRelative("id").stringValue = id;
                e.FindPropertyRelative("nameKey").stringValue = "tier." + id;
                e.FindPropertyRelative("priceTo2").intValue = to2;
                e.FindPropertyRelative("priceTo3").intValue = to3;
                e.FindPropertyRelative("unlockDay").intValue = 1;
            }

            Add(VenueTierState.Light("laundromat"), 150, 400);
            Add(VenueTierState.Surface("laundromat"), 400, 900);
            Add(VenueTierState.Counter, 200, 500);
            for (var k = 1; k <= 6; k++)
            {
                Add(VenueTierState.Machine(k), 250, 600);
            }

            Add(VenueTierState.Light("casino"), 150, 400);
            Add(VenueTierState.Surface("casino"), 400, 900);
            for (var k = 1; k <= 3; k++)
            {
                Add(VenueTierState.Table(k), 300, 800);
            }

            so.FindProperty("_startTier").intValue = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            EnsureTable3Requirement(config);
            return config;
        }

        /// <summary>Üçüncü masa geliştirmeyle gelir: alınmadan yenilenmesin (oyuncu görmediği masaya para vermesin).</summary>
        private static void EnsureTable3Requirement(ItemTierConfig config)
        {
            var so = new SerializedObject(config);
            var entries = so.FindProperty("_entries");
            for (var i = 0; i < entries.arraySize; i++)
            {
                var e = entries.GetArrayElementAtIndex(i);
                if (e.FindPropertyRelative("id").stringValue == VenueTierState.Table(3))
                {
                    e.FindPropertyRelative("requiresUpgrade").stringValue = Table3Upgrade;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        private static BuildConfig EnsureConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<BuildConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<BuildConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            var stool = AssetDatabase.LoadAssetAtPath<Material>(StoolMaterialPath);
            if (stool == null)
            {
                stool = new Material(LitShader()) { color = new Color(0.55f, 0.36f, 0.22f) };
                AssetDatabase.CreateAsset(stool, StoolMaterialPath);
            }

            var so = new SerializedObject(config);
            EnsureRoom(so.FindProperty("_rooms"), 0, VenueRooms.CasinoBack, 600, 2);
            EnsureRoom(so.FindProperty("_rooms"), 1, VenueRooms.LaundromatLeft, 900, 4);
            so.FindProperty("_layout").objectReferenceValue = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(LayoutConfigPath);
            var items = so.FindProperty("_items");
            for (var i = 0; i < items.arraySize; i++)
            {
                var material = items.GetArrayElementAtIndex(i).FindPropertyRelative("material");
                if (material.objectReferenceValue == null)
                {
                    material.objectReferenceValue = stool;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
            return config;
        }

        /// <summary>
        /// Küçük başlangıç (#155): oda listede <paramref name="place"/>. sırada durur (sırayla açılır, docs/26 §1). Varsa dokunmaz;
        /// fiyat ve gün sonradan asset'ten ayarlanır.
        /// </summary>
        private static void EnsureRoom(SerializedProperty rooms, int place, string id, int price, int unlockDay)
        {
            for (var i = 0; i < rooms.arraySize; i++)
            {
                if (rooms.GetArrayElementAtIndex(i).FindPropertyRelative("id").stringValue == id)
                {
                    return;
                }
            }

            rooms.InsertArrayElementAtIndex(place);
            var entry = rooms.GetArrayElementAtIndex(place);
            entry.FindPropertyRelative("id").stringValue = id;
            entry.FindPropertyRelative("price").intValue = price;
            entry.FindPropertyRelative("unlockDay").intValue = unlockDay;
        }

        /// <summary>3. masa ve CCTV gazinonun arka bölümünde durur: o oda açılmadan satın alınamaz (#155).</summary>
        private static void EnsureRoomRequirements()
        {
            foreach (var path in RoomBoundUpgrades)
            {
                var definition = AssetDatabase.LoadAssetAtPath<UpgradeDefinition>(path);
                if (definition == null)
                {
                    Debug.LogWarning("[BuildSetup] Geliştirme yok: " + path);
                    continue;
                }

                var so = new SerializedObject(definition);
                so.FindProperty("_requiresRoom").stringValue = VenueRooms.CasinoBack;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(definition);
            }
        }

        private static readonly string[] RoomBoundUpgrades =
        {
            "Assets/_Project/Systems/Upgrades/Data/Upgrade_Table3.asset",
            "Assets/_Project/Systems/Upgrades/Data/Upgrade_Cctv.asset"
        };

        /// <summary>URP Lit, saydam: hayaletin rengi çalışırken verilir.</summary>
        private static Material EnsureGhostMaterial()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(GhostMaterialPath);
            if (material == null)
            {
                material = new Material(LitShader());
                AssetDatabase.CreateAsset(material, GhostMaterialPath);
            }

            material.color = new Color(0.3f, 1f, 0.45f, 0.45f);
            if (material.HasProperty("_Surface"))
            {
                material.SetFloat("_Surface", 1f);
                material.SetFloat("_Blend", 0f);
                material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                material.SetFloat("_ZWrite", 0f);
                material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                material.SetOverrideTag("RenderType", "Transparent");
                material.renderQueue = (int)RenderQueue.Transparent;
            }

            EditorUtility.SetDirty(material);
            return material;
        }

        private static Shader LitShader() => Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");

        // ---- Ekran (greybox) ----

        private static BuildModeView BuildScreen(Transform parent)
        {
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(FontGuid));
            var canvasGo = new GameObject(ScreenName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(parent, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 13;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            var hint = Text("Hint", canvasGo.transform, font, 28, TextAlignmentOptions.Bottom, new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(1200f, 90f));
            hint.gameObject.SetActive(false);

            var root = Rect("Root", canvasGo.transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var panel = Rect("Panel", root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(760f, 900f));
            panel.gameObject.AddComponent<Image>().color = new Color(0.1f, 0.08f, 0.06f, 0.94f);

            var title = Text("Title", panel, font, 38, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(30f, -24f), new Vector2(700f, 52f));
            var balance = Text("Balance", panel, font, 26, TextAlignmentOptions.TopLeft, new Vector2(0f, 1f), new Vector2(30f, -80f), new Vector2(700f, 36f));
            var rows = BuildScroll(panel, new Vector2(30f, -130f), new Vector2(700f, 610f));
            var layout = rows.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.spacing = 6f;
            layout.childControlHeight = false;
            layout.childControlWidth = true;
            layout.childForceExpandHeight = false;
            rows.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var template = BuildRow(rows, font);

            var status = Text("Status", panel, font, 26, TextAlignmentOptions.Left, new Vector2(0f, 0f), new Vector2(30f, 100f), new Vector2(700f, 44f));
            var close = Button("Close", panel, font, new Vector2(1f, 0f), new Vector2(-30f, 30f), new Vector2(200f, 58f), out var closeLabel);

            var view = canvasGo.AddComponent<BuildModeView>();
            var so = new SerializedObject(view);
            so.FindProperty("_root").objectReferenceValue = root.gameObject;
            so.FindProperty("_title").objectReferenceValue = title;
            so.FindProperty("_balance").objectReferenceValue = balance;
            so.FindProperty("_rowsParent").objectReferenceValue = rows;
            so.FindProperty("_rowTemplate").objectReferenceValue = template;
            so.FindProperty("_status").objectReferenceValue = status;
            so.FindProperty("_closeButton").objectReferenceValue = close;
            so.FindProperty("_closeLabel").objectReferenceValue = closeLabel;
            so.FindProperty("_hint").objectReferenceValue = hint;
            so.ApplyModifiedPropertiesWithoutUndo();
            root.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Kaydırılan satır listesi (yenileme satırları panele sığmaz, #156). Satırların konduğu içeriği döner.</summary>
        internal static RectTransform BuildScroll(RectTransform panel, Vector2 position, Vector2 size)
        {
            const float BarWidth = 12f;
            var scrollRect = Rect("Scroll", panel, new Vector2(0f, 1f), new Vector2(0f, 1f), position, size);
            var viewport = Rect("Viewport", scrollRect, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            viewport.gameObject.AddComponent<RectMask2D>();
            // Görünmez ama fare tekerleğini yakalar.
            viewport.gameObject.AddComponent<Image>().color = Color.clear;
            var content = Rect("Rows", viewport, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(size.x - BarWidth - 6f, size.y));

            var bar = Rect("Scrollbar", scrollRect, new Vector2(1f, 1f), new Vector2(1f, 1f), Vector2.zero, new Vector2(BarWidth, size.y));
            bar.gameObject.AddComponent<Image>().color = new Color(0.2f, 0.15f, 0.1f, 1f);
            var handle = Rect("Handle", bar, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var handleImage = handle.gameObject.AddComponent<Image>();
            handleImage.color = new Color(0.75f, 0.5f, 0.28f, 1f);
            var scrollbar = bar.gameObject.AddComponent<Scrollbar>();
            scrollbar.handleRect = handle;
            scrollbar.targetGraphic = handleImage;
            scrollbar.direction = Scrollbar.Direction.BottomToTop;

            var scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 40f;
            scroll.verticalScrollbar = scrollbar;
            scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
            return content;
        }

        private static BuildModeRow BuildRow(Transform parent, TMP_FontAsset font)
        {
            var row = Rect("RowTemplate", parent, new Vector2(0f, 1f), new Vector2(0f, 1f), Vector2.zero, new Vector2(700f, 58f));
            row.gameObject.AddComponent<Image>().color = new Color(0.2f, 0.15f, 0.1f, 1f);
            var name = Text("Name", row, font, 26, TextAlignmentOptions.Left, new Vector2(0f, 1f), new Vector2(12f, -2f), new Vector2(314f, 32f));
            var info = Text("Info", row, font, 18, TextAlignmentOptions.Left, new Vector2(0f, 0f), new Vector2(12f, 2f), new Vector2(314f, 24f));
            // Uzun adlar ("Gazino masası 1 (sandalyeleriyle)") tek satırda kalsın, alttaki bilgiyi ezmesin.
            name.enableAutoSizing = true;
            name.fontSizeMin = 16f;
            name.fontSizeMax = 26f;
            name.textWrappingMode = TextWrappingModes.NoWrap;
            name.overflowMode = TextOverflowModes.Ellipsis;
            var first = Button("First", row, font, new Vector2(1f, 0.5f), new Vector2(-180f, 0f), new Vector2(170f, 46f), out var firstLabel);
            var second = Button("Second", row, font, new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(170f, 46f), out var secondLabel);
            var component = row.gameObject.AddComponent<BuildModeRow>();
            var so = new SerializedObject(component);
            so.FindProperty("_name").objectReferenceValue = name;
            so.FindProperty("_info").objectReferenceValue = info;
            so.FindProperty("_first").objectReferenceValue = first;
            so.FindProperty("_firstLabel").objectReferenceValue = firstLabel;
            so.FindProperty("_second").objectReferenceValue = second;
            so.FindProperty("_secondLabel").objectReferenceValue = secondLabel;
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
            text.color = new Color(1f, 0.93f, 0.82f);
            text.raycastTarget = false;
            return text;
        }

        private static Button Button(string name, Transform parent, TMP_FontAsset font, Vector2 anchor, Vector2 position, Vector2 size,
            out TextMeshProUGUI label)
        {
            var rect = Rect(name, parent, anchor, anchor, position, size);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = new Color(0.55f, 0.36f, 0.2f, 1f);
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            label = Text("Label", rect, font, 22, TextAlignmentOptions.Center, new Vector2(0.5f, 0.5f), Vector2.zero, size - new Vector2(12f, 6f));
            label.enableAutoSizing = true;
            label.fontSizeMin = 14f;
            label.fontSizeMax = 22f;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            return button;
        }

        // ---- Metinler ----

        internal static void EnsureTexts(string tableName, string[][] rows)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(tableName);
            if (collection == null)
            {
                Debug.LogError($"[BuildSetup] {tableName} tablosu yok.");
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
