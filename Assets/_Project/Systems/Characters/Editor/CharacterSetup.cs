using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace MrWashee.Characters.Editor
{
    /// <summary>
    /// Karakter modellerini oyuna bağlar (#159). Tekrar çalıştırmak güvenli. Menü <c>MrWashee/Kurulum/Karakterler</c>;
    /// kapalıyken <c>-batchmode -executeMethod MrWashee.Characters.Editor.CharacterSetup.Run -quit</c>.
    /// Modeller <c>Art/Source~/character_sculpt.py</c> (Blender) ile üretilir (#191).
    /// </summary>
    public static class CharacterSetup
    {
        public const string Root = "Assets/_Project/Systems/Characters/";
        public const string Models = Root + "Art/Models/";
        public const string SetPath = Root + "Data/CharacterSet.asset";
        private const string MaterialFolder = Root + "Art/Materials";
        private const string AnimationFolder = Root + "Art/Animation";
        private const string PrefabFolder = Root + "Prefabs";
        private const string Systems = "Assets/_Project/Systems/";

        private static readonly string[] LoopClips = { "Idle", "Walk", "Run" };
        private static readonly string[] ActionClips = { "Hit", "PunchL", "PunchR", "Interact", "Wave" };

        // id, sıradan müşteri de giyer mi, elindekini yer mi
        private static readonly (string id, bool everyday, bool eats)[] Looks =
        {
            ("retired_uncle", true, false), ("student", true, false), ("housewife", true, false), ("courier", true, false),
            ("suit_clerk", true, false), ("tracksuit_youth", true, false), ("neighbour", true, false),
            ("aunt", true, false), ("mechanic", true, false), ("jogger", true, false), ("rocker", true, false),
            ("office_woman", true, false), ("hipster", true, false), ("tourist", true, false), ("curly_woman", true, false),
            ("glutton", false, true),
            ("gang_member", false, false), ("gang_leader", false, false), ("old_man", false, false), ("thief", false, false),
            ("employee", false, false), ("diva", false, false)
        };

        private static readonly Color[] PlayerTints =
        {
            new Color(0.36f, 0.62f, 0.86f), new Color(0.93f, 0.56f, 0.32f), new Color(0.45f, 0.72f, 0.45f),
            new Color(0.80f, 0.48f, 0.72f), new Color(0.92f, 0.78f, 0.35f)
        };

        [MenuItem("MrWashee/Kurulum/Karakterler")]
        public static void Run()
        {
            foreach (var folder in new[] { MaterialFolder, AnimationFolder, PrefabFolder, Root + "Data" })
            {
                EnsureFolder(folder);
            }

            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var look in Looks)
                {
                    ImportTexture(Models + "CH_" + look.id + ".png", false);
                    ImportTexture(Models + "CH_" + look.id + "_N.png", true);
                    ImportModel(Models + "CH_" + look.id + ".fbx", true);
                    for (var i = 1; HasVariant(look.id, i); i++)
                    {
                        ImportTexture(VariantTexture(look.id, i), false);
                    }
                }

                ImportTexture(Models + "CH_hands.png", false);
                ImportTexture(Models + "CH_hands_N.png", true);
                ImportModel(Models + "CH_hands.fbx", false);
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            var controller = BuildController();
            var set = LoadOrCreate<CharacterSet>(SetPath);
            var so = new SerializedObject(set);
            var list = so.FindProperty("_looks");
            list.arraySize = Looks.Length;
            for (var i = 0; i < Looks.Length; i++)
            {
                var row = list.GetArrayElementAtIndex(i);
                row.FindPropertyRelative("Id").stringValue = Looks[i].id;
                row.FindPropertyRelative("Prefab").objectReferenceValue = BuildPrefab(Looks[i].id, controller);
                row.FindPropertyRelative("Everyday").boolValue = Looks[i].everyday;
                row.FindPropertyRelative("Eats").boolValue = Looks[i].eats;
                SetManner(row.FindPropertyRelative("Manner"), Looks[i].id);
            }

            var tints = so.FindProperty("_playerTints");
            if (tints.arraySize <= 1)
            {
                tints.arraySize = PlayerTints.Length;
                for (var i = 0; i < PlayerTints.Length; i++)
                {
                    tints.GetArrayElementAtIndex(i).colorValue = PlayerTints[i];
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);

            Dress(Systems + "Customers/Prefabs/Customer.prefab", set, string.Empty);
            Dress(Systems + "Gang/Prefabs/GangMember.prefab", set, "gang_member");
            Dress(Systems + "Gang/Prefabs/GangLeader.prefab", set, "gang_leader");
            Dress(Systems + "OldMan/Prefabs/OldMan.prefab", set, "old_man");
            Dress(Systems + "Orders/Prefabs/OrderCourier.prefab", set, "courier");
            Dress(Systems + "Orders/Prefabs/OrderThief.prefab", set, "thief");
            DressPlayer(set);
            AssetDatabase.SaveAssets();
            Ground();
            Bubbles();
            Debug.Log("[CharacterSetup] Tamam: " + Looks.Length + " görünüş.");
        }

        // Duruş ve alışkanlık (docs/uretim/referans/karakterler). Elle ayarlanmış satır ezilmez.
        private static readonly Dictionary<string, Manner> Manners = new Dictionary<string, Manner>
        {
            ["retired_uncle"] = Habitual(-1f, 0f, 0.012f, Habit.Tie, 2.6f, 11f, 0.03f),
            ["student"] = new Manner { Lean = 3f, HeadUp = 2f, Sway = 0.02f, Habit = Habit.Strap, HabitSeconds = 4f, HabitEvery = 9f, HabitWalking = true, Depth = 0.02f },
            ["housewife"] = Habitual(0f, 0f, 0.016f, Habit.Apron, 2.8f, 12f, 0.07f),
            ["courier"] = Habitual(1f, 0f, 0.022f, Habit.LookAround, 2.6f, 9f, 0f),
            ["suit_clerk"] = Habitual(1f, 0f, 0.008f, Habit.Glasses, 1.9f, 8f, 0f),
            ["tracksuit_youth"] = Habitual(2f, 1f, 0.034f, Habit.LookAround, 2.2f, 8f, 0f),
            ["neighbour"] = Habitual(0f, 0f, 0.022f, Habit.LookAround, 3.2f, 10f, 0f),
            ["aunt"] = Habitual(3f, 2f, 0.016f, Habit.LookAround, 3f, 10f, 0f),
            ["mechanic"] = Habitual(-1f, 0f, 0.018f, Habit.Belly, 2.2f, 11f, 0.06f),
            ["jogger"] = Habitual(1f, 0f, 0.03f, Habit.LookAround, 2f, 7f, 0f),
            ["rocker"] = Habitual(-2f, -1f, 0.026f, Habit.LookAround, 3f, 9f, 0f),
            ["office_woman"] = Habitual(0f, 0f, 0.008f, Habit.LookAround, 2.2f, 9f, 0f),
            ["hipster"] = Habitual(0f, 0f, 0.018f, Habit.Glasses, 2f, 10f, 0f),
            ["tourist"] = Habitual(-2f, -3f, 0.02f, Habit.LookAround, 3.6f, 7f, 0f),
            ["curly_woman"] = Habitual(0f, 0f, 0.024f, Habit.LookAround, 2.4f, 9f, 0f),
            ["diva"] = Habitual(-2f, -3f, 0.03f, Habit.Glasses, 2.2f, 7f, 0f),
            ["glutton"] = Habitual(-4f, -3f, 0.014f, Habit.Belly, 2.6f, 9f, 0.16f),
            ["gang_member"] = Habitual(-1f, 0f, 0.016f, Habit.LookAround, 3.4f, 9f, 0f),
            ["gang_leader"] = Habitual(-3f, -1f, 0.014f, Habit.Palm, 1.8f, 10f, 0.03f),
            ["old_man"] = Habitual(13f, 10f, 0.012f, Habit.RaiseHead, 2.4f, 9f, 0f),
            ["thief"] = Habitual(7f, 6f, 0.018f, Habit.LookAround, 1.8f, 4.5f, 0f),
            ["employee"] = Habitual(0f, 0f, 0.018f, Habit.None, 2f, 10f, 0f)
        };

        private static Manner Habitual(float lean, float headUp, float sway, Habit habit, float seconds, float every, float depth) =>
            new Manner { Lean = lean, HeadUp = headUp, Sway = sway, Habit = habit, HabitSeconds = seconds, HabitEvery = every, Depth = depth };

        private static void SetManner(SerializedProperty row, string id)
        {
            if (row.FindPropertyRelative("HabitSeconds").floatValue > 0f)
            {
                return;
            }

            var manner = Manners[id];
            row.FindPropertyRelative("Lean").floatValue = manner.Lean;
            row.FindPropertyRelative("HeadUp").floatValue = manner.HeadUp;
            row.FindPropertyRelative("Sway").floatValue = manner.Sway;
            row.FindPropertyRelative("Habit").intValue = (int)manner.Habit;
            row.FindPropertyRelative("HabitSeconds").floatValue = manner.HabitSeconds;
            row.FindPropertyRelative("HabitEvery").floatValue = manner.HabitEvery;
            row.FindPropertyRelative("HabitWalking").boolValue = manner.HabitWalking;
            row.FindPropertyRelative("Depth").floatValue = manner.Depth;
        }

        // Renk çeşitleri: aynı model ve kabartma, başka boya (CH_<id>_2.png, _3.png; cast.py üretir).
        private static string VariantTexture(string id, int variant) => Models + "CH_" + id + "_" + (variant + 1) + ".png";

        private static bool HasVariant(string id, int variant) => System.IO.File.Exists(VariantTexture(id, variant));

        private static Material[] BuildVariants(string id)
        {
            var materials = new List<Material>();
            for (var i = 1; HasVariant(id, i); i++)
            {
                materials.Add(EnsureMaterial("CH_" + id + "_cloth_" + (i + 1), "CH_" + id + "_" + (i + 1), "CH_" + id));
            }

            return materials.ToArray();
        }

        private static void ImportTexture(string path, bool normal)
        {
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException(path + " yok; önce character_sculpt.py çalıştırılmalı.");
            }

            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal;
            importer.alphaSource = TextureImporterAlphaSource.FromInput; // Alfa: parlaklık (kumaş, deri, metal ayrı).
            importer.alphaIsTransparency = false;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.streamingMipmaps = true;
            importer.SaveAndReimport();
        }

        private static void ImportModel(string path, bool animated)
        {
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null)
            {
                throw new InvalidOperationException(path + " yok; önce character_sculpt.py çalıştırılmalı.");
            }

            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importBlendShapes = false;
            importer.isReadable = false;
            importer.meshCompression = ModelImporterMeshCompression.Low;
            importer.generateMeshLods = true;
            importer.animationType = animated ? ModelImporterAnimationType.Generic : ModelImporterAnimationType.None;
            importer.importAnimation = animated;
            if (animated)
            {
                importer.optimizeGameObjects = false;
                importer.animationCompression = ModelImporterAnimationCompression.Optimal;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                importer.clipAnimations = importer.defaultClipAnimations.Select(clip =>
                {
                    clip.name = ShortName(clip.name);
                    clip.loopTime = LoopClips.Contains(clip.name);
                    clip.loopPose = false;
                    return clip;
                }).ToArray();
            }

            importer.SaveAndReimport();
        }

        private static string ShortName(string clip) => clip.Substring(clip.LastIndexOf('|') + 1);

        private static Dictionary<string, AnimationClip> Clips(string id) =>
            AssetDatabase.LoadAllAssetsAtPath(Models + "CH_" + id + ".fbx").OfType<AnimationClip>()
                .Where(c => !c.name.StartsWith("__preview", StringComparison.Ordinal))
                .GroupBy(c => ShortName(c.name)).ToDictionary(g => g.Key, g => g.First());

        private static AnimatorController BuildController()
        {
            var path = AnimationFolder + "/Character.controller";
            var set = AssetDatabase.LoadAssetAtPath<CharacterSet>(SetPath);
            var walkSpeed = set != null ? set.WalkClipSpeed : 1.35f;
            var runSpeed = set != null ? set.RunClipSpeed : 4.2f;
            var clips = Clips(Looks[0].id);
            if (!LoopClips.Concat(ActionClips).All(clips.ContainsKey))
            {
                throw new InvalidOperationException("Modelde klip eksik; character_sculpt.py yeniden çalıştırılmalı.");
            }

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(path);
            if (controller == null)
            {
                controller = AnimatorController.CreateAnimatorControllerAtPath(path);
            }

            // İçerik her seferinde baştan kurulur; asset aynı kalır (GUID değişmez).
            foreach (var sub in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (sub != null && sub != controller)
                {
                    UnityEngine.Object.DestroyImmediate(sub, true);
                }
            }

            controller.parameters = new AnimatorControllerParameter[0];
            controller.layers = new AnimatorControllerLayer[0];
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter(new AnimatorControllerParameter { name = "Rate", type = AnimatorControllerParameterType.Float, defaultFloat = 1f });
            foreach (var action in ActionClips)
            {
                controller.AddParameter(action, AnimatorControllerParameterType.Trigger);
            }

            controller.AddLayer("Base");
            var move = controller.CreateBlendTreeInController("Move", out var tree, 0);
            tree.blendParameter = "Speed";
            tree.useAutomaticThresholds = false;
            tree.AddChild(clips["Idle"], 0f);
            tree.AddChild(clips["Walk"], walkSpeed);
            tree.AddChild(clips["Run"], runSpeed);
            move.speedParameterActive = true;
            move.speedParameter = "Rate";

            // Üst gövde: vururken bacaklar yürümeye devam eder.
            var mask = UpperBodyMask();
            controller.AddLayer("Upper");
            var layers = controller.layers;
            layers[1].defaultWeight = 1f;
            layers[1].avatarMask = mask;
            controller.layers = layers;
            var machine = controller.layers[1].stateMachine;
            var empty = machine.AddState("Empty");
            machine.defaultState = empty;
            foreach (var action in ActionClips)
            {
                var state = machine.AddState(action);
                state.motion = clips[action];
                state.speed = action.StartsWith("Punch", StringComparison.Ordinal) ? 1.4f : 1f;
                var enter = machine.AddAnyStateTransition(state);
                enter.AddCondition(AnimatorConditionMode.If, 0f, action);
                enter.duration = 0.08f;
                enter.hasFixedDuration = true;
                enter.canTransitionToSelf = true;
                var exit = state.AddTransition(empty);
                exit.hasExitTime = true;
                exit.exitTime = 0.85f;
                exit.duration = 0.15f;
                exit.hasFixedDuration = true;
            }

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static AvatarMask UpperBodyMask()
        {
            var path = AnimationFolder + "/UpperBody.mask";
            var mask = AssetDatabase.LoadAssetAtPath<AvatarMask>(path);
            if (mask == null)
            {
                mask = new AvatarMask();
                AssetDatabase.CreateAsset(mask, path);
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "CH_" + Looks[0].id + ".fbx");
            var all = model.GetComponentsInChildren<Transform>(true);
            mask.transformCount = all.Length;
            for (var i = 0; i < all.Length; i++)
            {
                var bone = AnimationUtility.CalculateTransformPath(all[i], model.transform);
                mask.SetTransformPath(i, bone);
                mask.SetTransformActive(i, bone.Contains("/Torso"));
            }

            EditorUtility.SetDirty(mask);
            return mask;
        }

        private static CharacterVisual BuildPrefab(string id, AnimatorController controller)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "CH_" + id + ".fbx");
            var go = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                go.name = "CH_" + id;
                var renderer = go.GetComponentInChildren<SkinnedMeshRenderer>();
                var outfit = -1;
                var materials = renderer.sharedMaterials;
                for (var i = 0; i < materials.Length; i++)
                {
                    var kind = Kind(materials[i] != null ? materials[i].name : string.Empty);
                    outfit = kind == "outfit" ? i : outfit;
                    materials[i] = EnsureMaterial("CH_" + id + "_" + kind, "CH_" + id);
                }

                renderer.sharedMaterials = materials;
                AssetDatabase.DeleteAsset(MaterialFolder + "/CH_" + id + "_skin.mat"); // Eski modelin ayrı ten malzemesi (#191).
                if (outfit < 0)
                {
                    AssetDatabase.DeleteAsset(MaterialFolder + "/CH_" + id + "_outfit.mat");
                }

                renderer.updateWhenOffscreen = false;
                var bounds = renderer.localBounds;
                bounds.Expand(bounds.size * 0.5f); // Otururken / yerdeyken de görüş alanı elemesine takılmasın.
                renderer.localBounds = bounds;
                var animator = go.GetComponent<Animator>();
                animator = animator != null ? animator : go.AddComponent<Animator>();
                animator.runtimeAnimatorController = ControllerFor(id, controller);
                animator.applyRootMotion = false;
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                var visual = go.GetComponent<CharacterVisual>();
                visual = visual != null ? visual : go.AddComponent<CharacterVisual>();
                visual.Configure(animator, renderer, outfit);
                visual.SetVariants(BuildVariants(id));
                AddOutdoorLight(go);
                var saved = PrefabUtility.SaveAsPrefabAsset(go, PrefabFolder + "/CH_" + id + ".prefab");
                return saved.GetComponent<CharacterVisual>();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void AddOutdoorLight(GameObject go)
        {
            if (go.GetComponent<OutdoorLit>() == null)
            {
                go.AddComponent<OutdoorLit>();
            }
        }

        private static RuntimeAnimatorController ControllerFor(string id, AnimatorController controller)
        {
            if (id == Looks[0].id)
            {
                return controller;
            }

            var path = AnimationFolder + "/CH_" + id + ".overrideController";
            var over = AssetDatabase.LoadAssetAtPath<AnimatorOverrideController>(path);
            if (over == null)
            {
                over = new AnimatorOverrideController();
                AssetDatabase.CreateAsset(over, path);
            }

            over.runtimeAnimatorController = controller;
            var clips = Clips(id);
            var pairs = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            over.GetOverrides(pairs);
            for (var i = 0; i < pairs.Count; i++)
            {
                clips.TryGetValue(ShortName(pairs[i].Key.name), out var own);
                pairs[i] = new KeyValuePair<AnimationClip, AnimationClip>(pairs[i].Key, own);
            }

            over.ApplyOverrides(pairs);
            EditorUtility.SetDirty(over);
            return over;
        }

        private static string Kind(string material) =>
            material.Contains("outfit") ? "outfit" : "cloth";

        private static Material EnsureMaterial(string name, string texture, string relief = null)
        {
            var path = MaterialFolder + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Models + texture + ".png"));
            material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Models + (relief ?? texture) + "_N.png"));
            material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_SmoothnessTextureChannel", 1f);
            material.EnableKeyword("_SMOOTHNESS_TEXTURE_ALBEDO_CHANNEL_A");
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 1f);
            material.SetFloat("_Metallic", 0f);
            // Kol kalkınca koltuk altındaki kıvrım ters döner; tek yüzlü çizilirse giyside delik görünür (#191).
            material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            material.doubleSidedGI = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        private static void Dress(string prefabPath, CharacterSet set, string lookId)
        {
            var root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var view = root.GetComponent<CharacterView>();
                view = view != null ? view : root.AddComponent<CharacterView>();
                var greybox = root.GetComponentsInChildren<MeshRenderer>(true)
                    .Where(r => r.name == "Mesh" || r.name == "Body").Cast<Renderer>().ToArray();
                view.Configure(set, lookId, null, greybox);
                if (root.GetComponent<CharacterLife>() == null)
                {
                    root.AddComponent<CharacterLife>();
                }

                PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>NavMesh'te yürüyenin kökü zeminden bu kadar (m) yukarıda durur (yüzey zeminin biraz üstünde kurulur).</summary>
        private const float NavMeshHeight = 0.05f;

        /// <summary>NavMesh'te yürüyen herkesin ayağını zemine bastırır.</summary>
        [MenuItem("MrWashee/Kurulum/NPC Ayakları Yere")]
        public static void Ground()
        {
            foreach (var prefab in new[] { "Customers/Prefabs/Customer.prefab", "Gang/Prefabs/GangMember.prefab", "Gang/Prefabs/GangLeader.prefab", "Orders/Prefabs/OrderCourier.prefab", "Orders/Prefabs/OrderThief.prefab", "OldMan/Prefabs/OldMan.prefab" })
            {
                var root = PrefabUtility.LoadPrefabContents(Systems + prefab);
                try
                {
                    root.GetComponent<CharacterView>().SetGroundOffset(NavMeshHeight);
                    PrefabUtility.SaveAsPrefabAsset(root, Systems + prefab);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        /// <summary>Konuşan herkesin metnine balon takar.</summary>
        [MenuItem("MrWashee/Kurulum/Konuşma Balonları")]
        public static void Bubbles()
        {
            const string path = "Assets/_Project/Systems/Characters/Art/Materials/SpeechBubble.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", new Color(0.97f, 0.94f, 0.86f));
            material.SetFloat("_Cull", 0f);
            EditorUtility.SetDirty(material);
            const string systems = "Assets/_Project/Systems/";
            foreach (var prefab in new[] { "Entry/Prefabs/EntryDesk.prefab", "Gang/Prefabs/GangLeader.prefab", "OldMan/Prefabs/OldMan.prefab", "Customers/Prefabs/Customer.prefab" })
            {
                var root = PrefabUtility.LoadPrefabContents(systems + prefab);
                try
                {
                    foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        // Alan adları: konuşanların "_bubble" metni, müşterinin çalışırken açtığı balonun malzemesi.
                        var so = new SerializedObject(behaviour);
                        var text = so.FindProperty("_bubble");
                        if (text != null && text.objectReferenceValue is TMPro.TMP_Text label)
                        {
                            var bubble = SpeechBubble.Attach(label, material);
                            EditorUtility.SetDirty(bubble);
                        }

                        var field = so.FindProperty("_speechBubble");
                        if (field != null)
                        {
                            field.objectReferenceValue = material;
                            so.ApplyModifiedPropertiesWithoutUndo();
                        }
                    }

                    PrefabUtility.SaveAsPrefabAsset(root, systems + prefab);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }

            AssetDatabase.SaveAssets();
        }

        private static void DressPlayer(CharacterSet set)
        {
            const string path = Systems + "Player/Prefabs/Player.prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                // Konuşma yazıları ve inşa modu Camera.main arar; öteki oyuncuların kamerası kapalıdır.
                root.GetComponentInChildren<Camera>(true).tag = "MainCamera";
                var graphics = root.transform.Find("Graphics");
                var body = graphics.Find("Body");
                var view = root.GetComponent<CharacterView>();
                view = view != null ? view : root.AddComponent<CharacterView>();
                view.Configure(set, "employee", graphics, new Renderer[] { body.GetComponent<MeshRenderer>() });
                SetReference(root.GetComponent<MrWashee.Player.PlayerAvatar>(), "_character", view);

                var fists = root.GetComponentInChildren<MrWashee.Player.FistsView>(true);
                var right = fists.transform.Find("RightFist");
                var left = fists.transform.Find("LeftFist");
                var fistModels = new[] { Hand(right, "Fist", false), Hand(left, "Fist", true) };
                var gripModels = new[] { Hand(right, "Grip", false), Hand(left, "Grip", true) };
                SetReferences(fists, "_fistModels", fistModels);
                var cup = Hand(right, "Cup", false);
                cup.transform.localPosition = CupSpot;
                cup.transform.localRotation = Quaternion.Euler(0f, 0f, CupRoll);
                SetReference(fists, "_cupModel", cup);
                SetReferences(fists, "_gripModels", gripModels);
                AddOutdoorLight(fists.gameObject);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        // Ekrandaki el: küçük model, kamera yakın olduğu için büyütülür (docs/13 "yumruklar ekranda büyük").
        private const float HandScale = 1.75f;
        private static readonly Vector3 HandRest = new Vector3(0.27f, -0.27f, 0.42f);
        private static readonly Vector3 HandEuler = new Vector3(-14f, -14f, 8f);

        // Bardak tutan el yan döner: avuç içeri bakar, başparmak üstte kalır.
        private const float CupRoll = -85f;
        private static readonly Vector3 CupSpot = new Vector3(0f, 0.05f, 0.03f);

        private static GameObject Hand(Transform fist, string pose, bool mirrored)
        {
            foreach (var type in new[] { typeof(MeshRenderer), typeof(MeshFilter) })
            {
                var old = fist.GetComponent(type);
                if (old != null)
                {
                    UnityEngine.Object.DestroyImmediate(old);
                }
            }

            var side = mirrored ? -1f : 1f;
            fist.localScale = Vector3.one;
            fist.localPosition = new Vector3(HandRest.x * side, HandRest.y, HandRest.z);
            fist.localRotation = Quaternion.Euler(HandEuler.x, HandEuler.y * side, HandEuler.z * side);
            var existing = fist.Find(pose);
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }

            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Models + "CH_hands.fbx");
            var source = model.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == "Hand_" + pose);
            var pivot = new GameObject(pose);
            pivot.transform.SetParent(fist, false);
            pivot.transform.localScale = new Vector3(HandScale * side, HandScale, HandScale);
            var go = new GameObject("Mesh", typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(pivot.transform, false);
            go.transform.localRotation = source.transform.rotation;
            go.transform.localScale = source.transform.lossyScale;
            go.GetComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = EnsureMaterial("CH_hands", "CH_hands");
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pivot.SetActive(pose == "Fist");
            return pivot;
        }

        private static void SetReference(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var so = new SerializedObject(target);
            so.FindProperty(field).objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetReferences(UnityEngine.Object target, string field, IReadOnlyList<GameObject> values)
        {
            var so = new SerializedObject(target);
            var list = so.FindProperty(field);
            list.arraySize = values.Count;
            for (var i = 0; i < values.Count; i++)
            {
                list.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }

            return asset;
        }

        private static void EnsureFolder(string path)
        {
            if (!AssetDatabase.IsValidFolder(path))
            {
                var slash = path.LastIndexOf('/');
                EnsureFolder(path.Substring(0, slash));
                AssetDatabase.CreateFolder(path.Substring(0, slash), path.Substring(slash + 1));
            }
        }
    }
}
