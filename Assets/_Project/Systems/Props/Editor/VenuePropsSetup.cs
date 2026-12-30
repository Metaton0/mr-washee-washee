using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace MrWashee.Props.Editor
{
    /// <summary>
    /// Kırılabilir eşyaları gerçek ölçüde mekana yerleştirir (docs/17 "Kurulum scriptleri"). Tekrar çalıştırılabilir:
    /// her çalışmada <c>VenueProps</c> silinip yeniden kurulur. Unity açıkken <c>MrWashee/Kurulum/Props (mekan eşyaları)</c>,
    /// kapalıyken <c>Unity.exe -batchmode -nographics -projectPath . -executeMethod MrWashee.Props.Editor.VenuePropsSetup.Run -quit</c>.
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Gazino: her <c>TableSlot_N</c>'e kırılabilir <c>CasinoTable</c> (NavMesh engeli) ve koltuk yerlerine
    /// (<c>CustomerFlowConfig._seatOffsets</c>) masaya dönük <c>Chair</c>. Masanın üstünde süs: koltuk başına bir fiş
    /// yığını (<c>Decor/ChipStack.prefab</c>, Ø 4 cm), ortada bir deste (<c>Decor/CardDeck.prefab</c>, 6,4 × 8,9 cm); yoksa üretilir; masa kırılınca onlar da kaybolur. Eski kutu masalar
    /// (<c>BackRoom.prefab</c> <c>Table_N</c>) kapatılır.</item>
    /// <item>Bar: rafın önüne ince bir raf tahtası ve üstüne 6 kırılabilir <c>Bottle</c>.</item>
    /// <item>Çamaşırhane: ön duvarların ortasına 2 × 1,5 m kırılabilir <c>ShopWindow</c>; <c>Laundromat.prefab</c>'taki
    /// düz ön duvarlar pencere boşluklu dört parçaya bölünür.</item>
    /// </list>
    /// Yerler <c>Venue</c> alt sahnelerinin prefab'larından okunur (prefab'lar orijinde). Ağ nesneleri <c>Venue.unity</c>'de
    /// durur (makineler gibi).
    /// </remarks>
    public static class VenuePropsSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string RootName = "VenueProps";

        private const string PropsDir = "Assets/_Project/Systems/Props/Prefabs/";
        private const string VenueDir = "Assets/_Project/Systems/Venue/Prefabs/";
        private const string CustomerFlowConfigPath = "Assets/_Project/Systems/Customers/Data/CustomerFlowConfig.asset";
        private const string WallMaterialPath = "Assets/_Project/Systems/Venue/Materials/Greybox_Wall.mat";
        private const string WoodMaterialPath = "Assets/_Project/Systems/Venue/Materials/Greybox_Wood.mat";

        // Gerçek ölçüler (m). Yalnızca yerleşim; oyun sayısı değil.
        private const float TableTopY = 0.78f;
        private const float ChipDiameter = 0.04f;
        private const float ChipStackHeight = 0.03f;
        private static readonly Vector3 DeckSize = new Vector3(0.064f, 0.02f, 0.089f);
        private const int BottleCount = 6;
        private static readonly Vector3 LedgeSize = new Vector3(2.6f, 0.04f, 0.25f);
        private const float LedgeHeight = 1.35f;
        private static readonly Vector2 WindowSize = new Vector2(2f, 1.5f);
        private const float WindowSill = 0.5f;

        public const string ChipStackPath = PropsDir + "Decor/ChipStack.prefab";
        public const string CardDeckPath = PropsDir + "Decor/CardDeck.prefab";

        /// <summary>Sandalye prefab'ına oturanın altına çekilme davranışını ekler (#159).</summary>
        [MenuItem("MrWashee/Kurulum/Sandalye")]
        public static void SetupChair()
        {
            const string path = PropsDir + "Chair.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.GetComponent<Chair>() == null)
                {
                    root.AddComponent<Chair>();
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Kırılma hesabını (<see cref="PropsController"/>) mekana koyar; yoksa kırılan eşya ne tamir olur ne para keser.</summary>
        public const string ControllerName = "PropsController";

        [MenuItem("MrWashee/Kurulum/Props (kırılma hesabı)")]
        public static void SetupController()
        {
            var scene = OpenVenue();
            if (!EnsureController(scene))
            {
                Debug.Log("[VenuePropsSetup] Kırılma hesabı zaten mekanda.");
                return;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[VenuePropsSetup] Kırılma hesabı eklendi ({ScenePath}).");
        }

        private static bool EnsureController(Scene scene)
        {
            foreach (var sceneRoot in scene.GetRootGameObjects())
            {
                if (sceneRoot.GetComponentInChildren<PropsController>(true) != null)
                {
                    return false;
                }
            }

            var holder = new GameObject(ControllerName, typeof(PropsController));
            SceneManager.MoveGameObjectToScene(holder, scene);
            return true;
        }

        [MenuItem("MrWashee/Kurulum/Props (mekan eşyaları)")]
        public static void Run()
        {
            SetupChair();
            var chips = EnsureChipStack();
            var deck = EnsureCardDeck();
            var table = Load(PropsDir + "CasinoTable.prefab");
            var chair = Load(PropsDir + "Chair.prefab");
            var bottle = Load(PropsDir + "Bottle.prefab");
            var window = Load(PropsDir + "ShopWindow.prefab");
            if (table == null || chair == null || bottle == null || window == null)
            {
                Debug.LogError("[VenuePropsSetup] Props prefab'ları eksik.");
                return;
            }

            var scene = OpenVenue();
            var old = FindRoot(scene, RootName);
            if (old != null)
            {
                Object.DestroyImmediate(old);
            }

            var root = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(root, scene);

            var tables = PlaceTables(root.transform, table, chair, chips, deck);
            var bottles = PlaceBottles(root.transform, bottle);
            var windows = PlaceWindows(root.transform, window);
            EnsureController(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log($"[VenuePropsSetup] Tamam: {tables} masa ({tables * SeatOffsets().Count} sandalye), {bottles} şişe, {windows} vitrin ({ScenePath}).");
        }

        private static int PlaceTables(Transform root, GameObject table, GameObject chair, GameObject chips, GameObject deck)
        {
            var count = 0;
            var seats = SeatOffsets();
            var backRoom = PrefabUtility.LoadPrefabContents(VenueDir + "BackRoom.prefab");
            try
            {
                for (var i = 1; i <= 3; i++)
                {
                    var slot = FindChild(backRoom.transform, "TableSlot_" + i);
                    if (slot == null)
                    {
                        continue;
                    }

                    var placeholder = FindChild(backRoom.transform, "Table_" + i);
                    if (placeholder != null)
                    {
                        placeholder.gameObject.SetActive(false);
                    }

                    var center = slot.position;
                    var instance = Instantiate(table, root, "CasinoTable_" + i, center, slot.rotation);
                    var obstacle = instance.AddComponent<NavMeshObstacle>();
                    obstacle.shape = NavMeshObstacleShape.Box;
                    obstacle.center = new Vector3(0f, 0.4f, 0f);
                    obstacle.size = new Vector3(1.6f, 0.8f, 0.9f);
                    obstacle.carving = true;
                    var decor = FindChild(instance.transform, "Intact") ?? instance.transform;

                    for (var s = 0; s < seats.Count; s++)
                    {
                        var seat = center + slot.rotation * seats[s];
                        var look = center - seat;
                        look.y = 0f;
                        Instantiate(chair, root, $"Chair_{i}_{s + 1}", seat,
                            look.sqrMagnitude > 0.0001f ? Quaternion.LookRotation(look) : Quaternion.identity);

                        // Koltuğun önünde, masanın kenarına yakın bir fiş yığını.
                        var toSeat = seats[s];
                        toSeat.y = 0f;
                        var chipLocal = new Vector3(Mathf.Clamp(toSeat.x, -0.6f, 0.6f), TableTopY,
                            Mathf.Clamp(toSeat.z, -0.3f, 0.3f));
                        PlaceLocal(chips, decor, $"Chips_{s + 1}", chipLocal);
                    }

                    PlaceLocal(deck, decor, "Deck", new Vector3(0f, TableTopY, 0f));
                    count++;
                }

                PrefabUtility.SaveAsPrefabAsset(backRoom, VenueDir + "BackRoom.prefab");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(backRoom);
            }

            return count;
        }

        private static int PlaceBottles(Transform root, GameObject bottle)
        {
            var bar = AssetDatabase.LoadAssetAtPath<GameObject>(VenueDir + "Bar.prefab");
            var shelf = bar != null ? FindChild(bar.transform, "Bar_Shelf") : null;
            if (shelf == null)
            {
                Debug.LogWarning("[VenuePropsSetup] Bar_Shelf yok; şişe konmadı.");
                return 0;
            }

            // Rafın bara bakan yüzünün önünde ince tahta.
            var front = shelf.position - Vector3.forward * (shelf.lossyScale.z * 0.5f + LedgeSize.z * 0.5f);
            var ledgePos = new Vector3(front.x, LedgeHeight, front.z);
            var ledge = GameObject.CreatePrimitive(PrimitiveType.Cube);
            ledge.name = "Bar_Ledge";
            ledge.transform.SetParent(root, false);
            ledge.transform.position = ledgePos;
            ledge.transform.localScale = LedgeSize;
            ledge.isStatic = true;
            SetMaterial(ledge, WoodMaterialPath);

            for (var b = 0; b < BottleCount; b++)
            {
                var x = ledgePos.x - LedgeSize.x * 0.42f + LedgeSize.x * 0.84f * b / (BottleCount - 1);
                Instantiate(bottle, root, "Bottle_" + (b + 1), new Vector3(x, LedgeHeight + LedgeSize.y * 0.5f, ledgePos.z),
                    Quaternion.identity);
            }

            return BottleCount;
        }

        private static int PlaceWindows(Transform root, GameObject window)
        {
            var count = 0;
            var laundromat = PrefabUtility.LoadPrefabContents(VenueDir + "Laundromat.prefab");
            try
            {
                foreach (var side in new[] { "Wall_Front_Left", "Wall_Front_Right" })
                {
                    var wall = FindChild(laundromat.transform, side);
                    if (wall == null)
                    {
                        continue;
                    }

                    var parent = wall.parent;
                    var pieces = side + "_Pieces";
                    var existing = parent.Find(pieces);
                    if (existing != null)
                    {
                        Object.DestroyImmediate(existing.gameObject);
                    }

                    var c = wall.localPosition;
                    var size = wall.localScale;
                    var group = new GameObject(pieces).transform;
                    group.SetParent(parent, false);
                    var halfW = WindowSize.x * 0.5f;
                    var top = WindowSill + WindowSize.y;
                    var wallBottom = c.y - size.y * 0.5f;
                    var wallTop = c.y + size.y * 0.5f;
                    var left = c.x - size.x * 0.5f;
                    var right = c.x + size.x * 0.5f;
                    // Sol, sağ, alt (pencere altı), üst (pencere üstü).
                    WallPiece(group, "Left", left, c.x - halfW, wallBottom, wallTop, c.z, size.z);
                    WallPiece(group, "Right", c.x + halfW, right, wallBottom, wallTop, c.z, size.z);
                    WallPiece(group, "Sill", c.x - halfW, c.x + halfW, wallBottom, WindowSill, c.z, size.z);
                    WallPiece(group, "Header", c.x - halfW, c.x + halfW, top, wallTop, c.z, size.z);
                    wall.gameObject.SetActive(false);

                    var world = laundromat.transform.TransformPoint(new Vector3(c.x, 0f, c.z));
                    Instantiate(window, root, "ShopWindow_" + (side.EndsWith("Left") ? "Left" : "Right"), world, Quaternion.identity);
                    count++;
                }

                PrefabUtility.SaveAsPrefabAsset(laundromat, VenueDir + "Laundromat.prefab");
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(laundromat);
            }

            return count;
        }

        private static void WallPiece(Transform group, string name, float x0, float x1, float y0, float y1, float z, float depth)
        {
            if (x1 - x0 < 0.01f || y1 - y0 < 0.01f)
            {
                return;
            }

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(group, false);
            go.transform.localPosition = new Vector3((x0 + x1) * 0.5f, (y0 + y1) * 0.5f, z);
            go.transform.localScale = new Vector3(x1 - x0, y1 - y0, depth);
            go.isStatic = true;
            SetMaterial(go, WallMaterialPath);
        }

        private static IReadOnlyList<Vector3> SeatOffsets()
        {
            var list = new List<Vector3>();
            var config = AssetDatabase.LoadAssetAtPath<ScriptableObject>(CustomerFlowConfigPath);
            var offsets = config != null ? new SerializedObject(config).FindProperty("_seatOffsets") : null;
            if (offsets != null)
            {
                for (var i = 0; i < offsets.arraySize; i++)
                {
                    list.Add(offsets.GetArrayElementAtIndex(i).vector3Value);
                }
            }

            return list;
        }

        private static Color ChipColor(int index)
        {
            var colors = new[]
            {
                new Color(0.15f, 0.45f, 0.25f), new Color(0.8f, 0.15f, 0.15f), new Color(0.15f, 0.3f, 0.75f),
                new Color(0.1f, 0.1f, 0.1f),
            };
            return colors[index % colors.Length];
        }

        /// <summary>Fiş yığını prefab'ı: Ø 4 cm, 3 cm; üç renk katman. Pivot tabanda. Yoksa üretilir.</summary>
        private static GameObject EnsureChipStack()
        {
            var existing = Load(ChipStackPath);
            if (existing != null)
            {
                return existing;
            }

            var root = new GameObject("ChipStack");
            var layer = ChipStackHeight / 3f;
            for (var i = 0; i < 3; i++)
            {
                Decor(root.transform, "Layer_" + (i + 1), PrimitiveType.Cylinder, new Vector3(0f, layer * (i + 0.5f), 0f),
                    new Vector3(ChipDiameter, layer * 0.5f, ChipDiameter), ChipColor(i));
            }

            return SavePrefab(root, ChipStackPath);
        }

        /// <summary>Deste prefab'ı: 6,4 × 2 × 8,9 cm. Pivot tabanda. Yoksa üretilir.</summary>
        private static GameObject EnsureCardDeck()
        {
            var existing = Load(CardDeckPath);
            if (existing != null)
            {
                return existing;
            }

            var root = new GameObject("CardDeck");
            Decor(root.transform, "Body", PrimitiveType.Cube, new Vector3(0f, DeckSize.y * 0.5f, 0f), DeckSize,
                new Color(0.6f, 0.1f, 0.12f));
            return SavePrefab(root, CardDeckPath);
        }

        private static GameObject SavePrefab(GameObject root, string path)
        {
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void PlaceLocal(GameObject prefab, Transform parent, string name, Vector3 localPosition)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = Quaternion.identity;
        }

        private static void Decor(Transform parent, string name, PrimitiveType type, Vector3 localPosition, Vector3 scale, Color color)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localScale = scale;
            var renderer = go.GetComponent<Renderer>();
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var material = DecorMaterial(color, shader);
            renderer.sharedMaterial = material;
        }

        private static Material DecorMaterial(Color color, Shader shader)
        {
            var path = $"Assets/_Project/Systems/Props/Data/Decor_{ColorUtility.ToHtmlStringRGB(color)}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                return material;
            }

            material = new Material(shader) { color = color };
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void SetMaterial(GameObject go, string path)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null)
            {
                go.GetComponent<Renderer>().sharedMaterial = material;
            }
        }

        private static GameObject Instantiate(GameObject prefab, Transform parent, string name, Vector3 position, Quaternion rotation)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            instance.name = name;
            instance.transform.SetPositionAndRotation(position, rotation);
            return instance;
        }

        private static GameObject Load(string path) => AssetDatabase.LoadAssetAtPath<GameObject>(path);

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

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (var go in scene.GetRootGameObjects())
            {
                if (go.name == name)
                {
                    return go;
                }
            }

            return null;
        }

        private static Transform FindChild(Transform parent, string name)
        {
            foreach (var t in parent.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }

            return null;
        }
    }
}
