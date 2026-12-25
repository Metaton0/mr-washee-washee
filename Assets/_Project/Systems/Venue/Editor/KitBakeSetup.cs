using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Dokusu Blender'da pişen kit eşyalarını kurar (#194): <c>kit_bake.json</c> listesindeki her satır için
    /// doku içe aktarma ayarları, tek "Kit_B_&lt;ad&gt;" malzemesi ve modellerin malzeme eşlemesi. Tekrar çalıştırılabilir.
    /// </summary>
    public static class KitBakeSetup
    {
        /// <summary>Blender üreticisinin (<c>~Source/pisir.py</c>) yazdığı liste.</summary>
        public const string ListPath = CozyKitSetup.KitFolder + "/kit_bake.json";

        /// <summary>Pişmiş dokuların klasörü.</summary>
        public const string BakeFolder = CozyKitSetup.TextureFolder + "/Bake";

        /// <summary>Pişmiş malzeme adının öneki; modeldeki yuva adı da budur.</summary>
        public const string MaterialPrefix = "Kit_B_";

        private const string NoLightmapPrefix = "Str_";

        [Serializable]
        private sealed class ListFile
        {
            public Entry[] dokular = Array.Empty<Entry>();
        }

        /// <summary>Listenin bir satırı: bir renk dokusu ve onu kullanan modeller.</summary>
        [Serializable]
        public sealed class Entry
        {
            public string ad;
            public string maske;
            public int boy;
            public string[] modeller = Array.Empty<string>();

            public string ColorPath => $"{BakeFolder}/{ad}.png";
            public string MaskPath => $"{BakeFolder}/{MaskName}_M.png";
            public string NormalPath => $"{BakeFolder}/{MaskName}_N.png";
            public string MaterialName => MaterialPrefix + ad;
            private string MaskName => string.IsNullOrEmpty(maske) ? ad : maske;
        }

        /// <summary>Pişmiş doku listesini okur.</summary>
        public static Entry[] LoadEntries()
        {
            var asset = AssetDatabase.LoadAssetAtPath<TextAsset>(ListPath);
            return asset == null ? Array.Empty<Entry>() : JsonUtility.FromJson<ListFile>(asset.text).dokular;
        }

        [MenuItem("MrWashee/Kurulum/Pişmiş Kit Dokuları")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            var entries = LoadEntries();
            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var e in entries)
                {
                    ConfigureTexture(e.ColorPath, true, false, e.boy);
                    ConfigureTexture(e.MaskPath, false, false, e.boy / 2);
                    ConfigureTexture(e.NormalPath, false, true, e.boy / 2);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            foreach (var e in entries)
            {
                EnsureMaterial(e);
            }

            AssetDatabase.SaveAssets();
            var changed = 0;
            foreach (var model in entries.SelectMany(e => e.modeller).Distinct())
            {
                changed += ConfigureModel(CozyKitSetup.ModelPath(model)) ? 1 : 0;
            }

            Debug.Log($"[KitBakeSetup] {entries.Length} pişmiş malzeme hazır, {changed} modelin eşlemesi değişti.");
        }

        private static void ConfigureTexture(string path, bool color, bool normal, int size)
        {
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                Debug.LogError($"[KitBakeSetup] Doku yok: {path}");
                return;
            }

            var type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            var max = Mathf.Clamp(Mathf.NextPowerOfTwo(size), 64, 2048);
            if (importer.textureType == type && importer.sRGBTexture == color && importer.maxTextureSize == max && importer.anisoLevel == 4)
            {
                return;
            }

            importer.textureType = type;
            importer.sRGBTexture = color;
            importer.alphaIsTransparency = false;
            importer.mipmapEnabled = true;
            importer.anisoLevel = 4;
            importer.maxTextureSize = max;
            importer.SaveAndReimport();
        }

        private static void EnsureMaterial(Entry e)
        {
            var path = CozyKitSetup.KitMaterialPath(e.MaterialName);
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null)
            {
                m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(m, path);
            }

            var mask = AssetDatabase.LoadAssetAtPath<Texture2D>(e.MaskPath);
            m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(e.ColorPath));
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_MetallicGlossMap", mask);
            m.SetTexture("_OcclusionMap", mask);
            m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(e.NormalPath));
            m.SetFloat("_Smoothness", 1f);
            m.SetFloat("_OcclusionStrength", 1f);
            m.SetFloat("_BumpScale", 1f);
            m.EnableKeyword("_METALLICSPECGLOSSMAP");
            m.EnableKeyword("_OCCLUSIONMAP");
            m.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(m);
        }

        /// <summary>Modelin "Kit_" yuvalarını aynı adlı malzemelere bağlar; değişiklik yoksa yeniden içe aktarmaz.</summary>
        private static bool ConfigureModel(string path)
        {
            if (!(AssetImporter.GetAtPath(path) is ModelImporter importer))
            {
                Debug.LogError($"[KitBakeSetup] Model yok: {path}");
                return false;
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
            foreach (var slot in SlotNames(path))
            {
                var target = AssetDatabase.LoadAssetAtPath<Material>(CozyKitSetup.KitMaterialPath(slot));
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), slot);
                if (target != null && (!map.TryGetValue(id, out var current) || current != target))
                {
                    importer.AddRemap(id, target);
                    changed = true;
                }
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }

            return changed;
        }

        /// <summary>Modelin "Kit_" ile başlayan malzeme yuvaları (bağlı ya da henüz bağlanmamış).</summary>
        public static IEnumerable<string> SlotNames(string modelPath)
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            return root == null
                ? Enumerable.Empty<string>()
                : root.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials)
                    .Where(m => m != null && m.name.StartsWith("Kit_", StringComparison.Ordinal)).Select(m => m.name).Distinct();
        }
    }
}
