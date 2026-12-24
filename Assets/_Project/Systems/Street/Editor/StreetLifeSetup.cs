using System;
using System.Collections.Generic;
using System.IO;
using MrWashee.Characters;
using MrWashee.Venue;
using MrWashee.Venue.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;

namespace MrWashee.Street.Editor
{
    /// <summary>
    /// Canlı sokağı kurar (#191): malzemeler, araç ve yaya prefab'ları, yollar (<see cref="StreetMap"/>), mahallenin tamamı
    /// (<c>StreetLife.prefab</c>) ve onun Laundromat prefab'ına yerleşmesi. Yerleşimin tek kaynağı
    /// <c>Data/street_layout.json</c>. Tekrar çalıştırılabilir; ışık pişirmez, sahneye dokunmaz. Önce "Sokak ve Cephe" çalışmalı.
    /// </summary>
    public static class StreetLifeSetup
    {
        public const string Folder = "Assets/_Project/Systems/Street";
        public const string LayoutPath = Folder + "/Data/street_layout.json";
        public const string ConfigPath = Folder + "/Data/StreetLifeConfig.asset";
        public const string MapPath = Folder + "/Data/StreetMap.asset";
        public const string PrefabFolder = Folder + "/Prefabs";
        public const string StreetPath = PrefabFolder + "/StreetLife.prefab";
        public const string PedestrianPath = PrefabFolder + "/StreetPedestrian.prefab";
        public const string InstanceName = "StreetLife";
        public const string BoundsName = "Street_Bounds";
        public const string EnginePath = Folder + "/Art/Audio/Street_Engine.wav";
        public const string AmbiencePath = Folder + "/Art/Audio/Street_Ambience.wav";
        public const string AmbienceName = "Street_Ambience";
        private const string MixerPath = "Assets/_Project/Audio/MrWasheeMixer.mixer";
        private const string MaterialsPath = CozyKitSetup.KitFolder + "/street_materials.json";
        private const string ModelPrefix = "Str_";
        private const string CharacterSetPath = "Assets/_Project/Systems/Characters/Data/CharacterSet.asset";
        private const string PaintSlot = "Kit_StrCarPaint";
        private const float WheelModelRadius = 0.33f;
        private const float WheelInset = 0.11f;
        private static readonly float[] AmbienceSpots = { -18f, 0f, 18f };

        /// <summary>Eski sokak zemininin collider'ı kaldırımın kenarında biter; yol 12 cm aşağıdadır.</summary>
        private const float CurbZ = -5.2f;

        /// <summary>Araç: model, ölçüler (Blender'daki street_build.py ile aynı) ve yakışan boyalar.</summary>
        private static readonly (CarKind kind, string[] paints, float height)[] Vehicles =
        {
            (new CarKind { id = "Taxi", length = 4.15f, width = 1.72f, rearAxle = -1.24f, frontAxle = 1.27f, wheelRadius = 0.33f, weight = 1f }, new[] { "Taxi" }, 1.45f),
            (new CarKind { id = "Sedan", length = 4.25f, width = 1.70f, rearAxle = -1.26f, frontAxle = 1.30f, wheelRadius = 0.34f, weight = 1.4f }, new[] { "Teal", "Plum", "Blue", "Cream" }, 1.4f),
            (new CarKind { id = "Hatch", length = 3.45f, width = 1.60f, rearAxle = -1.05f, frontAxle = 1.10f, wheelRadius = 0.31f, weight = 1.4f }, new[] { "Red", "Olive", "Cream", "Blue" }, 1.4f),
            (new CarKind { id = "Van", length = 4.35f, width = 1.80f, rearAxle = -1.30f, frontAxle = 1.42f, wheelRadius = 0.34f, large = true, weight = 0.8f }, new[] { "Cream", "Blue", "Olive" }, 1.9f),
            (new CarKind { id = "Minibus", length = 5.15f, width = 1.94f, rearAxle = -1.55f, frontAxle = 1.62f, wheelRadius = 0.36f, large = true, weight = 0.8f }, new[] { "Cream", "Teal", "Red" }, 2.2f)
        };

        public static string VehiclePath(string id) => $"{PrefabFolder}/Vehicle_{id}.prefab";

        [MenuItem("MrWashee/Kurulum/Canlı Sokak")]
        public static void Run()
        {
            CheckFacadeIsNew();
            if (!AssetDatabase.IsValidFolder(PrefabFolder))
            {
                AssetDatabase.CreateFolder(Folder, "Prefabs");
            }

            var materials = CozyKitSetup.PrepareExtraModels(MaterialsPath, ModelPrefix);
            var layout = JsonUtility.FromJson<StreetLayout>(File.ReadAllText(LayoutPath));
            var config = EnsureConfig();
            var map = EnsureMap(layout);
            var vehicles = new StreetVehicle[Vehicles.Length];
            for (var i = 0; i < Vehicles.Length; i++)
            {
                vehicles[i] = SaveVehicle(i, materials);
            }

            config.SetPrefabs(vehicles, SavePedestrian());
            EditorUtility.SetDirty(config);
            SaveStreet(layout, config, map, materials);
            PlaceInLaundromat();
            AssetDatabase.SaveAssets();
            Debug.Log($"[StreetLifeSetup] Tamam: {layout.pieces.Length} parça, {Triangles(AssetDatabase.LoadAssetAtPath<GameObject>(StreetPath)):N0} üçgen (hareketliler hariç)");
        }

        /// <summary>Bir prefab'ın görünen üçgenleri (test ve kurulum raporu).</summary>
        public static int Triangles(GameObject prefab)
        {
            var total = 0;
            foreach (var filter in prefab.GetComponentsInChildren<MeshFilter>(true))
            {
                for (var i = 0; filter.sharedMesh != null && i < filter.sharedMesh.subMeshCount; i++)
                {
                    total += (int)(filter.sharedMesh.GetIndexCount(i) / 3);
                }
            }

            return total;
        }

        private static void CheckFacadeIsNew()
        {
            var laundromat = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.RoomPrefabPath(KitRoom.Laundromat));
            var scenery = laundromat.transform.Find(StreetSetup.RootName);
            if (scenery == null || scenery.Find("Ext_Ground") != null)
            {
                throw new InvalidOperationException("Önce MrWashee/Kurulum/Sokak ve Cephe çalıştır: eski yol ve karşı binalar yenisiyle iç içe girer.");
            }
        }

        // ---- Veri ----

        private static StreetLifeConfig EnsureConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<StreetLifeConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<StreetLifeConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            // Elle ayarlanan sayılar korunur; araç listesi yalnızca eksikse doldurulur.
            if (config.Cars.Length != Vehicles.Length)
            {
                config.SetCars(Array.ConvertAll(Vehicles, v => v.kind));
                EditorUtility.SetDirty(config);
            }

            return config;
        }

        private static StreetMap EnsureMap(StreetLayout layout)
        {
            var map = AssetDatabase.LoadAssetAtPath<StreetMap>(MapPath);
            if (map == null)
            {
                map = ScriptableObject.CreateInstance<StreetMap>();
                AssetDatabase.CreateAsset(map, MapPath);
            }

            map.Set(layout);
            EditorUtility.SetDirty(map);
            return map;
        }

        // ---- Araçlar ----

        private static AudioMixerGroup EngineGroup() =>
            AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath).FindMatchingGroups("Master/Ambience")[0];

        private static StreetVehicle SaveVehicle(int index, Dictionary<string, Material> materials)
        {
            var (kind, paints, height) = Vehicles[index];
            var root = new GameObject("Vehicle_" + kind.id);
            try
            {
                var body = BuildCar(root.transform, kind, out var wheels);
                var solid = AddBox(root, kind.width, height, kind.length);
                solid.enabled = false;
                var engine = root.AddComponent<AudioSource>();
                engine.playOnAwake = true;
                engine.loop = true;
                engine.spatialBlend = 1f;
                engine.rolloffMode = AudioRolloffMode.Linear;
                engine.minDistance = 3f;
                engine.maxDistance = 26f;
                engine.dopplerLevel = 0.3f;
                engine.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(EnginePath);
                engine.outputAudioMixerGroup = EngineGroup();
                engine.enabled = false;

                var paint = Slots(body, PaintSlot);
                if (paint.Length != 1)
                {
                    throw new InvalidOperationException($"{kind.id}: {PaintSlot} yuvası {paint.Length} tane");
                }

                root.AddComponent<StreetVehicle>().Configure(body, wheels, paint[0].Renderer, paint[0].Index,
                    Array.ConvertAll(paints, p => materials["Kit_StrPaint" + p]), Slots(body, "Kit_StrHeadLight"), Slots(body, "Kit_StrTailLight"), solid, engine);
                PrefabUtility.SaveAsPrefabAsset(root, VehiclePath(kind.id));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(VehiclePath(kind.id)).GetComponent<StreetVehicle>();
        }

        /// <summary>Gövde ve dört teker; ön tekerler listede önce.</summary>
        private static Transform BuildCar(Transform root, CarKind kind, out Transform[] wheels)
        {
            var body = Child(root, "Body");
            Model("Str_Car" + kind.id, body, true);
            wheels = new Transform[4];
            for (var i = 0; i < 4; i++)
            {
                var left = i % 2 == 0;
                var pivot = Child(root, "Wheel_" + (i < 2 ? "F" : "R") + (left ? "L" : "R"));
                pivot.localPosition = new Vector3((kind.width * 0.5f - WheelInset) * (left ? -1f : 1f), kind.wheelRadius, i < 2 ? kind.frontAxle : kind.rearAxle);
                var side = Child(Child(pivot, "Spin"), "Side");
                side.localRotation = Quaternion.Euler(0f, left ? 0f : 180f, 0f); // Jant modelde -X yüzündedir.
                side.localScale = Vector3.one * (kind.wheelRadius / WheelModelRadius);
                Model("Str_Wheel", side, false);
                wheels[i] = pivot;
            }

            return body;
        }

        private static GlowSlot[] Slots(Transform root, string material)
        {
            var slots = new List<GlowSlot>();
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                for (var i = 0; i < r.sharedMaterials.Length; i++)
                {
                    if (r.sharedMaterials[i] != null && r.sharedMaterials[i].name == material)
                    {
                        slots.Add(new GlowSlot(r, i));
                    }
                }
            }

            return slots.ToArray();
        }

        // ---- Yaya ----

        private static StreetPedestrian SavePedestrian()
        {
            var set = AssetDatabase.LoadAssetAtPath<CharacterSet>(CharacterSetPath);
            if (set == null)
            {
                throw new InvalidOperationException("CharacterSet yok: " + CharacterSetPath);
            }

            var root = new GameObject("StreetPedestrian");
            try
            {
                var anchor = Child(root.transform, "Anchor");
                // CharacterView oturmayı bu adlardaki boş parçalardan okur (müşteri prefab'ındaki gövde yerine).
                var pelvis = Child(root.transform, "Pelvis");
                pelvis.localPosition = new Vector3(0f, 0.9f, 0f);
                var thighs = new[] { Child(pelvis, "LegL"), Child(pelvis, "LegR") };
                var phone = Child(root.transform, "Phone");
                Model("Str_Phone", phone, false);
                var view = root.AddComponent<CharacterView>();
                view.Configure(set, string.Empty, anchor, null);
                root.AddComponent<StreetPedestrian>().Configure(view, thighs, phone);
                PrefabUtility.SaveAsPrefabAsset(root, PedestrianPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(PedestrianPath).GetComponent<StreetPedestrian>();
        }

        // ---- Mahalle ----

        private static void SaveStreet(StreetLayout layout, StreetLifeConfig config, StreetMap map,
            Dictionary<string, Material> materials)
        {
            var root = new GameObject(InstanceName);
            try
            {
                var scenery = Child(root.transform, "Scenery");
                foreach (var piece in layout.pieces)
                {
                    var pivot = Child(scenery, piece.model);
                    pivot.localPosition = new Vector3(piece.x, piece.y, piece.z);
                    pivot.localRotation = Quaternion.Euler(0f, piece.yaw, 0f);
                    pivot.localScale = new Vector3(piece.scaleX, 1f, 1f);
                    Model(piece.model, pivot, piece.shadow);
                    if (piece.solidW > 0f)
                    {
                        AddBox(pivot.gameObject, piece.solidW, piece.solidH, piece.solidD);
                    }

                    MakeStatic(pivot);
                }

                var parked = Child(root.transform, "Parked");
                foreach (var car in layout.parked)
                {
                    var (kind, _, height) = Array.Find(Vehicles, v => v.kind.id == car.vehicle);
                    var pivot = Child(parked, car.vehicle);
                    pivot.localPosition = new Vector3(car.x, map.RoadHeight, car.z);
                    pivot.localRotation = Quaternion.Euler(0f, car.yaw, 0f);
                    var body = BuildCar(pivot, kind, out _);
                    foreach (var slot in Slots(body, PaintSlot))
                    {
                        var shared = slot.Renderer.sharedMaterials;
                        shared[slot.Index] = materials["Kit_StrPaint" + car.paint];
                        slot.Renderer.sharedMaterials = shared;
                    }

                    AddBox(pivot.gameObject, kind.width, height, kind.length);
                    MakeStatic(pivot);
                }

                var signals = new TrafficLightView[layout.lights.Length];
                for (var i = 0; i < signals.Length; i++)
                {
                    signals[i] = AddSignal(root.transform, layout.lights[i], materials);
                }

                var bounds = Child(root.transform, BoundsName);
                foreach (var floor in layout.floors)
                {
                    AddArea(bounds, "Floor_", floor);
                }

                foreach (var wall in layout.walls)
                {
                    AddArea(bounds, "Wall_", wall);
                }

                var ambience = Child(root.transform, AmbienceName);
                foreach (var x in AmbienceSpots)
                {
                    AddAmbience(ambience, x);
                }

                root.AddComponent<StreetDirector>().Configure(config, map, signals);
                PrefabUtility.SaveAsPrefabAsset(root, StreetPath);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// Sokağın iki ucunda ve ortasında aynı kayıt aynı anda çalar: yürürken ses kopmaz. Dükkanda kapıya
        /// yakınken hafif duyulur, gazinoya ulaşmaz.
        /// </summary>
        private static void AddAmbience(Transform parent, float x)
        {
            var spot = Child(parent, "Spot");
            spot.localPosition = new Vector3(x, 4f, -13f);
            var source = spot.gameObject.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AmbiencePath);
            source.playOnAwake = true;
            source.loop = true;
            source.volume = 0.45f;
            source.spatialBlend = 1f;
            source.spread = 180f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 10f;
            source.maxDistance = 21f;
            source.outputAudioMixerGroup = EngineGroup();
        }

        private static TrafficLightView AddSignal(Transform root, SignalHead head, Dictionary<string, Material> materials)
        {
            var pivot = Child(root, "TrafficLight_" + head.signal);
            pivot.localPosition = new Vector3(head.x, 0f, head.z);
            pivot.localRotation = Quaternion.Euler(0f, head.yaw, 0f);
            Model("Str_TrafficLight", pivot, true);
            AddBox(pivot.gameObject, 0.24f, 3.4f, 0.24f);
            var view = pivot.gameObject.AddComponent<TrafficLightView>();
            view.Configure(head.signal, Lamp("Red"), Lamp("Amber"), Lamp("Green"), Glow("Red"), Glow("Amber"), Glow("Green"));
            return view;

            GlowSlot Lamp(string color)
            {
                var slots = Slots(pivot, "Kit_StrSignal" + color);
                return slots.Length == 1 ? slots[0] : throw new InvalidOperationException("Trafik ışığında yuva yok: " + color);
            }

            Color Glow(string color) => materials["Kit_StrSignal" + color].GetColor("_EmissionColor");
        }

        // ---- Laundromat ----

        private static void PlaceInLaundromat()
        {
            var path = CozyKitSetup.RoomPrefabPath(KitRoom.Laundromat);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                if (root.transform.Find(InstanceName) == null)
                {
                    var street = AssetDatabase.LoadAssetAtPath<GameObject>(StreetPath);
                    ((GameObject)PrefabUtility.InstantiatePrefab(street, root.transform)).name = InstanceName;
                }

                // Eski sınırlar kapalı kalır; yenileri mahallenin çevresindedir.
                root.transform.Find(StreetSetup.LimitsName).gameObject.SetActive(false);
                var old = root.transform.Find("Shell/Street");
                var renderer = old.GetComponent<MeshRenderer>();
                renderer.enabled = false;
                TrimToCurb(old.GetComponent<BoxCollider>(), renderer.bounds);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Greybox sokak kutusu asfaltın 12 cm üstünde görünmez bir kat bırakmasın.</summary>
        private static void TrimToCurb(BoxCollider box, Bounds world)
        {
            var min = box.transform.InverseTransformPoint(new Vector3(world.min.x, world.min.y, CurbZ));
            var max = box.transform.InverseTransformPoint(world.max);
            box.center = (min + max) * 0.5f;
            box.size = new Vector3(Mathf.Abs(max.x - min.x), Mathf.Abs(max.y - min.y), Mathf.Abs(max.z - min.z));
        }

        // ---- Yardımcılar ----

        private static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        /// <summary>FBX kökünün kendi dönüşü bozulmasın diye boş üst nesnenin altına konur.</summary>
        private static void Model(string model, Transform pivot, bool shadow)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath(model));
            if (asset == null)
            {
                throw new InvalidOperationException("Model yok: " + model + " (Art/Kit/~Source/street_build.py çalıştır)");
            }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, pivot);
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.receiveGI = ReceiveGI.LightProbes;
                r.lightProbeUsage = LightProbeUsage.Off; // Prob yalnızca içeride var; dışarısı gökyüzünden aydınlanır.
                r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }

        /// <summary>Paylaşılan malzemeli durgun parçalar birleşir; lightmap'e girmez.</summary>
        private static void MakeStatic(Transform root)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            }
        }

        private static BoxCollider AddBox(GameObject go, float width, float height, float depth)
        {
            var box = go.AddComponent<BoxCollider>();
            box.center = new Vector3(0f, height * 0.5f, 0f);
            box.size = new Vector3(width, height, depth);
            return box;
        }

        private static void AddArea(Transform parent, string prefix, StreetRect area)
        {
            var t = Child(parent, prefix + area.name);
            t.localPosition = new Vector3(area.x, (area.bottom + area.top) * 0.5f, area.z);
            t.gameObject.AddComponent<BoxCollider>().size = new Vector3(area.sizeX, area.top - area.bottom, area.sizeZ);
        }
    }
}
