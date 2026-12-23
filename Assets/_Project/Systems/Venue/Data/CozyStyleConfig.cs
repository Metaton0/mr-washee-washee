using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>
    /// Cozy pastel stil (#145, docs/12 4. aday, <b>öneri</b>: Ferhat onayına kadar draft PR'da). Kurulum scripti
    /// (<c>MrWashee/Kurulum/Cozy Stil</c>) bu dosyadan: palet malzemelerini üretir, prefab'lardaki malzemeleri değiştirir,
    /// ışıkları, ortam ışığını, post-process'i, pişirmeyi (sabit mimari + AO) ve light probe ızgarasını kurar. Kodda sayı yok.
    /// </summary>
    [CreateAssetMenu(fileName = "CozyStyleConfig", menuName = "MrWashee/Venue/Cozy Style Config")]
    public sealed class CozyStyleConfig : ScriptableObject
    {
        [Header("Palet: Venue/Materials/Cozy/Cozy_<ad>.mat (URP Lit)")]
        [SerializeField]
        private List<PaletteEntry> _palette = new List<PaletteEntry>
        {
            new PaletteEntry("Wall", new Color(0.97f, 0.92f, 0.84f), 0.10f),
            new PaletteEntry("Floor", new Color(0.74f, 0.88f, 0.82f), 0.20f),
            new PaletteEntry("Ceiling", new Color(1f, 0.97f, 0.92f), 0.05f),
            new PaletteEntry("Machine", new Color(0.67f, 0.86f, 0.84f), 0.55f),
            new PaletteEntry("Counter", new Color(0.98f, 0.85f, 0.55f), 0.30f),
            new PaletteEntry("Wood", new Color(0.76f, 0.54f, 0.36f), 0.30f),
            new PaletteEntry("LaundryBag", new Color(0.93f, 0.70f, 0.72f), 0.10f),
            new PaletteEntry("Street", new Color(0.62f, 0.74f, 0.82f), 0.10f),
            new PaletteEntry("Basket", new Color(0.88f, 0.74f, 0.50f), 0.15f),
            new PaletteEntry("CasinoWall", new Color(0.42f, 0.10f, 0.12f), 0.20f),
            new PaletteEntry("CasinoCeiling", new Color(0.22f, 0.08f, 0.08f), 0.05f),
            new PaletteEntry("CasinoFloor", new Color(0.36f, 0.19f, 0.13f), 0.25f),
            new PaletteEntry("DarkWood", new Color(0.40f, 0.22f, 0.15f), 0.35f),
            new PaletteEntry("Felt", new Color(0.16f, 0.42f, 0.31f), 0.10f),
            new PaletteEntry("Velvet", new Color(0.62f, 0.14f, 0.18f), 0.25f)
        };

        [Header("Malzeme değişimi")]
        [Tooltip("Venue prefab'ları ve Venue sahnesi: bu malzemeyi kullanan her renderer palet rengine geçer (Greybox → Cozy).")]
        [SerializeField]
        private List<MaterialSwap> _swaps = new List<MaterialSwap>
        {
            new MaterialSwap("Greybox_Wall", "Wall"),
            new MaterialSwap("Greybox_Floor", "Floor"),
            new MaterialSwap("Greybox_Ceiling", "Ceiling"),
            new MaterialSwap("Greybox_Machine", "Machine"),
            new MaterialSwap("Greybox_Counter", "Counter"),
            new MaterialSwap("Greybox_Wood", "Wood"),
            new MaterialSwap("Greybox_Curtain", "LaundryBag"),
            new MaterialSwap("Greybox_Street", "Street"),
            new MaterialSwap("Greybox_FloorWood", "CasinoFloor")
        };

        [Tooltip("Tek prefab'ta, adı bu önekle başlayan parçalar (boş = hepsi), değişimden önce uygulanır. Gazino loş kırmızı, eşyalar palet içi.")]
        [SerializeField]
        private List<PrefabRule> _prefabRules = new List<PrefabRule>
        {
            new PrefabRule("Assets/_Project/Systems/Venue/Prefabs/BackRoom.prefab", "Greybox_Wall", "", "CasinoWall"),
            new PrefabRule("Assets/_Project/Systems/Venue/Prefabs/BackRoom.prefab", "Greybox_Ceiling", "", "CasinoCeiling"),
            new PrefabRule("Assets/_Project/Systems/Venue/Prefabs/BackRoom.prefab", "Greybox_Counter", "Wall_Breakable", "DarkWood"),
            new PrefabRule("Assets/_Project/Systems/Venue/Prefabs/Bar.prefab", "", "", "DarkWood"),
            new PrefabRule("Assets/_Project/Systems/Props/Prefabs/CasinoTable.prefab", "", "Top", "Felt"),
            new PrefabRule("Assets/_Project/Systems/Props/Prefabs/CasinoTable.prefab", "", "Leg", "DarkWood"),
            new PrefabRule("Assets/_Project/Systems/Props/Prefabs/Fractured/CasinoTable_Fractured.prefab", "", "Top", "Felt"),
            new PrefabRule("Assets/_Project/Systems/Props/Prefabs/Fractured/CasinoTable_Fractured.prefab", "", "Leg", "DarkWood"),
            new PrefabRule("Assets/_Project/Systems/Props/Prefabs/Chair.prefab", "", "Seat", "Velvet"),
            new PrefabRule("Assets/_Project/Systems/Props/Prefabs/Chair.prefab", "", "Back", "DarkWood"),
            new PrefabRule("Assets/_Project/Systems/Props/Prefabs/Chair.prefab", "", "Leg", "DarkWood"),
            new PrefabRule("Assets/_Project/Systems/Props/Prefabs/Fractured/Chair_Fractured.prefab", "", "Seat", "Velvet"),
            new PrefabRule("Assets/_Project/Systems/Props/Prefabs/Fractured/Chair_Fractured.prefab", "", "Back", "DarkWood"),
            new PrefabRule("Assets/_Project/Systems/Props/Prefabs/Fractured/Chair_Fractured.prefab", "", "Leg", "DarkWood"),
            new PrefabRule("Assets/_Project/Systems/Baskets/Prefabs/Basket.prefab", "", "Body", "Basket")
        };

        [Header("Işıklar (VenueLights + BackRoom, ada göre)")]
        [SerializeField]
        private List<LightSpec> _lights = new List<LightSpec>
        {
            new LightSpec("Light_Laundromat_Front", new Color(1f, 0.95f, 0.88f), 2.6f, true),
            new LightSpec("Light_Laundromat_Back", new Color(1f, 0.95f, 0.88f), 2.6f, true),
            new LightSpec("Light_Depot", new Color(1f, 0.84f, 0.66f), 1.2f, false),
            new LightSpec("Light_BackRoom_Front", new Color(1f, 0.66f, 0.46f), 2.6f, true),
            new LightSpec("Light_BackRoom_Back", new Color(1f, 0.66f, 0.46f), 2.6f, true),
            new LightSpec("Light_Bar", new Color(1f, 0.62f, 0.38f), 1.3f, false),
            new LightSpec("Light_Extension", new Color(1f, 0.50f, 0.34f), 1.5f, false),
            new LightSpec("Sun", new Color(1f, 0.93f, 0.80f), 1.4f, true)
        };

        [Header("Ortam ışığı (Trilight, sıcak)")]
        [SerializeField] private Color _ambientSky = new Color(0.85f, 0.80f, 0.74f);
        [SerializeField] private Color _ambientEquator = new Color(0.70f, 0.63f, 0.56f);
        [SerializeField] private Color _ambientGround = new Color(0.40f, 0.33f, 0.28f);

        [Header("Yansıma ve gölge")]
        [Tooltip("Gökyüzü yansıması (mekan kapalı; mavi gök parlak yüzeyleri grileştirmesin).")]
        [Range(0f, 1f)][SerializeField] private float _reflectionIntensity = 0.5f;
        [Tooltip("Oda başına pişirilen yansıma probu çözünürlüğü.")]
        [SerializeField] private int _reflectionProbeResolution = 128;
        [Tooltip("Gölgeli ışıklarda özel bias (köşelerden ışık sızmasın).")]
        [Min(0f)][SerializeField] private float _shadowBias = 0.05f;
        [Min(0f)][SerializeField] private float _shadowNormalBias = 0.15f;

        [Header("Post-process (global Volume)")]
        [SerializeField] private float _postExposure = 0.5f;
        [Range(-100f, 100f)][SerializeField] private float _contrast = 14f;
        [Range(-100f, 100f)][SerializeField] private float _saturation = 10f;
        [Range(-100f, 100f)][SerializeField] private float _temperature = 5f;
        [Min(0f)][SerializeField] private float _bloomThreshold = 1f;
        [Min(0f)][SerializeField] private float _bloomIntensity = 0.5f;
        [Range(0f, 1f)][SerializeField] private float _vignette = 0.22f;

        [Header("Eşya seviyesine göre oda görüntüsü (1 = köhne, 2 = düzgün; 3 genel ayarı kullanır)")]
        [SerializeField]
        private List<TierLook> _tierLooks = new List<TierLook>
        {
            new TierLook("laundromat", 1, 0.3f, 18f, -14f, new Color(0.95f, 1f, 0.92f)),
            new TierLook("laundromat", 2, 0.45f, 16f, -4f, new Color(1f, 0.98f, 0.95f)),
            new TierLook("casino", 1, 0.85f, 18f, -14f, new Color(1f, 0.95f, 0.86f)),
            new TierLook("casino", 2, 0.7f, 16f, -4f, new Color(1f, 0.98f, 0.95f))
        };

        [Header("Pişirme (yalnızca sabit mimari; etkileşimli eşyalar light probe'dan)")]
        [Tooltip("Adı bu önekle başlayan parçalar sabit (ContributeGI). Kırılabilir duvar ve kapalı odalar hariç.")]
        [SerializeField] private List<string> _staticPrefixes = new List<string> { "Wall", "Floor", "Ceiling", "Pier", "Header", "Sill" };
        [SerializeField] private List<string> _staticExcludePrefixes = new List<string> { "Wall_Breakable", "Room_" };
        [Min(1f)][SerializeField] private float _lightmapResolution = 12f;
        [Min(256)][SerializeField] private int _lightmapMaxSize = 1024;
        [Min(1)][SerializeField] private int _indirectSamples = 128;
        [Min(1)][SerializeField] private int _directSamples = 16;
        [Min(1)][SerializeField] private int _environmentSamples = 64;
        [Range(0, 4)][SerializeField] private int _bounces = 2;
        [Min(0f)][SerializeField] private float _aoDistance = 0.7f;
        [Range(0f, 10f)][SerializeField] private float _aoIndirect = 1.2f;
        [Range(0f, 10f)][SerializeField] private float _aoDirect = 0.3f;

        [Header("Light probe ızgarası")]
        [Min(0.5f)][SerializeField] private float _probeSpacing = 2f;
        [SerializeField] private List<float> _probeHeights = new List<float> { 0.3f, 1.3f, 2.6f };

        public IReadOnlyList<PaletteEntry> Palette => _palette;
        public IReadOnlyList<MaterialSwap> Swaps => _swaps;
        public IReadOnlyList<PrefabRule> PrefabRules => _prefabRules;
        public IReadOnlyList<LightSpec> Lights => _lights;
        public Color AmbientSky => _ambientSky;
        public Color AmbientEquator => _ambientEquator;
        public Color AmbientGround => _ambientGround;
        public float ReflectionIntensity => _reflectionIntensity;
        public int ReflectionProbeResolution => _reflectionProbeResolution;
        public float ShadowBias => _shadowBias;
        public float ShadowNormalBias => _shadowNormalBias;
        public float PostExposure => _postExposure;
        public float Contrast => _contrast;
        public float Saturation => _saturation;
        public float Temperature => _temperature;
        public IReadOnlyList<TierLook> TierLooks => _tierLooks;
        public float BloomThreshold => _bloomThreshold;
        public float BloomIntensity => _bloomIntensity;
        public float Vignette => _vignette;
        public IReadOnlyList<string> StaticPrefixes => _staticPrefixes;
        public IReadOnlyList<string> StaticExcludePrefixes => _staticExcludePrefixes;
        public float LightmapResolution => _lightmapResolution;
        public int LightmapMaxSize => _lightmapMaxSize;
        public int IndirectSamples => _indirectSamples;
        public int DirectSamples => _directSamples;
        public int EnvironmentSamples => _environmentSamples;
        public int Bounces => _bounces;
        public float AoDistance => _aoDistance;
        public float AoIndirect => _aoIndirect;
        public float AoDirect => _aoDirect;
        public float ProbeSpacing => _probeSpacing;
        public IReadOnlyList<float> ProbeHeights => _probeHeights;

        public bool TryGetPalette(string name, out PaletteEntry entry)
        {
            foreach (var p in _palette)
            {
                if (p.Name == name)
                {
                    entry = p;
                    return true;
                }
            }

            entry = default;
            return false;
        }

        /// <summary>Bu parça sabit mimari mi (pişirilir)? Yol: kökten parçaya ad zinciri.</summary>
        public bool IsStatic(IReadOnlyList<string> path)
        {
            if (path == null || path.Count == 0)
            {
                return false;
            }

            foreach (var name in path)
            {
                foreach (var exclude in _staticExcludePrefixes)
                {
                    if (!string.IsNullOrEmpty(exclude) && name.StartsWith(exclude, StringComparison.Ordinal))
                    {
                        return false;
                    }
                }
            }

            var leaf = path[path.Count - 1];
            foreach (var prefix in _staticPrefixes)
            {
                if (!string.IsNullOrEmpty(prefix) && leaf.StartsWith(prefix, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        [Serializable]
        public struct PaletteEntry
        {
            [SerializeField] private string _name;
            [SerializeField] private Color _color;
            [Range(0f, 1f)][SerializeField] private float _smoothness;

            public PaletteEntry(string name, Color color, float smoothness)
            {
                _name = name;
                _color = color;
                _smoothness = smoothness;
            }

            public string Name => _name;
            public Color Color => _color;
            public float Smoothness => _smoothness;
        }

        [Serializable]
        public struct MaterialSwap
        {
            [SerializeField] private string _from;
            [SerializeField] private string _to;

            public MaterialSwap(string from, string to)
            {
                _from = from;
                _to = to;
            }

            /// <summary>Kaynak malzeme adı.</summary>
            public string From => _from;

            /// <summary>Palet adı.</summary>
            public string To => _to;
        }

        [Serializable]
        public struct PrefabRule
        {
            [SerializeField] private string _prefabPath;
            [SerializeField] private string _fromMaterial;
            [SerializeField] private string _partPrefix;
            [SerializeField] private string _to;

            public PrefabRule(string prefabPath, string fromMaterial, string partPrefix, string to)
            {
                _prefabPath = prefabPath;
                _fromMaterial = fromMaterial;
                _partPrefix = partPrefix;
                _to = to;
            }

            public string PrefabPath => _prefabPath;

            /// <summary>Boşsa her malzeme.</summary>
            public string FromMaterial => _fromMaterial;

            /// <summary>Boşsa her parça.</summary>
            public string PartPrefix => _partPrefix;

            public string To => _to;
        }

        [Serializable]
        public struct LightSpec
        {
            [SerializeField] private string _name;
            [SerializeField] private Color _color;
            [Min(0f)][SerializeField] private float _intensity;
            [SerializeField] private bool _softShadows;

            public LightSpec(string name, Color color, float intensity, bool softShadows)
            {
                _name = name;
                _color = color;
                _intensity = intensity;
                _softShadows = softShadows;
            }

            public string Name => _name;
            public Color Color => _color;
            public float Intensity => _intensity;
            public bool SoftShadows => _softShadows;
        }

        /// <summary>Bir odanın bir eşya seviyesindeki renk ayarı.</summary>
        [Serializable]
        public struct TierLook
        {
            [SerializeField] private string _room;
            [Range(1, 3)][SerializeField] private int _tier;
            [SerializeField] private float _exposure;
            [Range(-100f, 100f)][SerializeField] private float _contrast;
            [Range(-100f, 100f)][SerializeField] private float _saturation;
            [SerializeField] private Color _filter;

            public TierLook(string room, int tier, float exposure, float contrast, float saturation, Color filter)
            {
                _room = room;
                _tier = tier;
                _exposure = exposure;
                _contrast = contrast;
                _saturation = saturation;
                _filter = filter;
            }

            public string Room => _room;
            public int Tier => _tier;
            public float Exposure => _exposure;
            public float Contrast => _contrast;
            public float Saturation => _saturation;
            public Color Filter => _filter;
        }
    }
}
