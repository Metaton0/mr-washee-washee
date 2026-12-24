using FishNet.Object;
using MrWashee.Shared;
using UnityEditor;
using UnityEditor.Localization;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Elektrik kesintisini kurar (docs/30, öneri): depodaki sigorta kutusu, karanlık Volume'u, sesleri, metni ve Venue
    /// sahnesindeki yerleşimi. Işık ayarına ve pişmiş ışığa dokunmaz. Tekrar çalıştırılabilir. Menü
    /// <c>MrWashee/Kurulum/Elektrik</c>; kapalıyken <c>-executeMethod MrWashee.Venue.Editor.PowerSetup.Run</c>.
    /// </summary>
    public static class PowerSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string RootName = "Power";
        public const string PrefabPath = "Assets/_Project/Systems/Venue/Prefabs/Power.prefab";
        private const string ConfigPath = "Assets/_Project/Systems/Venue/Data/PowerConfig.asset";
        private const string ProfilePath = "Assets/_Project/Systems/Venue/Data/PowerOutProfile.asset";
        private const string Models = "Assets/_Project/Systems/Venue/Art/Kit/Models/";
        private const string Sfx = "Assets/_Project/Audio/Sfx/";
        private const string Mixer = "Assets/_Project/Audio/MrWasheeMixer.mixer";

        // Deponun sağ duvarı, çuvallarla tel sepetin arası.
        private static readonly Vector3 BoxPosition = new Vector3(5.985f, 1.15f, 11.7f);
        private const float BoxYaw = 270f;

        [MenuItem("MrWashee/Kurulum/Elektrik")]
        public static void Run()
        {
            CozyKitSetup.PrepareModels("Power_");
            AddText("venue.prompt.fuse", "Sigortayı kaldır", "Flip the breaker");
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

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(BuildPrefab(), scene);
            instance.name = RootName;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            EditorApplication.ExecuteMenuItem("Tools/Fish-Networking/Utility/Refresh Default Prefabs");
            Debug.Log("[PowerSetup] Tamam");
        }

        private static GameObject BuildPrefab()
        {
            var root = new GameObject(RootName);
            try
            {
                var dark = Dark(root.transform);
                var box = new GameObject("FuseBox").transform;
                box.SetParent(root.transform, false);
                box.localPosition = BoxPosition;
                box.localRotation = Quaternion.Euler(0f, BoxYaw, 0f);
                box.gameObject.AddComponent<NetworkObject>();
                Model(box, "Power_FuseBox", Vector3.zero);
                var lever = Model(box, "Power_FuseLever", new Vector3(0f, 0.38f, 0.125f));

                var lamp = new GameObject("Lamp").AddComponent<Light>();
                lamp.transform.SetParent(box, false);
                lamp.transform.localPosition = new Vector3(0f, 0.14f, 0.3f);
                lamp.type = LightType.Point;
                lamp.color = new Color(1f, 0.14f, 0.06f);
                lamp.range = 5f;
                lamp.shadows = LightShadows.None;
                lamp.lightmapBakeType = LightmapBakeType.Realtime;
                lamp.enabled = false;

                var area = box.gameObject.AddComponent<BoxCollider>();
                area.isTrigger = true;
                area.center = new Vector3(0f, 0.31f, 0.1f);
                area.size = new Vector3(0.6f, 0.75f, 0.4f);
                box.gameObject.AddComponent<PowerController>().Configure(Asset<PowerConfig>(ConfigPath), dark, lever, lamp,
                    Sound(box, "Power_Down", 0.9f, 40f), Sound(box, "Power_Up", 0.9f, 40f));
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Kapalı alanı kaplar; kesintide ağırlığı açılır. Sokak aydınlık kalır.</summary>
        private static Volume Dark(Transform root)
        {
            var go = new GameObject("Dark") { layer = VenueCameraStyle.LightVolumeLayer };
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 2f, 12.6f);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(12.4f, 5f, 24.8f);
            var volume = go.AddComponent<Volume>();
            volume.isGlobal = false;
            volume.blendDistance = 0.6f;
            volume.priority = 50f;
            volume.weight = 0f;
            volume.enabled = false;
            volume.sharedProfile = Profile();
            return volume;
        }

        private static VolumeProfile Profile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile != null)
            {
                return profile;
            }

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            var color = profile.Add<ColorAdjustments>();
            color.postExposure.Override(-2.2f);
            color.colorFilter.Override(new Color(0.62f, 0.74f, 1f));
            color.saturation.Override(-30f);
            AssetDatabase.AddObjectToAsset(color, profile);
            var bloom = profile.Add<Bloom>();
            bloom.intensity.Override(0.1f);
            AssetDatabase.AddObjectToAsset(bloom, profile);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static Transform Model(Transform parent, string model, Vector3 position)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Models + model + ".fbx");
            if (asset == null)
            {
                Debug.LogError("[PowerSetup] Model yok: " + model);
                return null;
            }

            var pivot = new GameObject(model).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            PrefabUtility.InstantiatePrefab(asset, pivot);
            return pivot;
        }

        private static AudioSource Sound(Transform parent, string clip, float volume, float range)
        {
            var go = new GameObject("Sfx_" + clip);
            go.transform.SetParent(parent, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = AssetDatabase.LoadAssetAtPath<AudioClip>(Sfx + clip + ".wav");
            if (source.clip == null)
            {
                Debug.LogError("[PowerSetup] Ses yok: " + clip);
            }

            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.minDistance = 3f;
            source.maxDistance = range;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.volume = volume;
            source.outputAudioMixerGroup = AssetDatabase.LoadAssetAtPath<AudioMixer>(Mixer).FindMatchingGroups("Sfx")[0];
            return source;
        }

        private static T Asset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static void AddText(string key, string turkish, string english)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(LocTables.UI);
            if (collection.SharedData.GetEntry(key) == null)
            {
                collection.SharedData.AddKey(key);
            }

            foreach (var table in collection.StringTables)
            {
                if (table.GetEntry(key) == null)
                {
                    table.AddEntry(key, table.LocaleIdentifier.Code == "tr" ? turkish : english);
                }

                EditorUtility.SetDirty(table);
            }

            EditorUtility.SetDirty(collection.SharedData);
        }
    }
}
