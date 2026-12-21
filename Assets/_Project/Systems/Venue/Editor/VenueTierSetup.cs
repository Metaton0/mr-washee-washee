using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Eşya ve oda seviyelerinin görünüşünü kurar (docs/26 §6, #156). Cozy eşyalar (seviye 3) yerinde kalır; aynı yere köhne (1)
    /// ve düzgün (2) modeller eklenir, hepsine <see cref="TierOnly"/> takılır. Oda yüzeyi: seviye 1'de lambri ve süs yok, kir
    /// lekeleri var; seviye 2'de lambri var, süs yok. Işık: seviye 1-2'de odaya renk/pozlama hacmi. Editörde ve pişirmede her
    /// şey Cozy görünür (köhne/düzgün parçaların çizicisi kapalı, ışık probundan aydınlanır). Gazino masası ve sandalyesinin kutu
    /// parçaları (Props) yalnızca çarpışma için kalır, çizicileri kapanır; üç seviyenin de modeli var. Tekrar çalıştırılabilir;
    /// <see cref="CozyStyleSetup"/> pişirmeden önce çağırır.
    /// </summary>
    public static class VenueTierSetup
    {
        public const string TierFolder = "Assets/_Project/Systems/Venue/Art/Tiers";
        public const string GrimeTexturePath = TierFolder + "/Tier_Grime.png";
        public const string GrimeMaterialPath = TierFolder + "/Tier_Grime.mat";
        public const string TierPrefix = "Tier_";
        public const string LaundromatPrefab = "Assets/_Project/Systems/Venue/Prefabs/Laundromat.prefab";
        public const string BackRoomPrefab = "Assets/_Project/Systems/Venue/Prefabs/BackRoom.prefab";
        public const string LaundromatRoom = "laundromat";
        public const string CasinoRoom = "casino";
        public const int MachineSlots = 6;
        public const int Tables = 3;

        public static string ProfilePath(int tier) => $"{TierFolder}/Tier_Light{tier}.asset";

        /// <summary>Cozy eşya → hangi seviye grubunda, en az hangi seviyede görünür.</summary>
        private static readonly Dictionary<string, (bool light, int min)> Decor = new Dictionary<string, (bool, int)>
        {
            { "PosterSun", (false, 3) }, { "Bunting", (false, 3) }, { "HangingPlant", (false, 3) },
            { "PottedPlant", (false, 3) }, { "Clothesline", (false, 3) }, { "RetroTV", (false, 3) },
            { "ShelfBottles", (false, 3) }, { "Painting", (false, 3) }, { "PalmPlant", (false, 3) },
            { "WallClock", (false, 2) }, { "Corkboard", (false, 2) }, { "PriceBoard", (false, 2) },
            { "OpenSign", (false, 2) }, { "Doormat", (false, 2) }, { "HookRail", (false, 2) },
            { "CeilingFan", (true, 2) }, { "PendantLamp", (true, 3) }, { "WallSconce", (true, 2) }
        };

        [MenuItem("MrWashee/Kurulum/Venue Esya Seviyeleri")]
        public static void Run()
        {
            ApplyPrefabs();
            var scene = SceneManager.GetSceneByPath("Assets/_Project/Scenes/Venue.unity");
            if (!scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Venue.unity", OpenSceneMode.Additive);
            }

            ApplyScene(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[VenueTierSetup] Tamam");
        }

        /// <summary>Oda prefab'ları: makine, tezgah, süs, lambri, kir, ışık hacmi.</summary>
        public static void ApplyPrefabs()
        {
            EnsureFolder(TierFolder);
            var grime = EnsureGrimeMaterial();
            var light1 = EnsureProfile(1, -0.2f, -35f, new Color(0.9f, 1f, 0.86f));
            var light2 = EnsureProfile(2, -0.05f, -12f, new Color(1f, 0.98f, 0.95f));

            EditPrefab(LaundromatPrefab, root =>
            {
                Clear(root.transform);
                var kit = root.transform.Find("Shell/" + CozyKitSetup.RoomKitName(LaundromatRoom));
                if (kit != null)
                {
                    foreach (Transform t in kit)
                    {
                        TagKitItem(t, LaundromatRoom);
                    }
                }

                var depot = root.transform.Find("Depot/" + CozyKitSetup.RoomKitName("depot"));
                if (depot != null)
                {
                    foreach (Transform t in depot)
                    {
                        TagKitItem(t, LaundromatRoom);
                    }
                }

                TagWainscots(root.transform, LaundromatRoom);
                AddGrime(root.transform, LaundromatRoom, grime, new Rect(-6f, 0f, 12f, 10f), 11);
                AddLightVolumes(root.transform, LaundromatRoom, new Bounds(new Vector3(0f, 1.6f, 5f), new Vector3(12f, 3.2f, 10f)), light1, light2);
            });

            EditPrefab(BackRoomPrefab, root =>
            {
                Clear(root.transform);
                var kit = root.transform.Find("Shell/" + CozyKitSetup.RoomKitName(CasinoRoom));
                if (kit != null)
                {
                    foreach (Transform t in kit)
                    {
                        TagKitItem(t, CasinoRoom);
                    }
                }

                TagWainscots(root.transform, CasinoRoom);
                AddGrime(root.transform, CasinoRoom, grime, new Rect(-6f, 14f, 12f, 11f), 23);
                AddLightVolumes(root.transform, CasinoRoom, new Bounds(new Vector3(0f, 1.6f, 19.5f), new Vector3(12f, 3.2f, 11f)), light1, light2);
            });
        }

        /// <summary>Gazino masaları ve sandalyeleri (Venue sahnesi): kutu parçalar seviye 3, yanlarına köhne/düzgün modeller.</summary>
        public static void ApplyScene(Scene scene)
        {
            // Önce topla: TagProp eski Tier_ parçalarını siler, dolaşılan liste bozulmasın.
            var props = new List<(Transform t, string group, bool table)>();
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    for (var k = 1; k <= Tables; k++)
                    {
                        if (t.name == "CasinoTable_" + k)
                        {
                            props.Add((t, VenueTierState.Table(k), true));
                        }
                        else if (t.name.StartsWith("Chair_" + k + "_", StringComparison.Ordinal))
                        {
                            props.Add((t, VenueTierState.Table(k), false));
                        }
                    }
                }
            }

            foreach (var (t, group, table) in props)
            {
                TagProp(t, group, table ? "CasinoTable_Plastic" : "Chair_Folding", table ? "CasinoTable_Wood" : "Chair_Wood",
                    table ? "CasinoTable_Cozy" : "Chair_Cozy");
            }
        }

        // ---- Eşyalar ----

        private static void TagKitItem(Transform item, string room)
        {
            var model = item.name;
            if (model.StartsWith("Washer_", StringComparison.Ordinal) || model.StartsWith("Dryer_", StringComparison.Ordinal))
            {
                var slot = Mathf.RoundToInt(item.localPosition.z - 0.5f);
                if (slot < 1 || slot > MachineSlots)
                {
                    return;
                }

                var dryer = model.StartsWith("Dryer_", StringComparison.Ordinal);
                var group = VenueTierState.Machine(slot);
                Tag(item.gameObject, group, 3, 3);
                AddVariant(item, group, 1, dryer ? "Dryer_Old" : "Washer_Old");
                AddVariant(item, group, 2, dryer ? "Dryer_Plain" : "Washer_Plain");
                return;
            }

            if (model == "Counter")
            {
                Tag(item.gameObject, VenueTierState.Counter, 3, 3);
                AddVariant(item, VenueTierState.Counter, 1, "Counter_Old");
                AddVariant(item, VenueTierState.Counter, 2, "Counter_Plain");
                return;
            }

            if (Decor.TryGetValue(model, out var rule))
            {
                Tag(item.gameObject, rule.light ? VenueTierState.Light(room) : VenueTierState.Surface(room), rule.min, 3);
            }
        }

        private static void TagProp(Transform prop, string group, string tier1, string tier2, string tier3)
        {
            var intact = prop.Find("Intact");
            if (intact == null)
            {
                return;
            }

            foreach (Transform part in intact)
            {
                if (part.name.StartsWith(TierPrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                // Kutu parçaların çarpışması kalır, görünüşü seviye modellerinden gelir.
                if (part.name == "Top" || part.name == "Seat" || part.name == "Back" || part.name.StartsWith("Leg", StringComparison.Ordinal))
                {
                    var old = part.GetComponent<TierOnly>();
                    if (old != null)
                    {
                        UnityEngine.Object.DestroyImmediate(old);
                    }

                    if (part.TryGetComponent<MeshRenderer>(out var box))
                    {
                        box.enabled = false;
                    }
                }
            }

            for (var i = intact.childCount - 1; i >= 0; i--)
            {
                var child = intact.GetChild(i);
                if (child.name.StartsWith(TierPrefix, StringComparison.Ordinal))
                {
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }

            AddModel(intact, group, 1, tier1, Vector3.zero, Quaternion.identity);
            AddModel(intact, group, 2, tier2, Vector3.zero, Quaternion.identity);
            AddModel(intact, group, 3, tier3, Vector3.zero, Quaternion.identity);
        }

        private static void AddVariant(Transform cozy, string group, int tier, string model) =>
            AddModel(cozy.parent, group, tier, model, cozy.localPosition, cozy.localRotation);

        private static void AddModel(Transform parent, string group, int tier, string model, Vector3 position, Quaternion rotation)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath(model));
            if (asset == null)
            {
                Debug.LogError($"[VenueTierSetup] Model yok: {model} (Art/Kit/~Source/kit_build.py çalıştır)");
                return;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.name = TierPrefix + tier + "_" + model;
            go.transform.localPosition = position;
            go.transform.localRotation = rotation;
            // Işık probu eşyanın önünden okunur: Cozy eşyanın içine düşen prob karanlıktır (pişirmede o dolu).
            var anchor = new GameObject(TierPrefix + "ProbeAnchor").transform;
            anchor.SetParent(go.transform, false);
            anchor.localPosition = new Vector3(0f, 1.1f, 0.9f);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
                r.receiveGI = ReceiveGI.LightProbes;
                r.probeAnchor = anchor;
                r.shadowCastingMode = ShadowCastingMode.On;
            }

            Tag(go, group, tier, tier);
        }

        // ---- Oda yüzeyi ----

        private static void TagWainscots(Transform root, string room)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == CozyKitSetup.WainscotName || t.name == CozyKitSetup.RailName)
                {
                    Tag(t.gameObject, VenueTierState.Surface(room), 2, 3);
                }
            }
        }

        private static void AddGrime(Transform root, string room, Material grime, Rect floor, int seed)
        {
            var parent = NewChild(root, TierPrefix + "Grime_" + room);
            var random = new System.Random(seed);
            float Range(float a, float b) => a + (float)random.NextDouble() * (b - a);

            // Zemin lekeleri.
            for (var i = 0; i < 9; i++)
            {
                var size = Range(0.6f, 1.6f);
                Quad(parent, grime, new Vector3(Range(floor.xMin + 0.8f, floor.xMax - 0.8f), 0.004f, Range(floor.yMin + 0.8f, floor.yMax - 0.8f)),
                    Quaternion.Euler(90f, Range(0f, 360f), 0f), new Vector3(size, size * Range(0.6f, 1f), 1f));
            }

            // Duvar dibinde rutubet (sol ve sağ duvarın iç yüzü).
            for (var i = 0; i < 6; i++)
            {
                var left = i % 2 == 0;
                var x = left ? floor.xMin + 0.012f : floor.xMax - 0.012f;
                var h = Range(0.7f, 1.4f);
                Quad(parent, grime, new Vector3(x, h * 0.45f, Range(floor.yMin + 1f, floor.yMax - 1f)),
                    Quaternion.Euler(0f, left ? -90f : 90f, 0f), new Vector3(Range(0.8f, 1.8f), h, 1f));
            }

            Tag(parent.gameObject, VenueTierState.Surface(room), 1, 1);
        }

        private static void Quad(Transform parent, Material material, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Quad);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.name = "Stain";
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(position, rotation);
            go.transform.localScale = scale;
            var r = go.GetComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveGI = ReceiveGI.LightProbes;
        }

        // ---- Işık ----

        private static void AddLightVolumes(Transform root, string room, Bounds bounds, VolumeProfile tier1, VolumeProfile tier2)
        {
            LightVolume(root, room, bounds, tier1, 1);
            LightVolume(root, room, bounds, tier2, 2);
        }

        private static void LightVolume(Transform root, string room, Bounds bounds, VolumeProfile profile, int tier)
        {
            var go = NewChild(root, TierPrefix + "Light" + tier + "_" + room).gameObject;
            go.layer = 2; // Ignore Raycast: etkileşim ışınları tetikleyiciye çarpmasın.
            go.transform.localPosition = bounds.center;
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = bounds.size;
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.blendDistance = 0.6f;
            volume.priority = 5f;
            volume.sharedProfile = profile;
            Tag(go, VenueTierState.Light(room), tier, tier);
        }

        private static VolumeProfile EnsureProfile(int tier, float exposure, float saturation, Color filter)
        {
            var path = ProfilePath(tier);
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, path);
            }

            if (!profile.TryGet<ColorAdjustments>(out var color))
            {
                color = profile.Add<ColorAdjustments>(true);
                AssetDatabase.AddObjectToAsset(color, profile);
            }

            color.postExposure.Override(exposure);
            color.saturation.Override(saturation);
            color.colorFilter.Override(filter);
            EditorUtility.SetDirty(color);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        // ---- Kir dokusu ----

        private static Material EnsureGrimeMaterial()
        {
            WriteGrimeTexture();
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(GrimeTexturePath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(GrimeMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, GrimeMaterialPath);
            }

            material.SetTexture("_BaseMap", texture);
            material.SetColor("_BaseColor", new Color(0.32f, 0.26f, 0.17f, 0.75f));
            material.SetFloat("_Smoothness", 0.15f);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
            material.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Yumuşak kenarlı, lekeli alfa (tekrarlanabilir: sabit tohum).</summary>
        private static void WriteGrimeTexture()
        {
            const int size = 256;
            var random = new System.Random(156);
            var blobs = new List<Vector3>();
            for (var i = 0; i < 14; i++)
            {
                var r = (float)(0.08 + random.NextDouble() * 0.18);
                var c = (float)(0.22 + random.NextDouble() * 0.56);
                var d = (float)(0.22 + random.NextDouble() * 0.56);
                blobs.Add(new Vector3(c, d, r));
            }

            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size, v = (y + 0.5f) / size, a = 0f;
                    foreach (var b in blobs)
                    {
                        var dist = Vector2.Distance(new Vector2(u, v), new Vector2(b.x, b.y)) / b.z;
                        a = Mathf.Max(a, Mathf.Clamp01(1f - dist) * 0.8f);
                    }

                    var n = Mathf.PerlinNoise(u * 9f, v * 9f) * 0.6f + Mathf.PerlinNoise(u * 31f, v * 31f) * 0.4f;
                    var edge = Mathf.Clamp01(1f - Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f);
                    a = Mathf.Clamp01(a * (0.45f + n) * Mathf.SmoothStep(0f, 1f, edge * 1.6f));
                    var shade = (byte)(200 + n * 55);
                    pixels[y * size + x] = new Color32(shade, shade, shade, (byte)(a * 255));
                }
            }

            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.SetPixels32(pixels);
            var bytes = texture.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(texture);
            var full = System.IO.Path.GetFullPath(GrimeTexturePath);
            if (!System.IO.File.Exists(full) || !System.Linq.Enumerable.SequenceEqual(System.IO.File.ReadAllBytes(full), bytes))
            {
                System.IO.File.WriteAllBytes(full, bytes);
                AssetDatabase.ImportAsset(GrimeTexturePath);
            }

            if (AssetImporter.GetAtPath(GrimeTexturePath) is TextureImporter importer && !importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }
        }

        // ---- Yardımcılar ----

        private static void Tag(GameObject go, string group, int min, int max)
        {
            var tier = go.GetComponent<TierOnly>() ?? go.AddComponent<TierOnly>();
            tier.Configure(group, min, max);
            var visible = tier.IsVisibleAt(VenueTierState.MaxTier);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                r.enabled = visible;
            }

            foreach (var v in go.GetComponentsInChildren<Volume>(true))
            {
                v.enabled = visible;
            }

            EditorUtility.SetDirty(tier);
        }

        /// <summary>Önceki çalıştırmanın eklediklerini siler (Tier_ ile başlayan nesneler).</summary>
        private static void Clear(Transform root)
        {
            var doomed = new List<GameObject>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t != root && t.name.StartsWith(TierPrefix, StringComparison.Ordinal))
                {
                    doomed.Add(t.gameObject);
                }
            }

            foreach (var go in doomed)
            {
                if (go != null)
                {
                    UnityEngine.Object.DestroyImmediate(go);
                }
            }
        }

        private static Transform NewChild(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        private static void EditPrefab(string path, Action<GameObject> edit)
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

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                var parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path));
            }
        }
    }
}
