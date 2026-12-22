using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Cozy pastel stil kurulumu (#145, öneri). Tekrar çalıştırmak güvenli. Unity açıkken menü <c>MrWashee/Kurulum/Cozy Stil</c>;
    /// kapalıyken <c>-batchmode -executeMethod MrWashee.Venue.Editor.CozyStyleSetup.Run -quit</c> (pişirme için <c>-nographics</c>
    /// olmadan). <see cref="VenueLayoutSetup"/> prefab'ları yeniden kurarsa bu kurulum yeniden çalıştırılır.
    /// </summary>
    public static class CozyStyleSetup
    {
        public const string ConfigPath = "Assets/_Project/Systems/Venue/Data/CozyStyleConfig.asset";
        public const string MaterialFolder = "Assets/_Project/Systems/Venue/Materials/Cozy";
        public const string ProfilePath = "Assets/_Project/Systems/Venue/Data/CozyVolumeProfile.asset";
        public const string LightingPath = "Assets/_Project/Systems/Venue/Data/CozyLighting.lighting";
        public const string LayoutConfigPath = "Assets/_Project/Systems/Venue/Data/VenueLayoutConfig.asset";
        public const string VolumeName = "Cozy_Volume";
        public const string ProbesName = "Cozy_LightProbes";
        public const string ReflectionsName = "Cozy_Reflections";
        public const string ScenesFolder = "Assets/_Project/Scenes";

        public static readonly string[] VenuePrefabs =
        {
            "Assets/_Project/Systems/Venue/Prefabs/Laundromat.prefab",
            "Assets/_Project/Systems/Venue/Prefabs/Bar.prefab",
            "Assets/_Project/Systems/Venue/Prefabs/BackRoom.prefab",
            "Assets/_Project/Systems/Venue/Prefabs/VenueRoot.prefab",
            "Assets/_Project/Systems/Venue/Prefabs/VenueLights.prefab"
        };

        /// <summary>Ana sahne önce (etkin sahne; ortam ışığı ondan), alt sahneler sonra (VenueConfig.SubScenes).</summary>
        public static readonly string[] SceneNames = { "Venue", "Venue_Laundromat", "Venue_BackRoom", "Venue_Bar", "Venue_Lighting" };

        [MenuItem("MrWashee/Kurulum/Cozy Stil")]
        public static void Run() => Apply(true);

        [MenuItem("MrWashee/Kurulum/Cozy Stil (pisirmeden)")]
        public static void RunWithoutBake() => Apply(false);

        public static void Apply(bool bake)
        {
            var config = LoadOrCreateConfig();
            var materials = EnsureMaterials(config);

            var rulePrefabs = new HashSet<string>();
            foreach (var rule in config.PrefabRules)
            {
                rulePrefabs.Add(rule.PrefabPath);
            }

            foreach (var path in rulePrefabs)
            {
                var isVenue = Array.IndexOf(VenuePrefabs, path) >= 0;
                EditPrefab(path, root => ApplyAll(root, path, config, materials, isVenue));
            }

            foreach (var path in VenuePrefabs)
            {
                if (!rulePrefabs.Contains(path))
                {
                    EditPrefab(path, root => ApplyAll(root, path, config, materials, true));
                }
            }

            // Eşyalar, dokular, lambri (stil denemesinin gerçek mekandaki hali); pişirmeden önce yerinde olmalı.
            CozyKitSetup.Apply(materials);
            // Eşya seviyeleri (#156): köhne/düzgün parçalar Cozy'nin yanına, çizicileri kapalı (pişirmeye girmez).
            VenueTierSetup.ApplyPrefabs();

            var profile = EnsureProfile(config);
            var lighting = EnsureLightingSettings(config);
            var scenes = OpenScenes();
            SceneManager.SetActiveScene(scenes[0]);
            ApplyAmbient(config);
            VenueTierSetup.ApplyScene(scenes[0]);
            foreach (var root in scenes[0].GetRootGameObjects())
            {
                ApplySwaps(root, config, materials);
            }

            BuildLightingScene(scenes[scenes.Length - 1], config, profile);
            Lightmapping.SetLightingSettingsForScenes(scenes, lighting);
            foreach (var scene in scenes)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }

            if (bake)
            {
                var ok = Lightmapping.Bake();
                Debug.Log($"[CozyStyleSetup] Pişirme {(ok ? "tamam" : "başarısız")}");
                foreach (var scene in scenes)
                {
                    EditorSceneManager.SaveScene(scene);
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[CozyStyleSetup] Tamam");
        }

        // ---- Malzemeler ----

        private static CozyStyleConfig LoadOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<CozyStyleConfig>(ConfigPath);
            if (config == null)
            {
                AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<CozyStyleConfig>(), ConfigPath);
                AssetDatabase.SaveAssets();
                config = AssetDatabase.LoadAssetAtPath<CozyStyleConfig>(ConfigPath);
            }

            return config;
        }

        public static string MaterialPath(string paletteName) => $"{MaterialFolder}/Cozy_{paletteName}.mat";

        private static Dictionary<string, Material> EnsureMaterials(CozyStyleConfig config)
        {
            if (!AssetDatabase.IsValidFolder(MaterialFolder))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Systems/Venue/Materials", "Cozy");
            }

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var result = new Dictionary<string, Material>();
            foreach (var entry in config.Palette)
            {
                var path = MaterialPath(entry.Name);
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(shader);
                    AssetDatabase.CreateAsset(material, path);
                }

                material.SetColor("_BaseColor", entry.Color);
                material.color = entry.Color;
                material.SetFloat("_Smoothness", entry.Smoothness);
                material.SetFloat("_Metallic", 0f);
                EditorUtility.SetDirty(material);
                result[entry.Name] = material;
            }

            AssetDatabase.SaveAssets();
            return result;
        }

        // ---- Prefab'lar ----

        private static void ApplyAll(GameObject root, string path, CozyStyleConfig config, Dictionary<string, Material> materials, bool venue)
        {
            ApplyRules(root, path, config, materials);
            if (!venue)
            {
                return;
            }

            ApplySwaps(root, config, materials);
            ApplyStatic(root, config);
            ApplyLights(root, config);
        }

        private static void ApplyRules(GameObject root, string path, CozyStyleConfig config, Dictionary<string, Material> materials)
        {
            foreach (var rule in config.PrefabRules)
            {
                if (rule.PrefabPath != path || !materials.TryGetValue(rule.To, out var target))
                {
                    continue;
                }

                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (!string.IsNullOrEmpty(rule.PartPrefix) && !InPart(renderer.transform, root.transform, rule.PartPrefix))
                    {
                        continue;
                    }

                    Replace(renderer, m => string.IsNullOrEmpty(rule.FromMaterial) || (m != null && m.name == rule.FromMaterial), target);
                }
            }
        }

        private static bool InPart(Transform t, Transform root, string prefix)
        {
            for (var current = t; current != null && current != root; current = current.parent)
            {
                if (current.name.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static void ApplySwaps(GameObject root, CozyStyleConfig config, Dictionary<string, Material> materials)
        {
            foreach (var swap in config.Swaps)
            {
                if (!materials.TryGetValue(swap.To, out var target))
                {
                    continue;
                }

                foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
                {
                    Replace(renderer, m => m != null && m.name == swap.From, target);
                }
            }
        }

        private static void Replace(Renderer renderer, Func<Material, bool> match, Material target)
        {
            var shared = renderer.sharedMaterials;
            var changed = false;
            for (var i = 0; i < shared.Length; i++)
            {
                if (shared[i] != target && match(shared[i]))
                {
                    shared[i] = target;
                    changed = true;
                }
            }

            if (changed)
            {
                renderer.sharedMaterials = shared;
            }
        }

        private static void ApplyStatic(GameObject root, CozyStyleConfig config)
        {
            var path = new List<string>();
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                path.Clear();
                for (var t = renderer.transform; t != null; t = t.parent)
                {
                    path.Insert(0, t.name);
                }

                var go = renderer.gameObject;
                var flags = GameObjectUtility.GetStaticEditorFlags(go);
                var isStatic = config.IsStatic(path);
                flags = isStatic ? flags | StaticEditorFlags.ContributeGI : flags & ~StaticEditorFlags.ContributeGI;
                GameObjectUtility.SetStaticEditorFlags(go, flags);
                renderer.receiveGI = isStatic ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes;
            }
        }

        private static void ApplyLights(GameObject root, CozyStyleConfig config)
        {
            foreach (var light in root.GetComponentsInChildren<Light>(true))
            {
                foreach (var spec in config.Lights)
                {
                    if (spec.Name != light.name)
                    {
                        continue;
                    }

                    light.color = spec.Color;
                    light.intensity = spec.Intensity;
                    light.shadows = spec.SoftShadows ? LightShadows.Soft : LightShadows.None;
                    light.lightmapBakeType = LightmapBakeType.Mixed;
                    if (spec.SoftShadows)
                    {
                        light.shadowBias = config.ShadowBias;
                        light.shadowNormalBias = config.ShadowNormalBias;
                        var data = light.GetUniversalAdditionalLightData();
                        if (data != null)
                        {
                            data.usePipelineSettings = false;
                        }
                    }
                }
            }
        }

        // ---- Sahne ----

        private static Scene[] OpenScenes()
        {
            var scenes = new Scene[SceneNames.Length];
            for (var i = 0; i < SceneNames.Length; i++)
            {
                var path = $"{ScenesFolder}/{SceneNames[i]}.unity";
                scenes[i] = EditorSceneManager.OpenScene(path, i == 0 ? OpenSceneMode.Single : OpenSceneMode.Additive);
            }

            return scenes;
        }

        private static void ApplyAmbient(CozyStyleConfig config)
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = config.AmbientSky;
            RenderSettings.ambientEquatorColor = config.AmbientEquator;
            RenderSettings.ambientGroundColor = config.AmbientGround;
            RenderSettings.reflectionIntensity = config.ReflectionIntensity;
        }

        private static void BuildLightingScene(Scene scene, CozyStyleConfig config, VolumeProfile profile)
        {
            var volumeGo = FindRoot(scene, VolumeName) ?? NewRoot(scene, VolumeName);
            var volume = GetOrAdd<Volume>(volumeGo);
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = profile;
            GetOrAdd<VenueCameraStyle>(volumeGo);

            var probesGo = FindRoot(scene, ProbesName) ?? NewRoot(scene, ProbesName);
            var group = GetOrAdd<LightProbeGroup>(probesGo);
            var layoutConfig = AssetDatabase.LoadAssetAtPath<VenueLayoutConfig>(LayoutConfigPath);
            if (layoutConfig == null)
            {
                group.probePositions = Array.Empty<Vector3>();
                return;
            }

            var layout = layoutConfig.CreateLayout();
            group.probePositions = ProbePositions(layout, config).ToArray();

            // Oda başına pişirilmiş yansıma (kutu izdüşümlü): parlak yüzeyler gökyüzünü değil odayı yansıtır.
            var reflections = FindRoot(scene, ReflectionsName) ?? NewRoot(scene, ReflectionsName);
            var h = layoutConfig.CeilingHeight;
            Reflection(reflections.transform, "Reflection_Laundromat", layout.HalfWidth, h, 0f, layout.DepotStartZ, config);
            Reflection(reflections.transform, "Reflection_Depot", layout.HalfWidth, h, layout.DepotStartZ, layout.CasinoStartZ, config);
            Reflection(reflections.transform, "Reflection_Casino", layout.HalfWidth, h, layout.CasinoStartZ, layout.CasinoEndZ, config);
        }

        private static void Reflection(Transform parent, string name, float halfWidth, float height, float z0, float z1,
            CozyStyleConfig config)
        {
            var t = parent.Find(name);
            var go = t != null ? t.gameObject : new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(0f, height * 0.5f, (z0 + z1) * 0.5f);
            var probe = GetOrAdd<ReflectionProbe>(go);
            probe.mode = ReflectionProbeMode.Baked;
            probe.boxProjection = true;
            probe.size = new Vector3(halfWidth * 2f, height, z1 - z0);
            probe.resolution = config.ReflectionProbeResolution;
            probe.importance = 1;
        }

        /// <summary>Mekan içinde ızgara (çamaşırhane, depo, gazino). Genişletme odası hariç: kapalıyken pişirilmez.</summary>
        public static List<Vector3> ProbePositions(VenueLayout layout, CozyStyleConfig config)
        {
            var result = new List<Vector3>();
            var inset = config.ProbeSpacing * 0.25f;
            var minX = -layout.HalfWidth + inset;
            var maxX = layout.HalfWidth - inset;
            var minZ = inset;
            var maxZ = layout.CasinoEndZ - inset;
            var countX = Mathf.Max(1, Mathf.RoundToInt((maxX - minX) / config.ProbeSpacing));
            var countZ = Mathf.Max(1, Mathf.RoundToInt((maxZ - minZ) / config.ProbeSpacing));
            foreach (var y in config.ProbeHeights)
            {
                for (var ix = 0; ix <= countX; ix++)
                {
                    for (var iz = 0; iz <= countZ; iz++)
                    {
                        result.Add(new Vector3(Mathf.Lerp(minX, maxX, ix / (float)countX), y, Mathf.Lerp(minZ, maxZ, iz / (float)countZ)));
                    }
                }
            }

            return result;
        }

        private static VolumeProfile EnsureProfile(CozyStyleConfig config)
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, ProfilePath);
            }

            var tonemapping = Component<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.Neutral);

            var color = Component<ColorAdjustments>(profile);
            color.postExposure.Override(config.PostExposure);
            color.contrast.Override(config.Contrast);
            color.saturation.Override(config.Saturation);

            var white = Component<WhiteBalance>(profile);
            white.temperature.Override(config.Temperature);

            var bloom = Component<Bloom>(profile);
            bloom.threshold.Override(config.BloomThreshold);
            bloom.intensity.Override(config.BloomIntensity);

            var vignette = Component<Vignette>(profile);
            vignette.intensity.Override(config.Vignette);
            vignette.smoothness.Override(0.45f);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T Component<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (profile.TryGet<T>(out var existing))
            {
                existing.active = true;
                return existing;
            }

            var component = profile.Add<T>(true);
            component.name = typeof(T).Name;
            AssetDatabase.AddObjectToAsset(component, profile);
            return component;
        }

        private static LightingSettings EnsureLightingSettings(CozyStyleConfig config)
        {
            var settings = AssetDatabase.LoadAssetAtPath<LightingSettings>(LightingPath);
            if (settings == null)
            {
                settings = new LightingSettings { name = Path.GetFileNameWithoutExtension(LightingPath) };
                AssetDatabase.CreateAsset(settings, LightingPath);
            }

            settings.bakedGI = true;
            settings.realtimeGI = false;
            settings.mixedBakeMode = MixedLightingMode.IndirectOnly;
            settings.lightmapper = LightingSettings.Lightmapper.ProgressiveCPU;
            settings.lightmapResolution = config.LightmapResolution;
            settings.lightmapMaxSize = config.LightmapMaxSize;
            settings.lightmapPadding = 2;
            settings.directSampleCount = config.DirectSamples;
            settings.indirectSampleCount = config.IndirectSamples;
            settings.environmentSampleCount = config.EnvironmentSamples;
            settings.maxBounces = config.Bounces;
            settings.ao = true;
            settings.aoMaxDistance = config.AoDistance;
            settings.aoExponentIndirect = config.AoIndirect;
            settings.aoExponentDirect = config.AoDirect;
            settings.directionalityMode = LightmapsMode.NonDirectional;
            settings.lightmapCompression = LightmapCompression.NormalQuality;
            EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            return settings;
        }

        // ---- Yardımcılar ----

        private static void EditPrefab(string path, Action<GameObject> edit)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
            {
                Debug.LogError($"[CozyStyleSetup] Prefab yok: {path}");
                return;
            }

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

        private static GameObject FindRoot(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == name)
                {
                    return root;
                }
            }

            return null;
        }

        private static GameObject NewRoot(Scene scene, string name)
        {
            var go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, scene);
            return go;
        }

        private static T GetOrAdd<T>(GameObject go) where T : Component =>
            go.TryGetComponent<T>(out var existing) ? existing : go.AddComponent<T>();

        /// <summary>Test ve rapor için: prefab'ta hâlâ Greybox malzemesi kullanan parçalar.</summary>
        public static List<string> GreyboxLeft(GameObject root)
        {
            var left = new List<string>();
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in renderer.sharedMaterials)
                {
                    if (m != null && m.name.StartsWith("Greybox_", StringComparison.Ordinal))
                    {
                        left.Add($"{renderer.name}:{m.name}");
                    }
                }
            }

            return left;
        }
    }
}
