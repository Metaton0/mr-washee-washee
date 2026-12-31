using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Cozy dekor kurulumu (#145, öneri). Onaylanan stil denemesinin eşyalarını (Blender seti, <c>Art/Kit/Models</c>) gerçek
    /// mekana koyar; duvar, zemin, tavana kodla üretilen dokuları ve lambriyi ekler; yerini alan greybox parçaların yalnızca
    /// görüntüsünü kapatır (collider ve oyun mantığı aynı kalır). <see cref="CozyStyleSetup"/> pişirmeden önce bunu çağırır;
    /// tek başına: menü <c>MrWashee/Kurulum/Cozy Dekor (pisirmeden)</c>. Tekrar çalıştırmak güvenli.
    /// </summary>
    public static class CozyKitSetup
    {
        public const string ConfigPath = "Assets/_Project/Systems/Venue/Data/CozyKitConfig.asset";
        public const string CurtainConfigPath = "Assets/_Project/Systems/Venue/Data/CurtainConfig.asset";
        public const string KitFolder = "Assets/_Project/Systems/Venue/Art/Kit";
        public const string ModelFolder = KitFolder + "/Models";
        public const string MaterialFolder = KitFolder + "/Materials";
        public const string TextureFolder = KitFolder + "/Textures";
        public const string MeshFolder = KitFolder + "/Meshes";
        public const string MaterialSpecPath = KitFolder + "/kit_materials.json";
        public const string KitRootName = "CozyKit";
        public const string WainscotName = "Cozy_Wainscot";
        /// <summary>Başka odaya ait duvarın bu odaya bakan kaplaması (duvar kağıdı).</summary>
        public const string FacingName = "Cozy_Facing";
        public const string SunCapName = "Cozy_SunCap";
        public const string RailName = "Cozy_Rail";
        public const string GeneratedMeshPrefix = "KitBox_";

        /// <summary>Lambri için JSON'da olmayan Kit malzemeleri (yalnızca doku ile).</summary>
        private static readonly string[] ExtraKitMaterials = { "Kit_WallTile", "Kit_Wainscot" };

        public static string RoomPrefabPath(KitRoom room) => $"Assets/_Project/Systems/Venue/Prefabs/{room}.prefab";

        public static string ModelPath(string model) => $"{ModelFolder}/{model}.fbx";

        [MenuItem("MrWashee/Kurulum/Cozy Dekor (pisirmeden)")]
        public static void Run()
        {
            var palette = new Dictionary<string, Material>();
            var style = AssetDatabase.LoadAssetAtPath<CozyStyleConfig>(CozyStyleSetup.ConfigPath);
            if (style != null)
            {
                foreach (var entry in style.Palette)
                {
                    var m = AssetDatabase.LoadAssetAtPath<Material>(CozyStyleSetup.MaterialPath(entry.Name));
                    if (m != null)
                    {
                        palette[entry.Name] = m;
                    }
                }
            }

            Apply(palette);
            AssetDatabase.SaveAssets();
            Debug.Log("[CozyKitSetup] Tamam");
        }

        /// <param name="palette">Cozy palet malzemeleri (ad → malzeme), <see cref="CozyStyleSetup"/> üretir.</param>
        public static void Apply(Dictionary<string, Material> palette)
        {
            var config = LoadOrCreateConfig();
            EnsureFolder(MaterialFolder);
            EnsureFolder(TextureFolder);
            EnsureFolder(MeshFolder);

            var kit = EnsureKitMaterials(config);
            var textured = ApplySurfaces(config, palette, kit);
            CozyPhotoDetail.ClearCache();
            // Duvar kaplamaları palet malzemesini de (ör. CasinoWall) kullanabilir.
            var surfaces = new Dictionary<string, Material>(kit);
            foreach (var entry in palette)
            {
                surfaces.TryAdd(entry.Key, entry.Value);
            }

            ConfigureModels(kit);

            foreach (KitRoom room in Enum.GetValues(typeof(KitRoom)))
            {
                var path = RoomPrefabPath(room);
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    continue;
                }

                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    BuildRoom(root, room, config, textured, surfaces);
                    if (room == KitRoom.Laundromat)
                    {
                        AddSunCap(root.transform);
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
        }

        public static CozyKitConfig LoadConfig() => AssetDatabase.LoadAssetAtPath<CozyKitConfig>(ConfigPath);

        /// <summary>Modelin ışığını (<see cref="CozyKitConfig.ModelLights"/>) çocuğu olarak ekler.</summary>
        public static void AddLights(GameObject go, string model, CozyKitConfig config, LightmapBakeType bakeType)
        {
            foreach (var spec in config.ModelLights)
            {
                if (spec.Model != model)
                {
                    continue;
                }

                var child = new GameObject("Light_" + model);
                child.transform.SetParent(go.transform, false);
                child.transform.localPosition = spec.Offset;
                var light = child.AddComponent<Light>();
                light.type = spec.SpotAngle > 0f ? LightType.Spot : LightType.Point;
                if (spec.SpotAngle > 0f)
                {
                    child.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    light.spotAngle = spec.SpotAngle;
                    light.innerSpotAngle = spec.SpotAngle * 0.4f;
                }

                light.color = spec.Color;
                light.intensity = spec.Intensity;
                light.range = spec.Range;
                light.shadows = spec.Shadows ? LightShadows.Soft : LightShadows.None;
                light.lightmapBakeType = bakeType;
            }
        }

        /// <summary>
        /// Çamaşırhanenin ön duvarı ile tavanı yalnızca kenarda buluşuyor; güneş aradan sızıp duvara çizgi çekiyordu.
        /// Yalnızca gölge veren iki görünmez kutu ek yerini kapatır.
        /// </summary>
        private static void AddSunCap(Transform root)
        {
            var old = root.Find(SunCapName);
            if (old != null)
            {
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            var wall = root.Find("Shell/Wall_Left");
            var ceiling = root.Find("Shell/Ceiling");
            if (wall == null || ceiling == null)
            {
                Debug.LogWarning("[CozyKitSetup] Güneş kapağı: duvar ya da tavan yok");
                return;
            }

            var c = BoxBounds(ceiling);
            var front = BoxBounds(wall).min.z;
            var cap = new GameObject(SunCapName).transform;
            cap.SetParent(root, false);
            // Duvarın üst ucunun içi + tavanın üstü.
            CapBox(cap, new Vector3(c.min.x, c.min.y - 0.1f, front), new Vector3(c.max.x, c.max.y, c.min.z - 0.005f));
            CapBox(cap, new Vector3(c.min.x, c.min.y + 0.02f, front), new Vector3(c.max.x, c.max.y + 0.1f, c.min.z + 0.4f));
        }

        private static void CapBox(Transform parent, Vector3 min, Vector3 max)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Cap";
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (min + max) * 0.5f;
            go.transform.localScale = max - min;
            var r = go.GetComponent<MeshRenderer>();
            r.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI);
            r.receiveGI = ReceiveGI.LightProbes;
        }

        private static CozyKitConfig LoadOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<CozyKitConfig>(ConfigPath);
            if (config == null)
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CozyKitConfig>(), ConfigPath);
                AssetDatabase.SaveAssets();
                config = AssetDatabase.LoadAssetAtPath<CozyKitConfig>(ConfigPath);
            }

            return config;
        }

        // ---- Malzemeler ----

        [Serializable]
        private sealed class SpecFile
        {
            public MaterialSpec[] materials = Array.Empty<MaterialSpec>();
        }

        [Serializable]
        public sealed class MaterialSpec
        {
            public string name;
            public float[] color;
            public float[] color2;
            public float smoothness;
            public float metallic;
            public string kind;
            public float scale;
            public float emission;

            // Yalnızca ek listelerde (street_materials.json): dokunun kapladığı metre ve PolyHaven~ fotoğrafı.
            public float meters = 1f;
            public string photo;
            public int photoRepeat = 1;
            public float photoStrength;
            public float photoRelief;

            public Color Color => ToColor(color);
            public Color Color2 => ToColor(color2);

            private static Color ToColor(float[] c) => c != null && c.Length >= 3 ? new Color(c[0], c[1], c[2]) : Color.white;
        }

        /// <summary>Blender setinin yazdığı malzeme listesi (kit_materials.json).</summary>
        public static MaterialSpec[] LoadSpecs()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(MaterialSpecPath);
            return asset == null ? Array.Empty<MaterialSpec>() : JsonUtility.FromJson<SpecFile>(asset.text).materials;
        }

        public static string KitMaterialPath(string name) => $"{MaterialFolder}/{name}.mat";

        /// <summary>
        /// Yeni eklenen modellerin malzemesini üretir ve modellere bağlar. Var olan malzemelere (dokuları <see cref="Apply"/>
        /// verir) dokunmaz; ışık pişirmeden tek eşya eklemek için.
        /// </summary>
        /// <param name="prefix">Doluysa yalnızca adı böyle başlayan modeller (yeni malzeme öbür modellerin .meta'sına yazılmasın).</param>
        public static Dictionary<string, Material> PrepareModels(string prefix = null)
        {
            var kit = EnsureKitMaterials(LoadOrCreateConfig(), true);
            ConfigureModels(kit, prefix);
            return kit;
        }

        /// <summary>Adı böyle başlayan modeller lightmap almaz (sokak: #191); ikinci UV üretilmez.</summary>
        private const string NoLightmapPrefix = "Str_";

        /// <summary>
        /// Başka bir sistemin kendi malzeme listesini (aynı JSON biçimi) üretir ve yalnızca adı <paramref name="prefix"/> ile
        /// başlayan modellere bağlar. Kit malzemeleri de dönen kümededir; onlara dokunulmaz.
        /// </summary>
        public static Dictionary<string, Material> PrepareExtraModels(string specPath, string prefix)
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(specPath);
            if (asset == null)
            {
                throw new InvalidOperationException("Malzeme listesi yok: " + specPath);
            }

            EnsureFolder(MaterialFolder);
            EnsureFolder(TextureFolder);
            var config = LoadOrCreateConfig();
            var kit = EnsureKitMaterials(config, true);
            foreach (var spec in JsonUtility.FromJson<SpecFile>(asset.text).materials)
            {
                kit[spec.name] = EnsureExtraMaterial(spec, config);
            }

            CozyPhotoDetail.ClearCache();
            ConfigureModels(kit, prefix);
            return kit;
        }

        private static Material EnsureExtraMaterial(MaterialSpec spec, CozyKitConfig config)
        {
            var path = KitMaterialPath(spec.name);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }

            m.SetColor("_BaseColor", spec.Color);
            m.SetFloat("_Smoothness", spec.smoothness);
            m.SetFloat("_Metallic", spec.metallic);
            m.SetTexture("_BaseMap", null);
            ClearDetailMaps(m);
            SetTransparent(m, spec.kind == "glass");
            SetEmission(m, spec.kind == "emit" ? spec.Color * spec.emission : Color.black);
            m.enableInstancing = true;
            var pattern = PatternOf(spec.kind);
            if (pattern != KitPattern.Flat)
            {
                var count = Mathf.Clamp(Mathf.RoundToInt(spec.scale), 1, 64);
                var detail = string.IsNullOrEmpty(spec.photo)
                    ? default
                    : new CozyKitConfig.PhotoDetail(spec.photo, spec.photoRepeat, spec.photoStrength, spec.photoRelief);
                m.SetTexture("_BaseMap", EnsureTexture(spec.name, pattern, spec.Color, spec.Color2, count, config, detail));
                m.SetColor("_BaseColor", Color.white);
                m.SetTextureScale("_BaseMap", Vector2.one * (config.ModelUvMeters / Mathf.Max(0.1f, spec.meters)));
                if (pattern != KitPattern.Stripes)
                {
                    ApplyDetailMaps(m, spec.name, pattern, count, config, detail);
                }
            }

            EditorUtility.SetDirty(m);
            return m;
        }

        private static Dictionary<string, Material> EnsureKitMaterials(CozyKitConfig config, bool onlyMissing = false)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var result = new Dictionary<string, Material>();
            var specs = new List<MaterialSpec>(LoadSpecs());
            foreach (var extra in ExtraKitMaterials)
            {
                specs.Add(new MaterialSpec { name = extra, color = new[] { 1f, 1f, 1f }, smoothness = 0.35f, kind = "flat", scale = 1f });
            }

            foreach (var spec in specs)
            {
                var path = KitMaterialPath(spec.name);
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (m != null && onlyMissing)
                {
                    result[spec.name] = m;
                    continue;
                }

                if (m == null)
                {
                    m = new Material(shader);
                    AssetDatabase.CreateAsset(m, path);
                }

                m.shader = shader;
                m.SetColor("_BaseColor", spec.Color);
                m.SetFloat("_Smoothness", spec.smoothness);
                m.SetFloat("_Metallic", spec.metallic);
                m.SetTexture("_BaseMap", null);
                ClearDetailMaps(m);
                SetTransparent(m, spec.kind == "glass");
                SetEmission(m, spec.kind == "emit" ? spec.Color * spec.emission : Color.black);

                var pattern = PatternOf(spec.kind);
                if (pattern != KitPattern.Flat)
                {
                    var count = Mathf.Clamp(Mathf.RoundToInt(spec.scale), 1, 64);
                    var detail = pattern == KitPattern.Wood ? config.KitWood : default;
                    var tex = EnsureTexture(spec.name, pattern, spec.Color, spec.Color2, count, config, detail);
                    m.SetTexture("_BaseMap", tex);
                    m.SetColor("_BaseColor", Color.white);
                    // FBX'te 1 UV birimi ModelUvMeters metre; doku 1 metreyi kaplar.
                    m.SetTextureScale("_BaseMap", Vector2.one * config.ModelUvMeters);
                    if (pattern != KitPattern.Stripes)
                    {
                        ApplyDetailMaps(m, spec.name, pattern, count, config, detail);
                    }
                }

                EditorUtility.SetDirty(m);
                result[spec.name] = m;
            }

            return result;
        }

        public static KitPattern PatternOf(string kind) => kind switch
        {
            "wood" => KitPattern.Wood,
            "fabric" => KitPattern.Fabric,
            "stripes" => KitPattern.Stripes,
            "noise" => KitPattern.Noise,
            "checker" => KitPattern.Checker,
            "tiles" => KitPattern.Tiles,
            "plaster" => KitPattern.Plaster,
            _ => KitPattern.Flat
        };

        private static void SetTransparent(Material m, bool on)
        {
            m.SetFloat("_Surface", on ? 1f : 0f);
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", on ? (float)BlendMode.SrcAlpha : (float)BlendMode.One);
            m.SetFloat("_DstBlend", on ? (float)BlendMode.OneMinusSrcAlpha : (float)BlendMode.Zero);
            m.SetFloat("_ZWrite", on ? 0f : 1f);
            m.renderQueue = on ? (int)RenderQueue.Transparent : -1;
            m.SetOverrideTag("RenderType", on ? "Transparent" : "Opaque");
            if (on)
            {
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                var c = m.GetColor("_BaseColor");
                c.a = 0.35f;
                m.SetColor("_BaseColor", c);
            }
            else
            {
                m.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            }
        }

        private static void SetEmission(Material m, Color emission)
        {
            var on = emission.maxColorComponent > 0f;
            m.SetColor("_EmissionColor", emission);
            if (on)
            {
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            }
            else
            {
                m.DisableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            }
        }

        /// <summary>Yüzey dokuları; dönen küme dünya-uzayı UV'li mesh isteyen (palet) malzemeler.</summary>
        private static HashSet<Material> ApplySurfaces(CozyKitConfig config, Dictionary<string, Material> palette,
            Dictionary<string, Material> kit)
        {
            var worldUv = new HashSet<Material>();
            foreach (var s in config.Surfaces)
            {
                Material m;
                if (palette.TryGetValue(s.Material, out m))
                {
                    worldUv.Add(m);
                }
                else if (!kit.TryGetValue(s.Material, out m))
                {
                    Debug.LogWarning($"[CozyKitSetup] Malzeme yok: {s.Material}");
                    continue;
                }

                var tex = EnsureTexture(s.Material, s.Pattern, s.ColorA, s.ColorB, s.Count, config, s.Detail);
                m.SetTexture("_BaseMap", tex);
                m.SetColor("_BaseColor", Color.white);
                // Dünya-uzayı UV: 1 birim = 1 metre; doku s.Meters metreyi kaplar.
                m.SetTextureScale("_BaseMap", Vector2.one / s.Meters);
                ApplyDetailMaps(m, s.Material, s.Pattern, s.Count, config, s.Detail);
                EditorUtility.SetDirty(m);
            }

            return worldUv;
        }

        public static string TexturePath(string name) => $"{TextureFolder}/{name}.png";

        private static int SizeOf(CozyKitConfig config, CozyPhotoDetail.Maps photo) =>
            photo != null ? config.PhotoTextureSize : config.TextureSize;

        private static Texture2D EnsureTexture(string name, KitPattern pattern, Color a, Color b, int count, CozyKitConfig config,
            CozyKitConfig.PhotoDetail detail)
        {
            var stamp = Stamp(pattern, count, config, detail) + $"|{a}|{b}";
            if (TryReuse(TexturePath(name), stamp, out var ready))
            {
                return ready;
            }

            var photo = CozyPhotoDetail.Load(detail.Photo);
            var size = SizeOf(config, photo);
            var pixels = CozyTextures.Generate(pattern, a, b, count, size);
            photo?.ApplyColor(pixels, size, detail);
            return WriteTexture(TexturePath(name), pixels, size, TextureImporterType.Default, true, stamp);
        }

        /// <summary>Doku üreten kod değişince artır: eski dokular yeniden üretilir.</summary>
        private const int TextureVersion = 1;

        /// <summary>Dokuyu belirleyen her şey; aynıysa yeniden üretilmez (hepsini üretmek dakikalar sürüyor).</summary>
        private static string Stamp(KitPattern pattern, int count, CozyKitConfig config, CozyKitConfig.PhotoDetail d) =>
            FormattableString.Invariant(
                $"v{TextureVersion}|{pattern}|{count}|{config.TextureSize}|{config.PhotoTextureSize}|{d.Photo}|{d.Repeat}|{d.Strength}|{d.Relief}|{d.Rotate}");

        private static bool TryReuse(string path, string stamp, out Texture2D texture)
        {
            texture = null;
            if (AssetImporter.GetAtPath(path) is TextureImporter importer && importer.userData == stamp)
            {
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }

            return texture != null;
        }

        public static string NormalPath(string name) => $"{TextureFolder}/{name}_N.png";

        public static string MaskPath(string name) => $"{TextureFolder}/{name}_M.png";

        /// <summary>Desenden normal ve parlaklık haritası üretip malzemeye bağlar (kabartma, derzlerde mat).</summary>
        private static void ApplyDetailMaps(Material m, string name, KitPattern pattern, int count, CozyKitConfig config,
            CozyKitConfig.PhotoDetail detail)
        {
            var stamp = Stamp(pattern, count, config, detail) +
                FormattableString.Invariant($"|{config.NormalStrength}|{config.GroutSmoothness}");
            if (!TryReuse(NormalPath(name), stamp, out var n) || !TryReuse(MaskPath(name), stamp, out var g))
            {
                var photo = CozyPhotoDetail.Load(detail.Photo);
                var size = SizeOf(config, photo);
                CozyTextures.GenerateMaps(pattern, count, size, config.NormalStrength, config.GroutSmoothness, out var normal, out var mask);
                photo?.ApplyMaps(normal, mask, size, detail);
                n = WriteTexture(NormalPath(name), normal, size, TextureImporterType.NormalMap, false, stamp);
                g = WriteTexture(MaskPath(name), mask, size, TextureImporterType.Default, false, stamp);
            }

            m.SetTexture("_BumpMap", n);
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", g);
            m.SetFloat("_SmoothnessTextureChannel", 0f);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.DisableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
        }

        private static void ClearDetailMaps(Material m)
        {
            m.SetTexture("_BumpMap", null);
            m.DisableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", null);
            m.DisableKeyword("_METALLICSPECGLOSSMAP");
        }

        private static Texture2D WriteTexture(string path, Color32[] pixels, int size, TextureImporterType type, bool srgb,
            string stamp)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            var bytes = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            if (!File.Exists(path) || !SameBytes(path, bytes))
            {
                File.WriteAllBytes(path, bytes);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            }

            if (AssetImporter.GetAtPath(path) is TextureImporter importer &&
                (importer.wrapMode != TextureWrapMode.Repeat || importer.maxTextureSize != size || importer.anisoLevel != 4 ||
                 importer.textureType != type || importer.sRGBTexture != srgb || importer.userData != stamp))
            {
                importer.userData = stamp;
                importer.textureType = type;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.mipmapEnabled = true;
                importer.sRGBTexture = srgb;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;
                importer.anisoLevel = 4;
                importer.filterMode = FilterMode.Trilinear;
                importer.maxTextureSize = size;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static bool SameBytes(string path, byte[] bytes)
        {
            var old = File.ReadAllBytes(path);
            if (old.Length != bytes.Length)
            {
                return false;
            }

            for (var i = 0; i < old.Length; i++)
            {
                if (old[i] != bytes[i])
                {
                    return false;
                }
            }

            return true;
        }

        private static void ConfigureModels(Dictionary<string, Material> kit, string prefix = null)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is ModelImporter importer) ||
                    (prefix != null && !System.IO.Path.GetFileName(path).StartsWith(prefix, System.StringComparison.Ordinal)))
                {
                    continue;
                }

                var lightmapped = !Path.GetFileName(path).StartsWith(NoLightmapPrefix, StringComparison.Ordinal);
                var changed = importer.animationType != ModelImporterAnimationType.None || importer.importAnimation ||
                              importer.importCameras || importer.importLights || importer.generateSecondaryUV != lightmapped;
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.generateSecondaryUV = lightmapped;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
                var map = importer.GetExternalObjectMap();
                foreach (var pair in kit)
                {
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), pair.Key);
                    if (!map.TryGetValue(id, out var current) || current != pair.Value)
                    {
                        importer.AddRemap(id, pair.Value);
                        changed = true;
                    }
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                }
            }
        }

        // ---- Oda prefab'ı ----

        private static void BuildRoom(GameObject root, KitRoom room, CozyKitConfig config, HashSet<Material> worldUv,
            Dictionary<string, Material> kit)
        {
            var old = root.transform.Find(KitRootName);
            if (old != null)
            {
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t != root.transform && (t.name == WainscotName || t.name == RailName ||
                                                         t.name.StartsWith(KitRootName + "_", StringComparison.Ordinal)))
                {
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
                }
            }

            foreach (var hidden in config.HiddenParts)
            {
                if (hidden.Room != room)
                {
                    continue;
                }

                var part = root.transform.Find(hidden.Path);
                if (part != null && part.TryGetComponent<MeshRenderer>(out var r))
                {
                    r.enabled = false;
                }
                else
                {
                    Debug.LogWarning($"[CozyKitSetup] Gizlenecek parça yok: {room}/{hidden.Path}");
                }
            }

            var rootInverse = root.transform.worldToLocalMatrix;
            var meshIndex = 0;
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (!renderer.TryGetComponent<MeshFilter>(out var filter))
                {
                    continue;
                }

                // Boş mesh: üretilmiş kutusu silinmiş bir küp (birim küp olarak yeniden kurulur).
                var mesh = filter.sharedMesh;
                var isBox = mesh == null || mesh.name == "Cube" ||
                            mesh.name.StartsWith(GeneratedMeshPrefix, StringComparison.Ordinal);
                if (!isBox)
                {
                    continue;
                }

                if (worldUv.Contains(renderer.sharedMaterial))
                {
                    filter.sharedMesh = WorldUvBox(room, RelativePath(renderer.transform, root.transform), meshIndex++,
                        rootInverse * renderer.transform.localToWorldMatrix);
                }
                else if (mesh == null || mesh.name != "Cube")
                {
                    filter.sharedMesh = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
                }
            }

            foreach (var spec in config.Wainscots)
            {
                if (spec.Room == room)
                {
                    AddWainscots(root, room, spec, config, kit, ref meshIndex);
                }
            }

            foreach (var anchor in config.Rooms)
            {
                if (anchor.Prefab != room)
                {
                    continue;
                }

                var parent = string.IsNullOrEmpty(anchor.Parent) ? root.transform : root.transform.Find(anchor.Parent);
                if (parent == null)
                {
                    Debug.LogError($"[CozyKitSetup] Oda nesnesi yok: {room}/{anchor.Parent} ({anchor.Id})");
                    continue;
                }

                var kitRoot = new GameObject(RoomKitName(anchor.Id)).transform;
                kitRoot.SetParent(parent, false);
                kitRoot.localPosition = anchor.Origin;
                foreach (var p in config.Placements)
                {
                    if (p.Room == anchor.Id)
                    {
                        Place(kitRoot, p, config);
                    }
                }
            }
        }

        /// <summary>
        /// Yalnızca yerleştirilmiş eşyaların yerini ve yönünü ayardan yazar; odayı yeniden kurmaz (mesh, malzeme ve ışığa dokunmaz).
        /// </summary>
        [MenuItem("MrWashee/Kurulum/Cozy Kit Yerleri")]
        public static void RunPlacements()
        {
            var config = LoadConfig();
            foreach (var room in config.Rooms.Select(r => r.Prefab).Distinct().ToList())
            {
                var path = RoomPrefabPath(room);
                var root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (MovePlacements(root, room, config))
                    {
                        PrefabUtility.SaveAsPrefabAsset(root, path);
                        Debug.Log("[CozyKitSetup] Yerler güncellendi: " + path);
                    }
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        private static bool MovePlacements(GameObject root, KitRoom room, CozyKitConfig config)
        {
            var moved = false;
            foreach (var anchor in config.Rooms.Where(a => a.Prefab == room))
            {
                var kitRoot = root.transform.Find(RoomKitPath(anchor));
                if (kitRoot == null)
                {
                    continue;
                }

                // Aynı modelden birden çok varsa sırayla eşleşir (Place aynı sırayla koyar).
                var free = kitRoot.Cast<Transform>().ToList();
                foreach (var p in config.Placements.Where(p => p.Room == anchor.Id))
                {
                    var item = free.Find(t => t.name == p.Model);
                    if (item == null)
                    {
                        Debug.LogWarning($"[CozyKitSetup] Yerleştirilmemiş eşya: {anchor.Id}/{p.Model} (Cozy Kit kurulumunu çalıştır)");
                        continue;
                    }

                    free.Remove(item);
                    var rotation = Quaternion.Euler(0f, p.Yaw, 0f);
                    if (Vector3.Distance(item.localPosition, p.Position) > 0.001f || Quaternion.Angle(item.localRotation, rotation) > 0.1f)
                    {
                        item.localPosition = p.Position;
                        item.localRotation = rotation;
                        moved = true;
                    }
                }
            }

            return moved;
        }

        /// <summary>Odanın dekor kökünün adı (<c>CozyKit_&lt;id&gt;</c>).</summary>
        public static string RoomKitName(string roomId) => KitRootName + "_" + roomId;

        /// <summary>Oda çapasının dekor kökünün prefab içindeki yolu.</summary>
        public static string RoomKitPath(CozyKitConfig.RoomAnchor anchor) =>
            string.IsNullOrEmpty(anchor.Parent) ? RoomKitName(anchor.Id) : anchor.Parent + "/" + RoomKitName(anchor.Id);

        private static void Place(Transform parent, CozyKitConfig.KitPlacement p, CozyKitConfig config)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath(p.Model));
            if (model == null)
            {
                Debug.LogError($"[CozyKitSetup] Model yok: {p.Model} (Art/Kit/~Source/kit_build.py çalıştır)");
                return;
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, parent);
            go.name = p.Model;
            go.transform.localPosition = p.Position;
            go.transform.localRotation = Quaternion.Euler(0f, p.Yaw, 0f);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(r.gameObject, StaticEditorFlags.ContributeGI);
                var mesh = r.GetComponent<MeshFilter>().sharedMesh;
                var big = mesh != null && mesh.uv2 != null && mesh.uv2.Length > 0 &&
                          Mathf.Max(mesh.bounds.size.x, Mathf.Max(mesh.bounds.size.y, mesh.bounds.size.z)) >= config.LightmapMinSize;
                // Büyük eşyalar lightmap'e pişer (zemine temas gölgesi), küçükler ışık probundan aydınlanır.
                r.receiveGI = big ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes;
                r.scaleInLightmap = config.PropLightmapScale;
                r.shadowCastingMode = ShadowCastingMode.On;
            }

            AddLights(go, p.Model, config, LightmapBakeType.Mixed);
            if (p.Model == ClothCurtain.ModelName)
            {
                // Kumaş oynar: ışığa pişmez, köşelerini ClothCurtain yazar.
                GameObjectUtility.SetStaticEditorFlags(go, 0);
                go.GetComponent<MeshRenderer>().receiveGI = ReceiveGI.LightProbes;
                go.AddComponent<ClothCurtain>().Configure(AssetDatabase.LoadAssetAtPath<CurtainConfig>(CurtainConfigPath));
            }

            if (p.Collider)
            {
                var filter = go.GetComponentInChildren<MeshFilter>();
                if (filter != null && filter.sharedMesh != null)
                {
                    var box = filter.gameObject.AddComponent<BoxCollider>();
                    box.center = filter.sharedMesh.bounds.center;
                    box.size = filter.sharedMesh.bounds.size;
                }
            }
        }

        private static void AddWainscots(GameObject root, KitRoom room, CozyKitConfig.Wainscot spec, CozyKitConfig config,
            Dictionary<string, Material> kit, ref int meshIndex)
        {
            if (!kit.TryGetValue(spec.Material, out var material))
            {
                Debug.LogWarning($"[CozyKitSetup] Lambri malzemesi yok: {spec.Material}");
                return;
            }

            kit.TryGetValue(spec.RailMaterial ?? "", out var railMaterial);
            var walls = new List<Transform>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (TakesWainscot(spec, r, root.transform))
                {
                    walls.Add(r.transform);
                }
            }

            foreach (var wall in walls)
            {
                AddWainscot(wall, root.transform, room, spec, config, material, railMaterial, ref meshIndex);
            }
        }

        private static bool TakesWainscot(CozyKitConfig.Wainscot spec, MeshRenderer wall, Transform root)
        {
            var path = RelativePath(wall.transform, root);
            return wall.sharedMaterial != null && wall.sharedMaterial.name == "Cozy_" + spec.WallMaterial &&
                BoxBounds(wall.transform).min.y < (spec.OnlyOneSided ? spec.Height - 0.05f : 0.05f) &&
                (!spec.OnlyOneSided || path.Contains(spec.OneSidedPath)) &&
                (string.IsNullOrEmpty(spec.ExcludePath) || !path.Contains(spec.ExcludePath));
        }

        private static void AddWainscot(Transform wall, Transform root, KitRoom room, CozyKitConfig.Wainscot spec, CozyKitConfig config,
            Material material, Material railMaterial, ref int meshIndex)
        {
            var b = BoxBounds(wall);
            var alongX = b.size.x >= b.size.z;
            var height = Mathf.Min(spec.Height, b.max.y);
            var oneSided = !string.IsNullOrEmpty(spec.OneSidedPath) && RelativePath(wall, root).Contains(spec.OneSidedPath);
            // Köşeli ara duvarda köşe enine parçanın ucudur: kaplama ucu da sarar, boyuna parçanınkinin bir tık önünde biter (aynı
            // düzlemde titremesin). Duvara dayanan öbür ucu duvarın içinde kalır.
            var corner = wall.name.EndsWith(VenueLayoutSetup.AcrossSuffix, StringComparison.Ordinal);
            Bounds Around(float depth) => oneSided ? FaceSlab(b, spec.OneSidedFacing, depth) : b;
            float Overhang(float depth) => oneSided ? 0f : depth;
            float Ends(float depth) => corner ? depth + CornerLead : 0f;
            var depth = spec.Depth > 0f ? spec.Depth : config.WainscotDepth;
            Strip(wall, railMaterial != null ? WainscotName : FacingName, Around(depth), alongX, Mathf.Max(0f, b.min.y), height,
                Overhang(depth), Ends(depth), material, room, ref meshIndex);
            if (railMaterial != null && b.max.y > spec.Height + config.RailHeight)
            {
                Strip(wall, RailName, Around(config.RailDepth), alongX, spec.Height - config.RailHeight * 0.5f, spec.Height + config.RailHeight * 0.5f,
                    Overhang(config.RailDepth), Ends(config.RailDepth), railMaterial, room, ref meshIndex);
            }
        }

        private const float CornerLead = 0.002f;

        /// <summary>
        /// Kurulu odaya sonradan eklenen (ya da değişen) duvarı odanın öbür duvarları gibi kaplar: malzeme, dünya-uzayı UV, lambri.
        /// Odanın geri kalanına ve pişmiş ışığa dokunmaz; var olan kaplamayı silmeden yeniler.
        /// </summary>
        /// <param name="surface">Cozy palet malzemesi (<see cref="CozyStyleConfig"/> adı), ör. <c>Wall</c>.</param>
        /// <param name="probeAnchor">
        /// Doluysa duvar pişmemiştir, ışığını probdan alır: köşesinde ton farkı olmasın diye bütün parçalar aynı yerden.
        /// </param>
        public static void DressWall(GameObject root, KitRoom room, Transform wall, string surface, Transform probeAnchor = null)
        {
            var config = LoadConfig();
            var material = AssetDatabase.LoadAssetAtPath<Material>(CozyStyleSetup.MaterialPath(surface));
            var meshIndex = 0;
            foreach (Transform piece in wall)
            {
                if (!piece.TryGetComponent<MeshRenderer>(out var renderer))
                {
                    continue;
                }

                renderer.sharedMaterial = material;
                piece.GetComponent<MeshFilter>().sharedMesh = WorldUvBox(room, RelativePath(piece, root.transform), meshIndex++,
                    root.transform.worldToLocalMatrix * piece.localToWorldMatrix);
                foreach (var spec in config.Wainscots)
                {
                    if (spec.Room == room && TakesWainscot(spec, renderer, root.transform))
                    {
                        AddWainscot(piece, root.transform, room, spec, config, KitMaterial(spec.Material), KitMaterial(spec.RailMaterial),
                            ref meshIndex);
                    }
                }

                if (probeAnchor == null)
                {
                    continue;
                }

                foreach (var part in piece.GetComponentsInChildren<MeshRenderer>(true))
                {
                    GameObjectUtility.SetStaticEditorFlags(part.gameObject, 0);
                    part.receiveGI = ReceiveGI.LightProbes;
                    part.probeAnchor = probeAnchor;
                }
            }
        }

        private static Material KitMaterial(string name) =>
            string.IsNullOrEmpty(name) ? null : AssetDatabase.LoadAssetAtPath<Material>(KitMaterialPath(name));

        /// <summary>Duvarın yalnızca <paramref name="facing"/> yüzüne yapışan ince dilim (öbür odadan görünmez).</summary>
        private static Bounds FaceSlab(Bounds wall, Vector3 facing, float depth)
        {
            var alongFacing = Mathf.Abs(Vector3.Dot(wall.size, facing));
            var size = wall.size;
            for (var axis = 0; axis < 3; axis++)
            {
                if (Mathf.Abs(facing[axis]) > 0.5f)
                {
                    size[axis] = depth;
                }
            }

            return new Bounds(wall.center + facing * (alongFacing * 0.5f + depth * 0.5f), size);
        }

        /// <summary>
        /// Duvarın iki yüzüne <paramref name="depth"/>, iki ucuna <paramref name="ends"/> kadar taşan ince kutu; duvarın çocuğu (yıkılan
        /// duvarla birlikte gider). Varsa yerinde yenilenir (nesne değişirse pişmiş ışığını kaybeder).
        /// </summary>
        private static void Strip(Transform wall, string name, Bounds wallBounds, bool alongX, float y0, float y1, float depth, float ends,
            Material material, KitRoom room, ref int meshIndex)
        {
            var size = alongX
                ? new Vector3(wallBounds.size.x + ends * 2f, y1 - y0, wallBounds.size.z + depth * 2f)
                : new Vector3(wallBounds.size.x + depth * 2f, y1 - y0, wallBounds.size.z + ends * 2f);
            var center = new Vector3(wallBounds.center.x, (y0 + y1) * 0.5f, wallBounds.center.z);
            var old = wall.Find(name);
            var go = old != null ? old.gameObject : new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(wall, false);
            go.transform.position = center;
            go.transform.rotation = Quaternion.identity;
            var s = wall.lossyScale;
            go.transform.localScale = new Vector3(size.x / s.x, size.y / s.y, size.z / s.z);
            var filter = go.GetComponent<MeshFilter>();
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            filter.sharedMesh = WorldUvBox(room, RelativePath(go.transform, wall.root), meshIndex++,
                wall.root.worldToLocalMatrix * go.transform.localToWorldMatrix);
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI);
            renderer.receiveGI = ReceiveGI.Lightmaps;
        }

        // ---- Dünya-uzayı UV'li kutu ----

        private static readonly Vector3[] FaceNormals =
        {
            Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward, Vector3.back
        };

        /// <summary>
        /// Birim küp; UV'ler oda uzayında metre (yan yana duvar ve zemin parçalarında desen kesintisiz sürer).
        /// Mesh asset'i yolundan sabit adla saklanır, yeniden kurulumda üzerine yazılır (GUID değişmez).
        /// </summary>
        public static Mesh WorldUvBox(KitRoom room, string partPath, int index, Matrix4x4 toRoom)
        {
            var safe = partPath.Replace('/', '_').Replace(' ', '_');
            var path = $"{MeshFolder}/{GeneratedMeshPrefix}{room}_{safe}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            var isNew = mesh == null;
            if (isNew)
            {
                mesh = new Mesh();
            }

            mesh.Clear();
            mesh.name = GeneratedMeshPrefix + room + "_" + safe;
            var verts = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();
            foreach (var n in FaceNormals)
            {
                var u = Mathf.Abs(n.y) > 0.5f ? Vector3.right : Vector3.Cross(Vector3.up, n);
                var v = Vector3.Cross(n, u);
                var start = verts.Count;
                for (var i = 0; i < 4; i++)
                {
                    var su = i == 0 || i == 3 ? -0.5f : 0.5f;
                    var sv = i < 2 ? -0.5f : 0.5f;
                    var p = n * 0.5f + u * su + v * sv;
                    verts.Add(p);
                    normals.Add(n);
                    var w = toRoom.MultiplyPoint3x4(p);
                    var wn = toRoom.MultiplyVector(n);
                    uvs.Add(PlanarUv(w, wn));
                }

                tris.AddRange(new[] { start, start + 1, start + 2, start, start + 2, start + 3 });
            }

            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            Unwrapping.GenerateSecondaryUVSet(mesh);
            if (isNew)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }

            return mesh;
        }

        private static Vector2 PlanarUv(Vector3 w, Vector3 n)
        {
            var a = new Vector3(Mathf.Abs(n.x), Mathf.Abs(n.y), Mathf.Abs(n.z));
            if (a.y >= a.x && a.y >= a.z)
            {
                return new Vector2(w.x, w.z);
            }

            return a.x >= a.z ? new Vector2(w.z, w.y) : new Vector2(w.x, w.y);
        }

        /// <summary>Birim küp parçanın dünya sınırı (renderer.bounds prefab düzenleme modunda güvenilir değil).</summary>
        public static Bounds BoxBounds(Transform t)
        {
            var m = t.localToWorldMatrix;
            var b = new Bounds(m.MultiplyPoint3x4(Vector3.zero), Vector3.zero);
            for (var i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? -0.5f : 0.5f, (i & 2) == 0 ? -0.5f : 0.5f, (i & 4) == 0 ? -0.5f : 0.5f);
                b.Encapsulate(m.MultiplyPoint3x4(corner));
            }

            return b;
        }

        public static string RelativePath(Transform t, Transform root)
        {
            var path = t.name;
            for (var p = t.parent; p != null && p != root; p = p.parent)
            {
                path = p.name + "/" + path;
            }

            return path;
        }

        private static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path))
            {
                return;
            }

            var parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
