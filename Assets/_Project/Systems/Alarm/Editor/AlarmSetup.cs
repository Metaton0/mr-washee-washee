using System.Collections.Generic;
using FishNet.Object;
using MrWashee.Shared;
using MrWashee.Venue.Editor;
using TMPro;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace MrWashee.Alarm.Editor
{
    /// <summary>
    /// Alarmı kurar (#164, docs/17 "Kurulum scriptleri"): malzemeler, <c>Prefabs/Alarm.prefab</c> (zil, örtüler, ikaz lambası,
    /// kırmızı ışık, sesler), metinler, müşterinin tişörtü ve Venue sahnesindeki yerleşim. Tekrar çalıştırılabilir: eski
    /// kurulumu silip yeniden kurar. Menü <c>MrWashee/Kurulum/Alarm</c>; kapalıyken
    /// <c>-executeMethod MrWashee.Alarm.Editor.AlarmSetup.Run</c>.
    /// </summary>
    public static class AlarmSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string ConfigPath = "Assets/_Project/Systems/Alarm/Data/AlarmConfig.asset";
        public const string RootName = "Alarm";
        private const string Prefabs = "Assets/_Project/Systems/Alarm/Prefabs/";
        private const string Models = "Assets/_Project/Systems/Venue/Art/Kit/Models/";
        private const string Sfx = "Assets/_Project/Audio/Sfx/";
        private const string Mixer = "Assets/_Project/Audio/MrWasheeMixer.mixer";
        private const string TurntablePrefab = "Assets/_Project/Audio/Prefabs/Audio_Turntable.prefab";
        private const string CustomerPrefab = "Assets/_Project/Systems/Customers/Prefabs/Customer.prefab";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        // Yerler (dünya). Masalar TableSlot_N çapalarıyla aynı: docs/25 ölçüleri.
        private static readonly Vector3[] Tables = { new Vector3(-1.8f, 0f, 17f), new Vector3(2f, 0f, 17.5f), new Vector3(0.6f, 0f, 20.3f) };

        private static readonly string[][] UiTexts =
        {
            new[] { "alarm.prompt.ring", "Gizli zile bas", "Press the secret bell" },
            new[] { "alarm.prompt.table", "Masayı ört", "Cover the table" },
            new[] { "alarm.prompt.bar", "Çamaşırları as", "Hang the laundry" },
            new[] { "alarm.prompt.money", "Parayı çamaşırla ört", "Bury the cash in laundry" }
        };

        private static readonly string[][] CustomerTexts =
        {
            new[] { "cop.inspect.ask", "Arkada ne var? Bir bakacağım.", "What's in the back? I'll take a look." },
            new[] { "cop.inspect.exposed.1", "Dur bakalım, bu ne?", "Hold on, what's this?" },
            new[] { "cop.inspect.exposed.2", "Bunu not alıyorum.", "I'm writing this down." },
            new[] { "cop.inspect.exposed.3", "Çamaşırhanede bunun ne işi var?", "What is this doing in a laundromat?" },
            new[] { "cop.inspect.hidden.1", "Hm. Çamaşır.", "Hm. Laundry." },
            new[] { "cop.inspect.hidden.2", "Yine çamaşır.", "More laundry." },
            new[] { "cop.inspect.hidden.3", "Güzel katlamışsınız.", "Nicely folded." },
            new[] { "cop.inspect.shelf", "Deterjan rafıymış.", "Just a shelf of detergent." },
            new[] { "cop.inspect.heard", "Bu rafın arkasından müzik geliyor.", "There's music coming from behind this shelf." },
            new[] { "cop.inspect.clean", "Şey… Kusura bakmayın, kolay gelsin.", "Er… Sorry to bother you. Carry on." },
            new[] { "cop.inspect.caught", "Bu iş burada bitmedi.", "This isn't over." }
        };

        [MenuItem("MrWashee/Kurulum/Alarm")]
        public static void Run()
        {
            CozyKitSetup.PrepareModels("Alarm_");
            var config = LoadOrCreateConfig();
            AddTexts(LocTables.UI, UiTexts);
            AddTexts(LocTables.Customers, CustomerTexts);
            GiveShirt();

            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            foreach (var old in scene.GetRootGameObjects())
            {
                if (old.name == RootName)
                {
                    Object.DestroyImmediate(old);
                }
            }

            var prefab = BuildPrefab(config);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = RootName;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[AlarmSetup] Tamam");
        }

        /// <summary>Yalnızca metinler; sahneye ve prefab'a dokunmaz.</summary>
        [MenuItem("MrWashee/Kurulum/Alarm metinleri")]
        public static void Texts()
        {
            AddTexts(LocTables.UI, UiTexts);
            AddTexts(LocTables.Customers, CustomerTexts);
            AssetDatabase.SaveAssets();
            Debug.Log("[AlarmSetup] Metinler tamam");
        }

        private static GameObject BuildPrefab(AlarmConfig config)
        {
            var root = new GameObject(RootName);
            try
            {
                root.AddComponent<NetworkObject>();
                var controller = root.AddComponent<AlarmController>();
                var spots = new List<AlarmSpot> { Cabinet(root.transform), Money(root.transform) };
                for (var i = 0; i < Tables.Length; i++)
                {
                    spots.Add(Table(root.transform, i));
                }

                spots.Add(Bar(root.transform));
                controller.Configure(config, spots.ToArray());
                Bell(root.transform, controller);
                View(root.transform, controller);
                if (!AssetDatabase.IsValidFolder(Prefabs.TrimEnd('/')))
                {
                    AssetDatabase.CreateFolder("Assets/_Project/Systems/Alarm", "Prefabs");
                }

                return PrefabUtility.SaveAsPrefabAsset(root, Prefabs + "Alarm.prefab");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static AlarmSpot Cabinet(Transform root)
        {
            var spot = Child(root, "Spot_Cabinet", new Vector3(3f, 0f, 14f), 0f);
            var marker = Marker(spot, new Vector3(0f, 2.55f, 0f), 1.2f);
            return Spot(spot, "venue.cabinet.close", null, default, default, null, marker, null,
                new Vector3(0f, 0f, -3.1f), new Vector3(0f, 1.2f, 0f), default);
        }

        private static AlarmSpot Money(Transform root)
        {
            var spot = Child(root, "Spot_Money", new Vector3(4.25f, 0f, 15.75f), 200f);
            Model(spot, "Alarm_Money", Vector3.zero, 0f, true);
            var cover = Model(spot, "Alarm_LaundryHeap", Vector3.zero, 0f, true);
            var area = Box(spot, new Vector3(0f, 0.45f, 0f), new Vector3(0.9f, 0.9f, 0.9f));
            return Spot(spot, "alarm.prompt.money", cover, new Vector3(0f, 1.3f, 0f), new Vector3(0.5f, 0.35f, 0.5f), area,
                Marker(spot, new Vector3(0f, 1.05f, 0f), 1f), Sound(spot, "Cloth_Drop", 0.8f, 9f), new Vector3(0.3f, 0f, 1.5f), new Vector3(0f, 0.5f, 0f), default);
        }

        private static AlarmSpot Table(Transform root, int index)
        {
            var spot = Child(root, "Spot_Table_" + (index + 1), Tables[index], 0f);
            var cover = Model(spot, "Alarm_TableCover", Vector3.zero, index == 1 ? 180f : 0f, true);
            var area = Box(spot, new Vector3(0f, 0.8f, 0f), new Vector3(1.95f, 0.75f, 1.7f));
            return Spot(spot, "alarm.prompt.table", cover, new Vector3(0f, 1.0f, 0f), new Vector3(0.75f, 0.35f, 0.75f), area,
                Marker(spot, new Vector3(0f, 1.35f, 0f), 1f), Sound(spot, "Cloth_Drop", 0.9f, 11f), new Vector3(0f, 0f, -1.6f), new Vector3(0f, 0.8f, 0f),
                new Vector4(0f, 0.68f, 0f, 0.3f));
        }

        private static AlarmSpot Bar(Transform root)
        {
            var spot = Child(root, "Spot_Bar", new Vector3(-4.4f, 0f, 24.12f), 180f);
            var cover = Model(spot, "Alarm_BarSheet", new Vector3(0f, 2.42f, 0f), 0f, true);
            var area = Box(spot, new Vector3(0f, 1.5f, 0f), new Vector3(2.9f, 1.7f, 0.35f));
            return Spot(spot, "alarm.prompt.bar", cover, new Vector3(0f, 0.05f, 0f), new Vector3(1f, 0.03f, 1f), area,
                Marker(spot, new Vector3(0f, 1.5f, 0.45f), 1.2f), Sound(spot, "Cloth_Drop", 0.9f, 11f), new Vector3(0f, 0f, 2.3f), new Vector3(0f, 1.6f, 0f), default);
        }

        private static void Bell(Transform root, AlarmController controller)
        {
            var bell = Child(root, "Bell", new Vector3(-2.93f, 0.86f, 1.75f), 270f);
            bell.gameObject.AddComponent<NetworkObject>();
            var duck = new GameObject("Duck").transform;
            duck.SetParent(bell, false);
            Model(duck, "Alarm_Duck", Vector3.zero, 0f, true);
            var area = Box(bell, new Vector3(0f, 0.1f, 0.02f), new Vector3(0.34f, 0.34f, 0.36f));
            area.isTrigger = true;
            bell.gameObject.AddComponent<AlarmBell>().Configure(controller, duck, Marker(bell, new Vector3(0f, 0.55f, 0.1f), 0.6f), Sound(bell, "Duck_Quack", 0.7f, 8f));
        }

        private static void View(Transform root, AlarmController controller)
        {
            var timers = new List<TextMeshPro>();
            var lights = new List<Light>();
            var lamps = new[]
            {
                Beacon(root, "Beacon_Casino", new Vector3(1.2f, 2.45f, 14.32f), 0f, 1.35f, timers),
                Beacon(root, "Beacon_Counter", new Vector3(-2.93f, 0.55f, 2.5f), 270f, 0.55f, timers)
            };
            lights.Add(RedLight(root, new Vector3(-1.2f, 2.5f, 17.2f), 7f, 9f));
            lights.Add(RedLight(root, new Vector3(2.4f, 2.5f, 19.6f), 7f, 9f));
            lights.Add(RedLight(root, new Vector3(-3.6f, 2.5f, 22.2f), 6f, 8f));
            lights.Add(RedLight(root, new Vector3(-3.35f, 0.75f, 2.1f), 0.35f, 1.6f));

            var turntable = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(TurntablePrefab), root);
            turntable.transform.localPosition = new Vector3(-3.4f, 1.2f, 22.9f);
            var sounds = Child(root, "Sounds", new Vector3(0.5f, 2.2f, 17.5f), 0f);
            root.gameObject.AddComponent<AlarmView>().Configure(controller, lights.ToArray(), lamps, timers.ToArray(),
                new[] { turntable.GetComponent<AudioSource>() }, Sound(sounds, "Alarm_Tick", 0.6f, 16f), Sound(sounds, "Alarm_Buzz", 0.8f, 22f));
        }

        private static Renderer Beacon(Transform root, string name, Vector3 position, float yaw, float scale, List<TextMeshPro> timers)
        {
            var beacon = Child(root, name, position, yaw);
            beacon.localScale = Vector3.one * scale;
            var model = Model(beacon, "Alarm_Beacon", Vector3.zero, 0f, false);
            var text = new GameObject("Timer").AddComponent<TextMeshPro>();
            text.transform.SetParent(beacon, false);
            text.transform.localPosition = new Vector3(0f, -0.02f, 0.079f);
            text.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            text.rectTransform.sizeDelta = new Vector2(0.5f, 0.22f);
            text.alignment = TextAlignmentOptions.Center;
            text.fontSize = 2f;
            text.fontStyle = FontStyles.Bold;
            text.color = new Color(1f, 0.16f, 0.1f);
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            if (font != null)
            {
                text.font = font;
            }

            timers.Add(text);
            return model.GetComponentInChildren<Renderer>();
        }

        private static Light RedLight(Transform root, Vector3 position, float intensity, float range)
        {
            var light = Child(root, "RedLight", position, 0f).gameObject.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.08f, 0.05f);
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            light.enabled = false; // AlarmView alarmda açar.
            return light;
        }

        private static AlarmSpot Spot(Transform spot, string prompt, Transform cover, Vector3 offset, Vector3 scale, BoxCollider area,
            GameObject marker, AudioSource sound, Vector3 lookFrom, Vector3 focus, Vector4 presence)
        {
            spot.gameObject.AddComponent<NetworkObject>();
            if (area != null)
            {
                area.isTrigger = true;
            }

            var component = spot.gameObject.AddComponent<AlarmSpot>();
            component.Configure(prompt, cover, offset, scale, area, marker, sound, lookFrom, focus, presence);
            return component;
        }

        private static GameObject Marker(Transform parent, Vector3 position, float scale)
        {
            var marker = new GameObject("Marker");
            marker.transform.SetParent(parent, false);
            marker.transform.localPosition = position;
            marker.transform.localScale = Vector3.one * scale;
            Model(marker.transform, "Alarm_Marker", Vector3.zero, 0f, false);
            marker.AddComponent<AlarmMarker>();
            marker.SetActive(false);
            return marker;
        }

        private static AudioSource Sound(Transform parent, string clip, float volume, float range)
        {
            var go = new GameObject("Sfx_" + clip);
            go.transform.SetParent(parent, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + clip + ".wav");
            if (source.clip == null)
            {
                Debug.LogError("[AlarmSetup] Ses yok: " + clip);
            }

            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 1.5f;
            source.maxDistance = range;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.volume = volume;
            source.outputAudioMixerGroup = AssetDatabase.LoadAssetAtPath<AudioMixer>(Mixer).FindMatchingGroups("Sfx")[0];
            return source;
        }

        private static Transform Child(Transform root, string name, Vector3 position, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.localPosition = position;
            t.localRotation = Quaternion.Euler(0f, yaw, 0f);
            return t;
        }

        private static BoxCollider Box(Transform owner, Vector3 center, Vector3 size)
        {
            var box = owner.gameObject.AddComponent<BoxCollider>();
            box.center = center;
            box.size = size;
            return box;
        }

        /// <summary>Model bir ara nesnenin altına konur: FBX kökünün kendi dönüşü bozulmaz, örtü ölçeklenebilir.</summary>
        private static Transform Model(Transform parent, string model, Vector3 position, float yaw, bool shadows)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Models + model + ".fbx");
            if (asset == null)
            {
                Debug.LogError("[AlarmSetup] Model yok: " + model);
                return null;
            }

            var pivot = new GameObject(model).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            pivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, pivot);
            foreach (var r in instance.GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            return pivot;
        }

        private static AlarmConfig LoadOrCreateConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<AlarmConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<AlarmConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            return config;
        }

        private static void GiveShirt()
        {
            var root = PrefabUtility.LoadPrefabContents(CustomerPrefab);
            try
            {
                var seat = new SerializedObject(root.GetComponent<MrWashee.Customers.CustomerSeatPose>());
                seat.FindProperty("_shirtModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "Alarm_Shirt.fbx");
                seat.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, CustomerPrefab);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void AddTexts(string tableName, string[][] texts)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(tableName);
            foreach (var row in texts)
            {
                if (collection.SharedData.GetEntry(row[0]) == null)
                {
                    collection.SharedData.AddKey(row[0]);
                }

                foreach (var table in collection.StringTables)
                {
                    if (string.IsNullOrEmpty(table.GetEntry(row[0])?.Value))
                    {
                        table.AddEntry(row[0], table.LocaleIdentifier.Code == "tr" ? row[1] : row[2]);
                    }

                    EditorUtility.SetDirty(table);
                }
            }

            EditorUtility.SetDirty(collection.SharedData);
        }
    }
}
