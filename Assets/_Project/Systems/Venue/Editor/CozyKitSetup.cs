using System;
using System.Collections.Generic;
using System.IO;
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
        public const string KitFolder = "Assets/_Project/Systems/Venue/Art/Kit";
        public const string ModelFolder = KitFolder + "/Models";
        public const string MaterialFolder = KitFolder + "/Materials";
        public const string TextureFolder = KitFolder + "/Textures";
        public const string MeshFolder = KitFolder + "/Meshes";
        public const string MaterialSpecPath = KitFolder + "/kit_materials.json";
        public const string KitRootName = "CozyKit";
        public const string WainscotName = "Cozy_Wainscot";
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
                    BuildRoom(root, room, config, textured, kit);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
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

        private static Dictionary<string, Material> EnsureKitMaterials(CozyKitConfig config)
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
                    var tex = EnsureTexture(spec.name, pattern, spec.Color, spec.Color2, count, config.TextureSize);
                    m.SetTexture("_BaseMap", tex);
                    m.SetColor("_BaseColor", Color.white);
                    // FBX'te 1 UV birimi ModelUvMeters metre; doku 1 metreyi kaplar.
                    m.SetTextureScale("_BaseMap", Vector2.one * config.ModelUvMeters);
                    if (pattern != KitPattern.Stripes)
                    {
                        ApplyDetailMaps(m, spec.name, pattern, count, config);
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

                var tex = EnsureTexture(s.Material, s.Pattern, s.ColorA, s.ColorB, s.Count, config.TextureSize);
                m.SetTexture("_BaseMap", tex);
                m.SetColor("_BaseColor", Color.white);
                // Dünya-uzayı UV: 1 birim = 1 metre; doku s.Meters metreyi kaplar.
                m.SetTextureScale("_BaseMap", Vector2.one / s.Meters);
                ApplyDetailMaps(m, s.Material, s.Pattern, s.Count, config);
                EditorUtility.SetDirty(m);
            }

            return worldUv;
        }

        public static string TexturePath(string name) => $"{TextureFolder}/{name}.png";

        private static Texture2D EnsureTexture(string name, KitPattern pattern, Color a, Color b, int count, int size) =>
            WriteTexture(TexturePath(name), CozyTextures.Generate(pattern, a, b, count, size), size, TextureImporterType.Default, true);

        public static string NormalPath(string name) => $"{TextureFolder}/{name}_N.png";

        public static string MaskPath(string name) => $"{TextureFolder}/{name}_M.png";

        /// <summary>Desenden normal ve parlaklık haritası üretip malzemeye bağlar (kabartma, derzlerde mat).</summary>
        private static void ApplyDetailMaps(Material m, string name, KitPattern pattern, int count, CozyKitConfig config)
        {
            var size = config.TextureSize;
            CozyTextures.GenerateMaps(pattern, count, size, config.NormalStrength, config.GroutSmoothness, out var normal, out var mask);
            var n = WriteTexture(NormalPath(name), normal, size, TextureImporterType.NormalMap, false);
            var g = WriteTexture(MaskPath(name), mask, size, TextureImporterType.Default, false);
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

        private static Texture2D WriteTexture(string path, Color32[] pixels, int size, TextureImporterType type, bool srgb)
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
                 importer.textureType != type || importer.sRGBTexture != srgb))
            {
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

        private static void ConfigureModels(Dictionary<string, Material> kit)
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { ModelFolder }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
                {
                    continue;
                }

                var changed = importer.animationType != ModelImporterAnimationType.None || importer.importAnimation ||
                              importer.importCameras || importer.importLights || !importer.generateSecondaryUV;
                importer.animationType = ModelImporterAnimationType.None;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.generateSecondaryUV = true;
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

            kit.TryGetValue(spec.RailMaterial, out var railMaterial);
            var wallName = "Cozy_" + spec.WallMaterial;
            var walls = new List<MeshRenderer>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                var path = RelativePath(r.transform, root.transform);
                if (r.sharedMaterial != null && r.sharedMaterial.name == wallName && BoxBounds(r.transform).min.y < 0.05f &&
                    (string.IsNullOrEmpty(spec.ExcludePath) || !path.Contains(spec.ExcludePath)))
                {
                    walls.Add(r);
                }
            }

            foreach (var wall in walls)
            {
                var b = BoxBounds(wall.transform);
                var alongX = b.size.x >= b.size.z;
                var height = Mathf.Min(spec.Height, b.max.y);
                Strip(wall.transform, WainscotName, b, alongX, 0f, height, config.WainscotDepth, material, room, ref meshIndex);
                if (railMaterial != null && b.max.y > spec.Height + config.RailHeight)
                {
                    Strip(wall.transform, RailName, b, alongX, spec.Height - config.RailHeight * 0.5f, spec.Height + config.RailHeight * 0.5f,
                        config.RailDepth, railMaterial, room, ref meshIndex);
                }
            }
        }

        /// <summary>Duvarın iki yüzüne taşan ince kutu; duvarın çocuğu (yıkılan duvarla birlikte gider).</summary>
        private static void Strip(Transform wall, string name, Bounds wallBounds, bool alongX, float y0, float y1, float depth,
            Material material, KitRoom room, ref int meshIndex)
        {
            var size = alongX
                ? new Vector3(wallBounds.size.x, y1 - y0, wallBounds.size.z + depth * 2f)
                : new Vector3(wallBounds.size.x + depth * 2f, y1 - y0, wallBounds.size.z);
            var center = new Vector3(wallBounds.center.x, (y0 + y1) * 0.5f, wallBounds.center.z);
            var go = new GameObject(name);
            go.transform.SetParent(wall, false);
            go.transform.position = center;
            go.transform.rotation = Quaternion.identity;
            var s = wall.lossyScale;
            go.transform.localScale = new Vector3(size.x / s.x, size.y / s.y, size.z / s.z);
            var filter = go.AddComponent<MeshFilter>();
            var renderer = go.AddComponent<MeshRenderer>();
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
