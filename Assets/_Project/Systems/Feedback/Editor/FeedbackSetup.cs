using System.Collections.Generic;
using System.IO;
using System.Linq;
using FishNet.Object;
using MrWashee.Audio;
using MrWashee.Venue.Editor;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace MrWashee.Feedback.Editor
{
    /// <summary>
    /// Ses ve his katmanını kurar (docs/17 "Kurulum scriptleri"): ses bankası, sinyal tablosu, parçacıklar, para yazıları,
    /// <c>Prefabs/Feedback.prefab</c>, tezgah radyosu, pikap ve makine uğultusu, Venue sahnesindeki yerleşim. Tekrar
    /// çalıştırılabilir. Var olan bankadaki seviyeler korunur. Menü <c>MrWashee/Kurulum/Ses ve his</c>; kapalıyken
    /// <c>-executeMethod MrWashee.Feedback.Editor.FeedbackSetup.Run</c>.
    /// </summary>
    public static class FeedbackSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string BankPath = "Assets/_Project/Audio/Sfx/SfxBank.asset";
        public const string ConfigPath = "Assets/_Project/Systems/Feedback/Data/FeedbackConfig.asset";
        public const string PrefabPath = "Assets/_Project/Systems/Feedback/Prefabs/Feedback.prefab";
        public const string RootName = "Feedback";
        private const string Art = "Assets/_Project/Systems/Feedback/Art/";
        private const string Models = "Assets/_Project/Systems/Venue/Art/Kit/Models/";
        private const string SfxFolder = "Assets/_Project/Audio/Sfx/";
        private const string AudioPrefabs = "Assets/_Project/Audio/Prefabs/";
        private const string Mixer = "Assets/_Project/Audio/MrWasheeMixer.mixer";
        private const string FontPath = "Assets/_Project/Shared/Localization/Fonts/NotoSans-Regular SDF.asset";

        // Ad, dosya öneki, seviye, perde payı, uzaklık (m; 0 = arayüz). Yeni ses buraya bir satır.
        private static readonly (string id, string file, float volume, float pitch, float range)[] Sounds =
        {
            ("step_tile", "Step_Tile", 0.32f, 0.08f, 11f), ("step_carpet", "Step_Carpet", 0.34f, 0.08f, 8f),
            ("door_bell", "Door_Bell", 0.55f, 0.02f, 18f), ("till", "Till", 0.6f, 0.03f, 16f), ("cash_dirty", "Cash_Dirty", 0.5f, 0.08f, 14f),
            ("money_lost", "Money_Lost", 0.7f, 0.02f, 25f), ("machine_start", "Machine_Start", 0.6f, 0.05f, 12f),
            ("machine_done", "Machine_Done", 0.5f, 0.01f, 18f), ("machine_break", "Machine_Break", 0.8f, 0.05f, 24f),
            ("repair", "Repair", 0.6f, 0.04f, 12f), ("glass_break", "Glass_Break", 0.8f, 0.08f, 22f), ("wood_break", "Wood_Break", 0.8f, 0.08f, 22f),
            ("punch", "Punch", 0.9f, 0.1f, 20f), ("body_fall", "Body_Fall", 0.85f, 0.08f, 18f), ("whistle", "Slide_Whistle", 0.3f, 0.08f, 16f),
            ("swing", "Swing", 0.45f, 0.1f, 8f), ("gang_knock", "Gang_Knock", 0.9f, 0f, 30f), ("fight_start", "Fight_Start", 0.8f, 0f, 40f),
            ("card", "Card", 0.4f, 0.08f, 8f), ("chips", "Chips", 0.5f, 0.08f, 10f), ("pour", "Pour", 0.55f, 0.05f, 10f),
            ("clink", "Clink", 0.4f, 0.05f, 10f), ("ui_click", "Ui_Click", 0.5f, 0.04f, 0f), ("day_open", "Day_Open", 0.6f, 0f, 40f),
            ("day_close", "Day_Close", 0.6f, 0f, 40f), ("caught", "Caught", 0.7f, 0f, 30f), ("cabinet", "Cabinet", 0.6f, 0.04f, 14f),
            ("purr", "Purr", 0.6f, 0.05f, 8f), ("babble", "Babble", 0.42f, 0.03f, 10f), ("win", "Crowd_Win", 0.45f, 0.06f, 14f),
            ("lose", "Crowd_Lose", 0.32f, 0.06f, 12f), ("day_ask", "Door_Bell", 0.8f, 0f, 40f),
            ("wedding", "Wedding_Horns", 0.6f, 0f, 45f), ("fans", "Fans_Cheer", 0.55f, 0f, 45f)
        };

        // Sinyal → ses, parçacık, sayı, yükseklik.
        private static readonly (FeedbackCue cue, string sound, Burst burst, int count, float height)[] Cues =
        {
            (FeedbackCue.CustomerEntered, "door_bell", Burst.None, 0, 2.1f), (FeedbackCue.CleanIncome, "till", Burst.Coins, 8, 0.25f),
            (FeedbackCue.DirtyIncome, "cash_dirty", Burst.Bills, 7, 0.75f), (FeedbackCue.MoneyLost, "money_lost", Burst.Bills, 10, 0.25f),
            (FeedbackCue.MachineStarted, "machine_start", Burst.None, 0, 0.8f), (FeedbackCue.MachineDone, "machine_done", Burst.Sparkle, 10, 1f),
            (FeedbackCue.MachineBroke, "machine_break", Burst.Smoke, 18, 0.9f), (FeedbackCue.MachineRepaired, "repair", Burst.Sparkle, 14, 0.9f),
            (FeedbackCue.PropBroke, "wood_break", Burst.Dust, 12, 0.4f), (FeedbackCue.GangArrived, "gang_knock", Burst.None, 0, 1.2f),
            (FeedbackCue.FightStarted, "fight_start", Burst.None, 0, 1f), (FeedbackCue.PlayerDown, "body_fall", Burst.Stars, 12, 1f),
            (FeedbackCue.DayOpened, "day_open", Burst.None, 0, 1.5f), (FeedbackCue.DayClosed, "day_close", Burst.None, 0, 1.5f),
            (FeedbackCue.CheaterCaught, "caught", Burst.Stars, 12, 1.7f), (FeedbackCue.DrinkServed, "pour", Burst.Sparkle, 5, 1.1f),
            (FeedbackCue.CatPurred, "purr", Burst.Sparkle, 6, 0.4f), (FeedbackCue.DayEndAsked, "day_ask", Burst.None, 0, 0.4f),
            (FeedbackCue.WeddingArrived, "wedding", Burst.Sparkle, 16, 2f), (FeedbackCue.CelebrityArrived, "fans", Burst.Stars, 16, 2f)
        };

        [MenuItem("MrWashee/Kurulum/Ses ve his")]
        public static void Run()
        {
            CozyKitSetup.PrepareModels("Audio_");
            var bank = BuildBank();
            var config = BuildConfig();
            Dress("Audio_Turntable", "Audio_Turntable");
            Dress("Audio_CounterRadio", "Audio_Radio");

            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            foreach (var old in scene.GetRootGameObjects().Where(g => g.name == RootName))
            {
                Object.DestroyImmediate(old);
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(BuildPrefab(bank, config), scene);
            instance.name = RootName;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            // Yeni ağ prefab'ının kimliği (AssetPathHash) ancak liste yenilenince yazılır.
            EditorApplication.ExecuteMenuItem("Tools/Fish-Networking/Utility/Refresh Default Prefabs");
            Debug.Log("[FeedbackSetup] Tamam: " + bank.Entries.Count + " ses");
        }

        private static SfxBank BuildBank()
        {
            var clips = AssetDatabase.FindAssets("t:AudioClip", new[] { SfxFolder.TrimEnd('/') }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p, System.StringComparer.Ordinal).ToArray();
            var bank = LoadOrCreate<SfxBank>(BankPath);
            var entries = new List<SfxBank.Entry>();
            foreach (var sound in Sounds)
            {
                var found = clips.Where(p => Path.GetFileNameWithoutExtension(p) == sound.file || Path.GetFileName(p).StartsWith(sound.file + "_", System.StringComparison.Ordinal)
                    && char.IsDigit(Path.GetFileNameWithoutExtension(p).Last())).Select(AssetDatabase.LoadAssetAtPath<AudioClip>).ToArray();
                if (found.Length == 0)
                {
                    Debug.LogError("[FeedbackSetup] Ses yok: " + sound.file);
                }

                if (bank.TryGet(sound.id, out var entry))
                {
                    entry.Clips = found; // Seviyeler elle ayarlanmış olabilir.
                }
                else
                {
                    entry = new SfxBank.Entry { Id = sound.id, Clips = found, Volume = sound.volume, PitchSpread = sound.pitch, Range = sound.range };
                }

                entries.Add(entry);
            }

            bank.EditorSetEntries(entries.ToArray());
            EditorUtility.SetDirty(bank);
            return bank;
        }

        private static FeedbackConfig BuildConfig()
        {
            var config = LoadOrCreate<FeedbackConfig>(ConfigPath);
            config.EditorSetCues(Cues.Select(c => config.Look(c.cue) ??
                new FeedbackConfig.CueLook { Cue = c.cue, Sound = c.sound, Burst = c.burst, Count = c.count, Height = c.height }).ToArray());
            EditorUtility.SetDirty(config);
            return config;
        }

        private static GameObject BuildPrefab(SfxBank bank, FeedbackConfig config)
        {
            var root = new GameObject(RootName);
            try
            {
                root.AddComponent<NetworkObject>();
                var controller = root.AddComponent<FeedbackController>();
                var view = root.AddComponent<FeedbackView>();
                var sounds = root.AddComponent<CharacterSounds>();

                var mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(Mixer);
                var player = Child(root.transform, "Sfx", Vector3.zero).gameObject.AddComponent<SfxPlayer>();
                player.EditorSetup(bank, mixer.FindMatchingGroups("Master/Sfx")[0], mixer.FindMatchingGroups("Master/Ui")[0]);

                var bursts = new[]
                {
                    // ad, doku, boy, hız, ömür, yerçekimi, dönme, koni açısı, büyüme, parlak mı
                    Particles(root.transform, "Stars", "Fx_Star", 0.11f, 0.22f, 2.4f, 0.55f, 0.5f, 220f, 70f, 0.2f),
                    Particles(root.transform, "Dust", "Fx_Puff", 0.22f, 0.5f, 1.1f, 0.8f, -0.03f, 60f, 85f, 1.5f),
                    Particles(root.transform, "Coins", "Fx_Coin", 0.05f, 0.09f, 2.3f, 0.75f, 1.1f, 260f, 28f, 1f),
                    Particles(root.transform, "Bills", "Fx_Bill", 0.13f, 0.2f, 1.7f, 1.25f, 0.28f, 140f, 40f, 1f),
                    Particles(root.transform, "Sparkle", "Fx_Sparkle", 0.05f, 0.15f, 0.8f, 0.7f, -0.05f, 90f, 80f, 0.1f),
                    Particles(root.transform, "Smoke", "Fx_Puff", 0.25f, 0.5f, 0.9f, 1.7f, -0.12f, 40f, 25f, 2f)
                };
                var material = LabelMaterial();
                var labels = Enumerable.Range(0, 8).Select(i => Label(root.transform, i, material, config.Rise.z)).ToArray();
                view.EditorSetup(config, player, bursts, labels);
                sounds.EditorSetup(config, view);

                controller.EditorSetup(config, view, Child(root.transform, "Place_Counter", new Vector3(-2.5f, 1.15f, 2.5f)),
                    Child(root.transform, "Place_Door", new Vector3(0f, 0f, 0.4f)), Child(root.transform, "Place_CashPile", new Vector3(4.25f, 0f, 15.75f)));

                Ambience(root.transform, "Audio_CounterRadio", new Vector3(-2.44f, 1.612f, 3.21f), -90f);
                Ambience(root.transform, "Audio_LaundromatHum", new Vector3(4.6f, 1f, 5f), 0f);
                Folder(PrefabPath);
                return PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void Ambience(Transform root, string prefab, Vector3 position, float yaw)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(AudioPrefabs + prefab + ".prefab");
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(asset, root);
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }

        /// <summary>Ses prefab'ına modelini takar (yalnızca görünüş).</summary>
        private static void Dress(string prefab, string model)
        {
            var path = AudioPrefabs + prefab + ".prefab";
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(Models + model + ".fbx");
            if (asset == null)
            {
                Debug.LogError("[FeedbackSetup] Model yok: " + model);
                return;
            }

            var root = PrefabUtility.LoadPrefabContents(path);
            var old = root.transform.Find("Model");
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }

            var pivot = Child(root.transform, "Model", Vector3.zero);
            PrefabUtility.InstantiatePrefab(asset, pivot);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            PrefabUtility.UnloadPrefabContents(root);
        }

        private static ParticleSystem Particles(Transform root, string name, string texture, float minSize, float maxSize, float speed, float life,
            float gravity, float spin, float cone, float endSize)
        {
            var go = Child(root, "Fx_" + name, Vector3.zero).gameObject;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f); // Koni yukarı bakar.
            var system = go.AddComponent<ParticleSystem>();
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.loop = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(life * 0.7f, life);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.45f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(minSize, maxSize);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.gravityModifier = gravity;
            main.maxParticles = 80;
            var emission = system.emission;
            emission.enabled = false; // Yalnızca Emit ile.
            var shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = cone;
            shape.radius = 0.08f;
            var rotation = system.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-spin * Mathf.Deg2Rad, spin * Mathf.Deg2Rad);
            var size = system.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.4f), new Keyframe(0.15f, 1f), new Keyframe(1f, endSize)));
            var color = system.colorOverLifetime;
            color.enabled = true;
            var fade = new Gradient();
            fade.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            color.color = fade;
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ParticleMaterial(texture);
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return system;
        }

        private static Material ParticleMaterial(string texture)
        {
            var path = Art + texture + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Art + texture + ".png"));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.SetOverrideTag("RenderType", "Transparent");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static Material LabelMaterial()
        {
            const string path = Art + "MoneyLabel.mat";
            var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(font.material);
                AssetDatabase.CreateAsset(material, path);
            }

            material.EnableKeyword("OUTLINE_ON");
            material.SetFloat("_OutlineWidth", 0.24f);
            material.SetFloat("_FaceDilate", 0.22f);
            material.SetColor("_OutlineColor", new Color(0.13f, 0.06f, 0.05f, 1f));
            EditorUtility.SetDirty(material);
            return material;
        }

        private static TextMeshPro Label(Transform root, int index, Material material, float size)
        {
            var label = Child(root, "Money_" + index, Vector3.zero).gameObject.AddComponent<TextMeshPro>();
            label.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
            label.fontSharedMaterial = material;
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(2f, 0.5f);
            label.gameObject.SetActive(false);
            return label;
        }

        private static Transform Child(Transform root, string name, Vector3 position)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            t.localPosition = position;
            return t;
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                Folder(path);
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static void Folder(string assetPath)
        {
            var folder = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
            }
        }
    }
}
