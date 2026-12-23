using System.Collections.Generic;
using FishNet.Object;
using MrWashee.Shared;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Mekanı Faz 2 ölçüsüne getirir (docs/26 §1-2, Öneri; #141): çamaşırhane 12 × 10, depo 12 × 4, gazino 12 × 11 m.
    /// Tekrar çalıştırılabilir. Unity açıkken <c>MrWashee/Kurulum/Venue Buyut</c>, kapalıyken
    /// <c>Unity.exe -batchmode -nographics -projectPath . -executeMethod MrWashee.Venue.Editor.VenueLayoutSetup.Run -quit</c>.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Duvar, zemin ve tavanları <see cref="VenueLayoutConfig"/> ölçüleriyle baştan kurar (Laundromat, BackRoom prefab'ları).</item>
    /// <item>Depo, Laundromat prefab'ının <c>Depot</c> çocuğudur (yeni alt sahne açmamak için: build ayarlarına dokunulmaz).</item>
    /// <item>Bir kerelik: eski düzendeki nesneleri (yer işaretleri, yer tutucular, bar, ışıklar ve Venue sahnesindeki
    /// mobilya/makine/masa) <see cref="VenueLayout.LegacyDelta"/> ile taşır. <see cref="VenueLayoutConfig.LegacyMigrated"/> işaretlenir.</item>
    /// <item>Venue sahnesine dönen dolabı (<c>Depot_Cabinet</c>, ağ nesnesi) ve perde boğukluğunu (<c>Audio_CurtainMuffle</c>) koyar;
    /// müşteri NavMesh sınırını büyütür.</item>
    /// </list>
    /// </remarks>
    public static class VenueLayoutSetup
    {
        public const string ConfigPath = "Assets/_Project/Systems/Venue/Data/VenueLayoutConfig.asset";
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string LaundromatPath = "Assets/_Project/Systems/Venue/Prefabs/Laundromat.prefab";
        public const string BackRoomPath = "Assets/_Project/Systems/Venue/Prefabs/BackRoom.prefab";
        public const string BarPath = "Assets/_Project/Systems/Venue/Prefabs/Bar.prefab";
        public const string LightsPath = "Assets/_Project/Systems/Venue/Prefabs/VenueLights.prefab";
        public const string MuffleAudioPath = "Assets/_Project/Audio/Prefabs/Audio_CurtainMuffle.prefab";
        public const string CabinetName = "Depot_Cabinet";
        public const string MuffleName = "Audio_CurtainMuffle";
        public const string DepotName = "Depot";

        /// <summary>Köşeli ara duvarın enine ve boyuna parçası (duvarın adına eklenir).</summary>
        public const string AcrossSuffix = "_Across";
        public const string AlongSuffix = "_Along";

        private const string Materials = "Assets/_Project/Systems/Venue/Materials/";

        /// <summary>Kabuktaki mobilya: yeniden kurulmaz, yalnızca taşınır.</summary>
        private static readonly HashSet<string> Furniture = new HashSet<string> { "Counter", "Counter_Top", "Bench" };

        /// <summary>Metinler: anahtar, Türkçe, İngilizce (UI tablosu).</summary>
        public static readonly string[][] Texts =
        {
            new[] { "venue.cabinet.open", "Dolabı çevir", "Turn the cabinet" },
            new[] { "venue.cabinet.close", "Dolabı kapat", "Close the cabinet" }
        };

        /// <summary>
        /// Yalnızca gazino kabuğunu (yıkılabilir duvar + genişletme odası, #143) ve müşteri NavMesh sınırını yeniler; diğer
        /// prefab'lara ve sahne nesnelerine dokunmaz. Mekan zaten büyütülmüşse (<see cref="Run"/>) bunu kullan.
        /// </summary>
        [MenuItem("MrWashee/Kurulum/Venue Genisletme Odasi")]
        public static void RunExtension()
        {
            var config = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(ConfigPath);
            if (config == null || !config.LegacyMigrated)
            {
                Debug.LogError("[VenueLayoutSetup] Önce MrWashee/Kurulum/Venue Buyut çalışmalı.");
                return;
            }

            var layout = config.CreateLayout();
            EditPrefab(BackRoomPath, root =>
            {
                var shell = Child(root.transform, "Shell");
                Clear(shell);
                BuildCasino(shell, layout, config);
            });

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            WidenNavigation(scene, layout, AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(ConfigPath));
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[VenueLayoutSetup] Genişletme odası tamam.");
        }

        /// <summary>Tavan genişliği: iki yan duvarın üstünü de örter (köşeden ışık sızmasın).</summary>
        public static float CeilingWidth(float halfWidth, float wallThickness) => 2f * halfWidth + 2f * wallThickness;

        /// <summary>
        /// Var olan prefab'larda yalnızca tavanları duvarları örtecek kadar genişletir (#145). Tam kurulumu (<see cref="Run"/>)
        /// yeniden çalıştırmadan; başka nesneye dokunmaz.
        /// </summary>
        [MenuItem("MrWashee/Kurulum/Venue Tavan Kenarlari")]
        public static void RunCeilingSeal()
        {
            var config = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(ConfigPath);
            if (config == null)
            {
                Debug.LogError("[VenueLayoutSetup] VenueLayoutConfig yok.");
                return;
            }

            var width = CeilingWidth(config.CreateLayout().HalfWidth, config.WallThickness);
            foreach (var path in new[] { LaundromatPath, BackRoomPath })
            {
                EditPrefab(path, root =>
                {
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name == "Ceiling" && t.parent != null && t.parent.name == "Shell")
                        {
                            var scale = t.localScale;
                            t.localScale = new Vector3(width, scale.y, scale.z);
                        }
                    }
                });
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[VenueLayoutSetup] Tavan kenarları tamam.");
        }

        [MenuItem("MrWashee/Kurulum/Venue Buyut")]
        public static void Run()
        {
            var config = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<VenueLayoutConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
                AssetDatabase.SaveAssets();
            }

            var layout = config.CreateLayout();
            var migrate = !config.LegacyMigrated;

            EditPrefab(LaundromatPath, root =>
            {
                if (migrate)
                {
                    MigrateChildren(root.transform.Find(VenueAnchors.Root), layout);
                    MigrateChildren(root.transform.Find("Placeholders"), layout);
                }

                var shell = Child(root.transform, "Shell");
                ClearExcept(shell, Furniture);
                if (migrate)
                {
                    MigrateChildren(shell, layout);
                }

                BuildLaundromat(shell, layout, config);
                var depot = Child(root.transform, DepotName);
                Clear(depot);
                BuildDepot(depot, layout, config);
            });

            EditPrefab(BackRoomPath, root =>
            {
                if (migrate)
                {
                    MigrateChildren(root.transform.Find(VenueAnchors.Root), layout);
                    MigrateChildren(root.transform.Find("Placeholders"), layout);
                }

                var shell = Child(root.transform, "Shell");
                Clear(shell);
                BuildCasino(shell, layout, config);
            });

            if (migrate)
            {
                EditPrefab(BarPath, root =>
                {
                    MigrateChildren(root.transform.Find("Shell"), layout);
                    MigrateChildren(root.transform.Find(VenueAnchors.Root), layout);
                });
            }

            EditPrefab(LightsPath, root =>
            {
                if (migrate)
                {
                    MigrateChildren(root.transform, layout);
                }

                EnsureDepotLight(root.transform, layout, config);
            });

            var scene = OpenVenue();
            if (migrate)
            {
                foreach (var go in scene.GetRootGameObjects())
                {
                    Migrate(go.transform, layout);
                }
            }

            BuildCabinet(scene, layout, AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(ConfigPath));
            EnsureMuffle(scene);
            WidenNavigation(scene, layout, AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(ConfigPath));
            EnsureTexts();

            // Sahne açılışı kullanılmayan asset'leri boşaltır: ayarı yeniden yükle.
            config = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(ConfigPath);
            config.LegacyMigrated = true;
            EditorUtility.SetDirty(config);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[VenueLayoutSetup] Tamam: {layout.HalfWidth * 2f} m genişlik; çamaşırhane 0-{layout.DepotStartZ}, depo -{layout.CasinoStartZ}, gazino -{layout.CasinoEndZ} (taşıma: {(migrate ? "yapıldı" : "önceden yapılmış")}).");
        }

        // ---- Taşıma ----

        /// <summary>
        /// Kapsayıcıları (konumu sıfır, dönmesiz, ölçek 1, çocuklu) açar; diğer her nesneyi kendi dünya konumuna göre bir bütün
        /// olarak kaydırır. Ekran arayüzü (RectTransform) taşınmaz.
        /// </summary>
        private static void Migrate(Transform t, VenueLayout layout)
        {
            if (t is RectTransform)
            {
                return;
            }

            if (IsContainer(t))
            {
                MigrateChildren(t, layout);
                return;
            }

            var delta = layout.LegacyDelta(t.position);
            if (delta != Vector3.zero)
            {
                Undo.RecordObject(t, "Venue migrate");
                t.position += delta;
            }
        }

        private static void MigrateChildren(Transform parent, VenueLayout layout)
        {
            if (parent == null)
            {
                return;
            }

            var children = new List<Transform>();
            foreach (Transform child in parent)
            {
                children.Add(child);
            }

            foreach (var child in children)
            {
                Migrate(child, layout);
            }
        }

        private static bool IsContainer(Transform t) =>
            t.childCount > 0 && t.localPosition == Vector3.zero && t.localRotation == Quaternion.identity && t.localScale == Vector3.one;

        // ---- Kabuk ----

        private static void BuildLaundromat(Transform shell, VenueLayout l, VenueLayoutConfig c)
        {
            var w = l.HalfWidth;
            var d = l.LaundromatDepth;
            var h = c.CeilingHeight;
            var t = c.WallThickness;
            var floor = Mat("Greybox_Floor");
            var wall = Mat("Greybox_Wall");

            Box(shell, "Floor", new Vector3(0f, -0.05f, d / 2f), new Vector3(2f * w, 0.1f, d), floor);
            // Tavan duvarların üstünü de örter: kenar kenara değerse güneşin gölgesi köşeden sızar (#145, docs/12 bilinen sorun 6).
            Box(shell, "Ceiling", new Vector3(0f, h + 0.05f, d / 2f), new Vector3(CeilingWidth(w, t), 0.1f, d), Mat("Greybox_Ceiling"));
            Box(shell, "Street", new Vector3(0f, -0.05f, -3.5f), new Vector3(2f * w + 6f, 0.1f, 7f), Mat("Greybox_Street"));
            Box(shell, "Wall_Left", new Vector3(-w - t / 2f, h / 2f, d / 2f), new Vector3(t, h, d + 2f * t), wall);
            Box(shell, "Wall_Right", new Vector3(w + t / 2f, h / 2f, d / 2f), new Vector3(t, h, d + 2f * t), wall);

            // Ön duvar: ortada giriş kapısı, iki yanda vitrin camı (boşluk).
            var window = w / 2f + 0.35f;
            Wall(shell, "Wall_Front", -t / 2f, -w - t, w + t, h, t, wall,
                new Opening(-window, 2f, 0.5f, 2f), new Opening(0f, 1.4f, 0f, c.DoorHeight), new Opening(window, 2f, 0.5f, 2f));
            Wall(shell, "Wall_Back", d + t / 2f, -w - t, w + t, h, t, wall, new Opening(l.PassageX, c.DepotDoorWidth, 0f, c.DoorHeight));
            BuildLaundromatLeft(shell, c);
        }

        /// <summary>
        /// Küçük başlangıç (#155, docs/26 §1): çamaşırhanenin arka-sol bölümünü (bekleme köşesi) L biçimli ara duvarla kapatır.
        /// Tezgahın arkası ve iki ucundan geçiş açık kalır. Tekrar çalıştırılabilir: yalnızca kendi iki nesnesini yeniden kurar.
        /// </summary>
        public static Transform BuildLaundromatLeft(Transform shell, VenueLayoutConfig c)
        {
            var l = c.CreateLayout();
            var area = c.LaundromatLeftArea();
            return BuildCornerWall(shell, VenueRooms.LaundromatLeft, c, -l.HalfWidth, area.xMax + c.WallThickness,
                c.LaundromatLeftWallX(), c.LaundromatLeftWallZ(), l.LaundromatDepth);
        }

        /// <summary>
        /// Köşeli ara duvar: enine parça <paramref name="x0"/>-<paramref name="x1"/> arasında, boyuna parça <paramref name="alongX"/>'te arka
        /// duvara kadar. Köşe enine parçanındır; boyuna parça onun arkasından başlar (üst üste binen yüzler titremesin). Duvar
        /// <see cref="VenueRooms.WallObjectName"/>, oda kökü <see cref="VenueRooms.RoomObjectName"/> (boş, kapalı); ikisini de build modu
        /// (Upgrades) oda açılınca çevirir.
        /// </summary>
        private static Transform BuildCornerWall(Transform shell, string room, VenueLayoutConfig c, float x0, float x1, float alongX,
            float acrossZ, float endZ)
        {
            var name = VenueRooms.WallObjectName(room);
            var old = shell.Find(name);
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            var parent = new GameObject(name).transform;
            parent.SetParent(shell, false);
            var h = c.CeilingHeight;
            var t = c.WallThickness;
            var from = acrossZ + t / 2f;
            Box(parent, name + AcrossSuffix, new Vector3((x0 + x1) / 2f, h / 2f, acrossZ), new Vector3(x1 - x0, h, t), Mat("Greybox_Wall"));
            Box(parent, name + AlongSuffix, new Vector3(alongX, h / 2f, (from + endZ) / 2f), new Vector3(t, h, endZ - from), Mat("Greybox_Wall"));
            Child(shell.parent, VenueRooms.RoomObjectName(room)).gameObject.SetActive(false);
            return parent;
        }

        private static void BuildDepot(Transform depot, VenueLayout l, VenueLayoutConfig c)
        {
            var w = l.HalfWidth;
            var z0 = l.DepotStartZ;
            var z1 = l.CasinoStartZ;
            var h = c.CeilingHeight;
            var t = c.WallThickness;
            var wall = Mat("Greybox_Wall");
            var shell = Child(depot, "Shell");
            var mid = (z0 + z1) / 2f;
            var depth = z1 - z0;

            Box(shell, "Floor", new Vector3(0f, -0.05f, mid), new Vector3(2f * w, 0.1f, depth), Mat("Greybox_Floor"));
            Box(shell, "Ceiling", new Vector3(0f, h + 0.05f, mid), new Vector3(CeilingWidth(w, t), 0.1f, depth), Mat("Greybox_Ceiling"));
            Box(shell, "Wall_Left", new Vector3(-w - t / 2f, h / 2f, mid), new Vector3(t, h, depth), wall);
            Box(shell, "Wall_Right", new Vector3(w + t / 2f, h / 2f, mid), new Vector3(t, h, depth), wall);
            Wall(shell, "Wall_Back", z1 + t / 2f, -w - t, w + t, h, t, wall, new Opening(l.PassageX, c.CabinetWidth, 0f, c.DoorHeight));

            // Raflar (deterjan, torbalar) ve kargo paketleri: greybox, sol duvar boyunca ve dolabın yanında.
            var props = Child(depot, "Props");
            var wood = Mat("Greybox_Wood");
            var shelfDepth = 0.5f;
            Box(props, "Shelf_1", new Vector3(-w + shelfDepth / 2f, 1f, z0 + 1.2f), new Vector3(shelfDepth, 2f, 1.8f), wood);
            Box(props, "Shelf_2", new Vector3(-w + shelfDepth / 2f, 1f, z1 - 1.2f), new Vector3(shelfDepth, 2f, 1.8f), wood);
            Box(props, "Shelf_3", new Vector3(-1.5f, 1f, z1 - shelfDepth / 2f), new Vector3(2.4f, 2f, shelfDepth), wood);
            Box(props, "LaundryBags", new Vector3(w - 0.6f, 0.35f, z0 + 0.8f), new Vector3(0.9f, 0.7f, 0.9f), Mat("Greybox_Curtain"));
            Box(props, "Parcel_1", new Vector3(-2.6f, 0.25f, mid), new Vector3(0.6f, 0.5f, 0.5f), Mat("Greybox_Counter"));
            Box(props, "Parcel_2", new Vector3(-2.6f, 0.7f, mid), new Vector3(0.45f, 0.4f, 0.4f), Mat("Greybox_Counter"));
        }

        private static void BuildCasino(Transform shell, VenueLayout l, VenueLayoutConfig c)
        {
            var w = l.HalfWidth;
            var z0 = l.CasinoStartZ;
            var z1 = l.CasinoEndZ;
            var h = c.CeilingHeight;
            var t = c.WallThickness;
            var wall = Mat("Greybox_Wall");
            var mid = (z0 + z1) / 2f;
            var depth = z1 - z0;

            Box(shell, "Floor", new Vector3(0f, -0.05f, mid), new Vector3(2f * w, 0.1f, depth), Mat("Greybox_FloorWood"));
            Box(shell, "Ceiling", new Vector3(0f, h + 0.05f, mid), new Vector3(CeilingWidth(w, t), 0.1f, depth), Mat("Greybox_Ceiling"));
            Box(shell, "Wall_Left", new Vector3(-w - t / 2f, h / 2f, mid), new Vector3(t, h, depth), wall);
            Box(shell, "Wall_Back", new Vector3(0f, h / 2f, z1 + t / 2f), new Vector3(2f * w + 2f * t, h, t), wall);

            // Sağ duvar üç parça: ortası yıkılabilir (gazino genişletme, #143). Uçlar yazar kasaya ve CCTV masasına yaslı kalır.
            var room = VenueRooms.CasinoExtension;
            c.BreakableRange(out var b0, out var b1);
            var x = w + t / 2f;
            Box(shell, "Wall_Right_Front", new Vector3(x, h / 2f, (z0 + b0) / 2f), new Vector3(t, h, b0 - z0), wall);
            Box(shell, VenueRooms.WallObjectName(room), new Vector3(x, h / 2f, (b0 + b1) / 2f), new Vector3(t, h, b1 - b0), Mat("Greybox_Counter"));
            Box(shell, "Wall_Right_Back", new Vector3(x, h / 2f, (b1 + z1) / 2f), new Vector3(t, h, z1 - b1), wall);

            // Yıkınca açılan oda: kapalı durur; Upgrades (build modu) etkinleştirir.
            var ext = Child(shell.parent, VenueRooms.RoomObjectName(room));
            Clear(ext);
            var ew = c.ExtensionWidth;
            var cx = w + t + ew / 2f;
            // Zemin ve tavan gazinonun bittiği x = w'den başlar: duvar yıkılınca arada boşluk kalmaz.
            var fx = w + (t + ew) / 2f;
            Box(ext, "Floor", new Vector3(fx, -0.05f, mid), new Vector3(ew + t, 0.1f, depth), Mat("Greybox_FloorWood"));
            Box(ext, "Ceiling", new Vector3(fx, h + 0.05f, mid), new Vector3(ew + t, 0.1f, depth), Mat("Greybox_Ceiling"));
            Box(ext, "Wall_Right", new Vector3(w + t + ew + t / 2f, h / 2f, mid), new Vector3(t, h, depth + 2f * t), wall);
            Box(ext, "Wall_Front", new Vector3(cx, h / 2f, z0 - t / 2f), new Vector3(ew + t, h, t), wall);
            Box(ext, "Wall_Back", new Vector3(cx, h / 2f, z1 + t / 2f), new Vector3(ew + t, h, t), wall);
            var lamp = new GameObject("Light_Extension", typeof(Light)).GetComponent<Light>();
            lamp.transform.SetParent(ext, false);
            lamp.transform.position = new Vector3(cx, h - 0.2f, mid);
            lamp.type = LightType.Point;
            lamp.range = 9f;
            lamp.intensity = 2.5f;
            lamp.color = new Color(1f, 0.82f, 0.6f);
            ext.gameObject.SetActive(false);

            BuildCasinoBack(shell, c);
        }

        /// <summary>
        /// Küçük başlangıç (#155, docs/26 §1): gazinonun arka-sağ bölümünü L biçimli ara duvarla kapatır. Tekrar çalıştırılabilir:
        /// yalnızca kendi iki nesnesini yeniden kurar.
        /// </summary>
        private static void BuildCasinoBack(Transform shell, VenueLayoutConfig c)
        {
            var l = c.CreateLayout();
            var x = c.CasinoBackWallX();
            BuildCornerWall(shell, VenueRooms.CasinoBack, c, x - c.WallThickness / 2f, l.HalfWidth, x, c.CasinoBackWallZ(), l.CasinoEndZ);
        }

        private static void EnsureDepotLight(Transform lights, VenueLayout l, VenueLayoutConfig c)
        {
            var existing = lights.Find("Light_Depot");
            if (existing != null)
            {
                Object.DestroyImmediate(existing.gameObject);
            }

            var source = lights.Find("Light_Laundromat_Back");
            var light = source != null
                ? Object.Instantiate(source.gameObject, lights)
                : new GameObject("Light_Depot", typeof(Light));
            light.name = "Light_Depot";
            light.transform.SetParent(lights, false);
            light.transform.position = new Vector3(0f, c.CeilingHeight - 0.2f, (l.DepotStartZ + l.CasinoStartZ) / 2f);
            var lamp = light.GetComponent<Light>();
            lamp.intensity *= 0.6f;
            lamp.color = new Color(1f, 0.86f, 0.66f);
        }

        // ---- Dolap ----

        private static void BuildCabinet(Scene scene, VenueLayout l, VenueLayoutConfig c)
        {
            DestroyRoots(scene, CabinetName);
            var hinge = new Vector3(l.PassageX - c.CabinetWidth / 2f, 0f, l.CasinoStartZ);
            var root = new GameObject(CabinetName);
            SceneManager.MoveGameObjectToScene(root, scene);
            root.transform.position = hinge;
            root.AddComponent<NetworkObject>();
            var cabinet = root.AddComponent<SecretCabinet>();

            var leaf = new GameObject("Leaf").transform;
            leaf.SetParent(root.transform, false);
            var wood = Mat("Greybox_Wood");
            var panelDepth = c.WallThickness + 0.1f;
            BoxLocal(leaf, "Panel", new Vector3(c.CabinetWidth / 2f, c.DoorHeight / 2f, 0f), new Vector3(c.CabinetWidth - 0.02f, c.DoorHeight, panelDepth), wood);

            // Depo yüzü: raf görünümü (raflar ve kutular), dolap olduğu anlaşılmasın.
            var counter = Mat("Greybox_Counter");
            for (var i = 0; i < 4; i++)
            {
                var y = 0.35f + i * 0.55f;
                BoxLocal(leaf, "ShelfBoard_" + (i + 1), new Vector3(c.CabinetWidth / 2f, y, -panelDepth / 2f - 0.12f), new Vector3(c.CabinetWidth - 0.1f, 0.04f, 0.24f), wood);
                BoxLocal(leaf, "Box_" + (i + 1), new Vector3(c.CabinetWidth / 2f + (i % 2 == 0 ? -0.35f : 0.3f), y + 0.15f, -panelDepth / 2f - 0.12f),
                    new Vector3(0.35f, 0.26f, 0.2f), counter);
            }

            var so = new SerializedObject(cabinet);
            so.FindProperty("_config").objectReferenceValue = c;
            so.FindProperty("_leaf").objectReferenceValue = leaf;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void EnsureMuffle(Scene scene)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == MuffleName)
                {
                    return;
                }
            }

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MuffleAudioPath);
            if (prefab == null)
            {
                Debug.LogWarning($"[VenueLayoutSetup] {MuffleAudioPath} yok; perde boğukluğu kurulmadı.");
                return;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = MuffleName;
        }

        /// <summary>Müşteri NavMesh'i (Customers, <c>CustomerDirector._navigationBounds</c>) yeni mekanı kapsasın.</summary>
        private static void WidenNavigation(Scene scene, VenueLayout l, VenueLayoutConfig c)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    if (behaviour == null || behaviour.GetType().Name != "CustomerDirector")
                    {
                        continue;
                    }

                    var so = new SerializedObject(behaviour);
                    var bounds = so.FindProperty("_navigationBounds");
                    if (bounds == null)
                    {
                        continue;
                    }

                    var old = bounds.boundsValue;
                    var minZ = Mathf.Min(old.min.z, -8f);
                    var maxZ = l.CasinoEndZ + 2f;
                    // Gazino genişletme odası (#143) da kapsansın: sağ duvar + oda + 1 m pay, x'te simetrik.
                    var reach = l.HalfWidth + c.WallThickness + c.ExtensionWidth + 1f;
                    var sizeX = Mathf.Max(old.size.x, l.HalfWidth * 2f + 8f, reach * 2f);
                    bounds.boundsValue = new Bounds(new Vector3(old.center.x, old.center.y, (minZ + maxZ) / 2f), new Vector3(sizeX, old.size.y, maxZ - minZ));
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }

        private static void EnsureTexts()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(LocTables.UI);
            if (collection == null)
            {
                Debug.LogError("[VenueLayoutSetup] UI tablosu yok.");
                return;
            }

            foreach (var row in Texts)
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

        // ---- Yardımcılar ----

        private readonly struct Opening
        {
            public readonly float Center;
            public readonly float Width;
            public readonly float Bottom;
            public readonly float Top;

            public Opening(float center, float width, float bottom, float top)
            {
                Center = center;
                Width = width;
                Bottom = bottom;
                Top = top;
            }
        }

        /// <summary>X boyunca uzanan, boşluklu duvar: boşluklar arası tam boy dilimler, her boşluğun altı (eşik) ve üstü (lento).</summary>
        private static void Wall(Transform parent, string name, float z, float x0, float x1, float h, float t, Material material, params Opening[] openings)
        {
            var group = Child(parent, name);
            var cursor = x0;
            var index = 0;
            foreach (var o in openings)
            {
                var left = o.Center - o.Width / 2f;
                var right = o.Center + o.Width / 2f;
                if (left > cursor)
                {
                    Box(group, "Pier_" + ++index, new Vector3((cursor + left) / 2f, h / 2f, z), new Vector3(left - cursor, h, t), material);
                }

                if (o.Bottom > 0f)
                {
                    Box(group, "Sill_" + index, new Vector3(o.Center, o.Bottom / 2f, z), new Vector3(o.Width, o.Bottom, t), material);
                }

                if (o.Top < h)
                {
                    Box(group, "Header_" + index, new Vector3(o.Center, (o.Top + h) / 2f, z), new Vector3(o.Width, h - o.Top, t), material);
                }

                cursor = right;
            }

            if (x1 > cursor)
            {
                Box(group, "Pier_" + ++index, new Vector3((cursor + x1) / 2f, h / 2f, z), new Vector3(x1 - cursor, h, t), material);
            }
        }

        private static GameObject Box(Transform parent, string name, Vector3 worldCenter, Vector3 size, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.position = worldCenter;
            go.transform.localScale = size;
            if (material != null)
            {
                go.GetComponent<MeshRenderer>().sharedMaterial = material;
            }

            return go;
        }

        private static GameObject BoxLocal(Transform parent, string name, Vector3 localCenter, Vector3 size, Material material)
        {
            var go = Box(parent, name, Vector3.zero, size, material);
            go.transform.localPosition = localCenter;
            return go;
        }

        private static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>(Materials + name + ".mat");

        private static Transform Child(Transform parent, string name)
        {
            var found = parent.Find(name);
            if (found != null)
            {
                return found;
            }

            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            return go;
        }

        private static void Clear(Transform parent) => ClearExcept(parent, null);

        private static void ClearExcept(Transform parent, HashSet<string> keep)
        {
            for (var i = parent.childCount - 1; i >= 0; i--)
            {
                var child = parent.GetChild(i);
                if (keep == null || !keep.Contains(child.name))
                {
                    Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        private static void EditPrefab(string path, System.Action<GameObject> edit)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void DestroyRoots(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    Object.DestroyImmediate(root);
                }
            }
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
