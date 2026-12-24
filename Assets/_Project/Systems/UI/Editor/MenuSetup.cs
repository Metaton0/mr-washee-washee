using System.Collections.Generic;
using System.Linq;
using MrWashee.Audio;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace MrWashee.UI.Editor
{
    /// <summary>
    /// Ayar ekranı, duraklat menüsü, Tab defteri ve ana menü ile lobinin görünüşü (docs/21, #191). Tekrar çalıştırılabilir.
    /// Kapalıyken: <c>Unity.exe -batchmode -projectPath . -executeMethod MrWashee.UI.Editor.MenuSetup.Run -quit</c>.
    /// </summary>
    public static class MenuSetup
    {
        private const string Folder = "Assets/_Project/Systems/UI/";
        public const string SettingsPrefab = Folder + "Prefabs/SettingsPanel.prefab";
        public const string PausePrefab = Folder + "Prefabs/PauseMenu.prefab";
        public const string NotebookPrefab = Folder + "Prefabs/Notebook.prefab";
        public const string ConfigPath = Folder + "Data/SettingsConfig.asset";
        public const string BackgroundPath = Folder + "Art/Menu_Background.jpg";
        private const string ControlsPath = "Assets/_Project/Systems/Player/Input/MrWasheeControls.inputactions";
        private const string PlayerPath = "Assets/_Project/Systems/Player/Prefabs/Player.prefab";
        private const string MixerPath = "Assets/_Project/Audio/MrWasheeMixer.mixer";
        private const string AudioConfigPath = "Assets/_Project/Audio/Scripts/Data/AudioConfig.asset";
        private const string ClickPath = "Assets/_Project/Audio/Sfx/Ui_Click.wav";
        private const string Scenes = "Assets/_Project/Scenes/";

        /// <summary>Defter HUD'ın üstünde, gün sonu ekranlarının altında; duraklat menüsü hepsinin üstünde.</summary>
        private const int NotebookOrder = 6;
        private const int PauseOrder = 40;

        private static readonly string[][] Texts =
        {
            new[] { "menu.title", "MR. WASHEE WASHEE", "MR. WASHEE WASHEE" },
            new[] { "menu.subtitle", "Önü çamaşırhane, arkası gazino", "Laundry up front, casino out back" },
            new[] { "menu.main.settings", "Ayarlar", "Settings" },
            new[] { "pause.title", "Kısa bir mola", "Quick break" },
            new[] { "pause.note", "Dükkân çalışmaya devam ediyor.", "The shop keeps running." },
            new[] { "pause.resume", "Devam", "Resume" },
            new[] { "pause.leave", "Ana menüye dön", "Back to main menu" },
            new[] { "pause.leave.hint", "Bu gün kaydedilmez; en son biten günden devam edersin.", "This day is not saved; you continue from the last finished day." },
            new[] { "settings.title", "Ayarlar", "Settings" },
            new[] { "settings.look", "Fare hassasiyeti", "Mouse sensitivity" },
            new[] { "settings.look.hint", "Kameranın fareyle dönme hızı.", "How fast the camera turns with the mouse." },
            new[] { "settings.fov", "Görüş açısı", "Field of view" },
            new[] { "settings.fov.hint", "Miden bulanıyorsa artır.", "Raise it if you feel motion sick." },
            new[] { "settings.subtitle", "Altyazı boyutu", "Subtitle size" },
            new[] { "settings.subtitle.hint", "Konuşma balonlarındaki yazının boyu.", "Text size in speech bubbles." },
            new[] { "settings.shake", "Kamera sarsıntısı", "Camera shake" },
            new[] { "settings.shake.hint", "Yumruk ve darbede kameranın titremesi. 0: hiç titremez.", "Camera shake on punches and hits. 0: none." },
            new[] { "settings.music", "Müzik", "Music" },
            new[] { "settings.sfx", "Efektler", "Effects" },
            new[] { "settings.ambience", "Ortam", "Ambience" },
            new[] { "settings.voice", "Sesli sohbet", "Voice chat" },
            new[] { "settings.ptt", "Bas-konuş", "Push to talk" },
            new[] { "settings.ptt.hint", "Kapalıyken mikrofon hep açıktır.", "When off, your microphone is always open." },
            new[] { "settings.language", "Dil", "Language" },
            new[] { "settings.keys", "Tuşlar", "Keys" },
            new[] { "settings.keys.hint", "Değiştirmek için tuşa tıkla, sonra yeni tuşa bas. Esc vazgeçer.", "Click a key, then press the new one. Esc cancels." },
            new[] { "settings.keys.press", "Bir tuşa bas…", "Press a key…" },
            new[] { "settings.key.forward", "İleri", "Forward" },
            new[] { "settings.key.back", "Geri", "Back" },
            new[] { "settings.key.left", "Sol", "Left" },
            new[] { "settings.key.right", "Sağ", "Right" },
            new[] { "settings.key.run", "Koş", "Run" },
            new[] { "settings.key.jump", "Zıpla", "Jump" },
            new[] { "settings.key.crouch", "Eğil", "Crouch" },
            new[] { "settings.key.interact", "Kullan / tut", "Use / grab" },
            new[] { "settings.key.notebook", "Defter", "Notebook" },
            new[] { "settings.key.talk", "Bas-konuş", "Push to talk" },
            new[] { "settings.reset", "Varsayılana dön", "Reset to defaults" },
            new[] { "settings.back", "Geri", "Back" },
            new[] { "notebook.title.today", "Bugün", "Today" },
            new[] { "notebook.title.notes", "Notlar", "Notes" },
            new[] { "notebook.title.yesterday", "Dün", "Yesterday" },
            new[] { "notebook.day", "{0}. gün", "Day {0}" },
            new[] { "notebook.day.none", "Gün daha başlamadı.", "The day has not started yet." },
            new[] { "notebook.closing", "Kapanışa kalan: {0}", "Closing in: {0}" },
            new[] { "notebook.closed", "Kapı kapandı, içeridekiler çıkıyor.", "Doors are closed, the last guests are leaving." },
            new[] { "notebook.notes.none", "Henüz not yok. Yaşlı adam uğrayınca yazılır.", "No notes yet. The old man will bring some." },
            new[] { "notebook.yesterday.none", "Henüz kapanmış bir gün yok.", "No finished day yet." },
            new[] { "notebook.role.none", "Rol seçmedin; her işe el atabilirsin.", "You picked no role; lend a hand anywhere." },
            new[] { "notebook.hint", "Sayfa: fare tekerleği", "Page: mouse wheel" }
        };

        [MenuItem("MrWashee/Kurulum/Menü ve Ayarlar")]
        public static void Run()
        {
            UiKit.AddTexts(Texts);
            var config = AssetDatabase.LoadAssetAtPath<SettingsConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SettingsConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            var settings = BuildSettings(config);
            var pause = BuildPause(settings);
            var notebook = BuildNotebook();
            EditScreen<DayReportView>(Folder + "Prefabs/DayReportBook.prefab", "Button_continue");
            EditScreen<DayAwardsView>(Folder + "Prefabs/DayAwardsPaper.prefab", "Button_skip");
            EditScreen<MonoBehaviour>("Assets/_Project/Systems/Suspicion/Prefabs/RaidScreen.prefab", "Button_menu");
            AddFieldOfView();
            StyleMainMenu(settings);
            StyleLobby();
            PlaceInVenue(pause, notebook);
            AssetDatabase.SaveAssets();
            Debug.Log("[MenuSetup] Tamam: ayarlar, duraklat menüsü, defter, ana menü, lobi.");
        }

        private static GameObject BuildSettings(SettingsConfig config)
        {
            var root = UiKit.Stretch(UiKit.Rect("SettingsPanel", null, Vector2.zero, Vector2.zero)).gameObject;
            var mixer = root.AddComponent<MixerVolumeController>();
            UiKit.Set(mixer, ("_mixer", AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath)),
                ("_config", AssetDatabase.LoadAssetAtPath<AudioConfig>(AudioConfigPath)));
            var applier = root.AddComponent<SettingsApplier>();
            UiKit.Set(applier, ("_config", config), ("_mixer", mixer));

            var panel = UiKit.Backdrop("Panel", root.transform, UiKit.Dim);
            panel.gameObject.AddComponent<CanvasGroup>();
            panel.gameObject.AddComponent<PanelFade>();
            var card = UiKit.Panel("Card", panel.transform, Vector2.zero, new Vector2(1480f, 960f), UiKit.Cream).transform;
            Heading("Title", card, new Vector2(0f, 420f), new Vector2(900f, 70f), 50f, "settings.title");
            var hint = UiKit.Text("Hint", card, new Vector2(0f, -330f), new Vector2(1380f, 44f), 26f, UiKit.Ink);
            hint.fontStyle = FontStyles.Italic;

            const float Left = -360f;
            const float Step = 64f;
            var y = 335f;
            var look = SliderRow("look", card, Left, y, hint, out var lookValue, true);
            var fov = SliderRow("fov", card, Left, y -= Step, hint, out var fovValue, true);
            var subtitle = SliderRow("subtitle", card, Left, y -= Step, hint, out var subtitleValue, true);
            var shake = SliderRow("shake", card, Left, y -= Step, hint, out var shakeValue, true);
            var volumes = new List<Slider>();
            var volumeValues = new List<TMP_Text>();
            foreach (var name in new[] { "music", "sfx", "ambience", "voice" })
            {
                volumes.Add(SliderRow(name, card, Left, y -= Step, hint, out var value, false));
                volumeValues.Add(value);
            }

            RowLabel("ptt", card, Left, y -= Step);
            var ptt = UiKit.Toggle("Toggle_ptt", card, new Vector2(Left + 5f, y), 46f);
            UiKit.Hint(ptt, "settings.ptt.hint", hint);

            RowLabel("language", card, Left, y -= Step);
            var turkish = UiKit.Button("Language_tr", card, new Vector2(Left + 75f, y), new Vector2(185f, 52f), "menu.language.tr");
            var english = UiKit.Button("Language_en", card, new Vector2(Left + 270f, y), new Vector2(185f, 52f), "menu.language.en");
            UiKit.Style(turkish, false, 26f);
            UiKit.Style(english, false, 26f);

            Heading("KeysTitle", card, new Vector2(370f, 340f), new Vector2(560f, 50f), 34f, "settings.keys");
            var keys = new List<Object>();
            var rows = new[]
            {
                ("Move", "up", "forward"), ("Move", "down", "back"), ("Move", "left", "left"), ("Move", "right", "right"),
                ("Run", "", "run"), ("Jump", "", "jump"), ("Crouch", "", "crouch"), ("Interact", "", "interact"),
                ("Notebook", "", "notebook"), ("PushToTalk", "", "talk")
            };
            for (var i = 0; i < rows.Length; i++)
            {
                keys.Add(KeyRow(rows[i], card, 280f - i * 58f, hint));
            }

            var reset = UiKit.Button("Button_reset", card, new Vector2(-210f, -410f), new Vector2(380f, 72f), "settings.reset");
            var back = UiKit.Button("Button_back", card, new Vector2(210f, -410f), new Vector2(380f, 72f), "settings.back", true);

            UiKit.Set(root.AddComponent<SettingsView>(), ("_applier", applier), ("_panel", panel.gameObject),
                ("_controls", AssetDatabase.LoadAssetAtPath<InputActionAsset>(ControlsPath)),
                ("_look", look), ("_lookValue", lookValue), ("_fov", fov), ("_fovValue", fovValue),
                ("_subtitle", subtitle), ("_subtitleValue", subtitleValue), ("_shake", shake), ("_shakeValue", shakeValue),
                ("_volumes", volumes), ("_volumeValues", volumeValues), ("_pushToTalk", ptt), ("_keys", keys),
                ("_turkish", turkish), ("_english", english), ("_reset", reset), ("_back", back));
            return Save(root, SettingsPrefab);
        }

        private static void Heading(string name, Transform parent, Vector2 position, Vector2 size, float fontSize, string key) =>
            UiKit.Text(name, parent, position, size, fontSize, UiKit.Red, key).fontStyle = FontStyles.Bold;

        private static void RowLabel(string name, Transform card, float x, float y) =>
            UiKit.Text("Label_" + name, card, new Vector2(x - 180f, y), new Vector2(300f, 50f), 28f, UiKit.Ink,
                "settings." + name, TextAlignmentOptions.MidlineLeft);

        private static Slider SliderRow(string name, Transform card, float x, float y, TMP_Text hint, out TMP_Text value, bool hasHint)
        {
            RowLabel(name, card, x, y);
            var slider = UiKit.Slider("Slider_" + name, card, new Vector2(x + 135f, y), new Vector2(300f, 40f));
            value = UiKit.Text("Value_" + name, card, new Vector2(x + 340f, y), new Vector2(90f, 44f), 26f, UiKit.Ink);
            if (hasHint)
            {
                UiKit.Hint(slider, "settings." + name + ".hint", hint);
            }

            return slider;
        }

        private static KeyBindingRow KeyRow((string Action, string Part, string Label) row, Transform card, float y, TMP_Text hint)
        {
            UiKit.Text("KeyLabel_" + row.Label, card, new Vector2(230f, y), new Vector2(280f, 50f), 28f, UiKit.Ink,
                "settings.key." + row.Label, TextAlignmentOptions.MidlineLeft);
            var button = UiKit.Button("Key_" + row.Label, card, new Vector2(520f, y), new Vector2(260f, 50f), "settings.keys.press");
            var label = button.GetComponentInChildren<TMP_Text>();
            Object.DestroyImmediate(label.GetComponent<UnityEngine.Localization.Components.LocalizeStringEvent>()); // Yazıyı kod yazar.
            UiKit.Style(button, false, 26f);
            UiKit.Hint(button, "settings.keys.hint", hint);
            var view = button.gameObject.AddComponent<KeyBindingRow>();
            UiKit.Set(view, ("_action", row.Action), ("_part", row.Part), ("_button", button), ("_key", label));
            return view;
        }

        private static GameObject BuildPause(GameObject settingsPrefab)
        {
            var root = UiKit.Canvas("PauseMenu", PauseOrder);
            var panel = UiKit.Backdrop("Panel", root.transform, UiKit.Dim);
            panel.gameObject.AddComponent<CanvasGroup>();
            panel.gameObject.AddComponent<PanelFade>();
            var card = UiKit.Panel("Card", panel.transform, Vector2.zero, new Vector2(640f, 620f), UiKit.Cream).transform;
            Heading("Title", card, new Vector2(0f, 235f), new Vector2(560f, 76f), 50f, "pause.title");
            UiKit.Text("Note", card, new Vector2(0f, 172f), new Vector2(560f, 44f), 26f, UiKit.Ink, "pause.note").fontStyle = FontStyles.Italic;
            var hint = UiKit.Text("Hint", card, new Vector2(0f, -248f), new Vector2(570f, 80f), 24f, UiKit.Ink);
            var size = new Vector2(460f, 82f);
            var resume = UiKit.Button("Button_resume", card, new Vector2(0f, 80f), size, "pause.resume", true);
            var settings = UiKit.Button("Button_settings", card, new Vector2(0f, -25f), size, "menu.main.settings");
            var leave = UiKit.Button("Button_leave", card, new Vector2(0f, -130f), size, "pause.leave");
            UiKit.Hint(leave, "pause.leave.hint", hint);

            var view = (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, root.transform);
            UiKit.Stretch(view.GetComponent<RectTransform>());

            var events = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
            events.transform.SetParent(root.transform, false);
            events.SetActive(false);

            UiKit.Set(root.AddComponent<PauseMenu>(), ("_root", panel.gameObject), ("_settings", view.GetComponent<SettingsView>()),
                ("_resume", resume), ("_openSettings", settings), ("_leave", leave), ("_eventSystem", events));
            return Save(root, PausePrefab);
        }

        private static GameObject BuildNotebook()
        {
            var root = UiKit.Canvas("Notebook", NotebookOrder);
            Object.DestroyImmediate(root.GetComponent<GraphicRaycaster>()); // Tıklanmaz; sayfa tekerlekle döner.
            var paper = UiKit.Panel("Paper", root.transform, Vector2.zero, new Vector2(780f, 560f), UiKit.Cream).rectTransform;
            paper.anchorMin = paper.anchorMax = new Vector2(0.5f, 0f);
            paper.pivot = new Vector2(0.5f, 0f);

            var spine = UiKit.Panel("Spine", paper, new Vector2(-364f, 0f), new Vector2(36f, 560f), UiKit.Red);
            spine.raycastTarget = false;
            var rule = UiKit.Rect("Rule", paper, new Vector2(18f, 184f), new Vector2(680f, 3f)).gameObject.AddComponent<Image>();
            rule.color = UiKit.CreamDark;
            rule.raycastTarget = false;

            var title = UiKit.Text("Title", paper, new Vector2(18f, 222f), new Vector2(680f, 64f), 42f, UiKit.Red, null, TextAlignmentOptions.MidlineLeft);
            title.fontStyle = FontStyles.Bold;
            var body = UiKit.Text("Body", paper, new Vector2(18f, -22f), new Vector2(680f, 400f), 28f, UiKit.Ink, null, TextAlignmentOptions.TopLeft);
            var page = UiKit.Text("Page", paper, new Vector2(300f, -252f), new Vector2(120f, 36f), 22f, UiKit.Ink, null, TextAlignmentOptions.MidlineRight);
            UiKit.Text("Hint", paper, new Vector2(-120f, -252f), new Vector2(400f, 36f), 22f, UiKit.Ink, "notebook.hint", TextAlignmentOptions.MidlineLeft)
                .fontStyle = FontStyles.Italic;
            UiKit.Set(root.AddComponent<NotebookController>(), ("_paper", paper), ("_title", title), ("_body", body), ("_pageNumber", page));
            return Save(root, NotebookPrefab);
        }

        /// <summary>
        /// Gün sonu ekranlarının düğmelerini ortak görünüme getirir; defter ve gazete açıkken fareyi serbest bırakan bileşeni ekler.
        /// </summary>
        private static void EditScreen<T>(string path, string primary) where T : Component
        {
            using var scope = new PrefabUtility.EditPrefabContentsScope(path);
            UiKit.Scale(scope.prefabContentsRoot.GetComponent<CanvasScaler>());
            foreach (var button in scope.prefabContentsRoot.GetComponentsInChildren<Button>(true))
            {
                UiKit.Style(button, button.name == primary, 30f);
                if (button.GetComponentInParent<HorizontalLayoutGroup>(true) is { } row)
                {
                    row.childForceExpandHeight = false; // Düğmeler satır boyunca uzayıp kareye dönmesin.
                }
            }

            if (typeof(T) == typeof(MonoBehaviour))
            {
                return;
            }

            foreach (var plate in scope.prefabContentsRoot.GetComponentsInChildren<Image>(true).Where(i => i.name == "Book"))
            {
                UiKit.Plate(plate, UiKit.Cream, 0.3f);
            }

            var view = scope.prefabContentsRoot.GetComponentInChildren<T>(true);
            var shown = (GameObject)new SerializedObject(view).FindProperty("_root").objectReferenceValue;
            if (shown.GetComponent<FreeCursorWhileShown>() == null)
            {
                shown.AddComponent<FreeCursorWhileShown>();
            }
        }

        private static void AddFieldOfView()
        {
            using var scope = new PrefabUtility.EditPrefabContentsScope(PlayerPath);
            var camera = scope.prefabContentsRoot.GetComponentInChildren<Camera>(true);
            if (camera.GetComponent<MrWashee.Player.OwnerFieldOfView>() == null)
            {
                camera.gameObject.AddComponent<MrWashee.Player.OwnerFieldOfView>();
            }
        }

        private static void StyleMainMenu(GameObject settingsPrefab)
        {
            var scene = EditorSceneManager.OpenScene(Scenes + "MainMenu.unity", OpenSceneMode.Single);
            var canvas = Find<Canvas>(scene, "Canvas").transform;
            UiKit.Scale(canvas.GetComponent<CanvasScaler>());
            Background(canvas, "Background", 0);

            // Sol kart: başlık, düğmeler, dil.
            var card = Child(canvas, "Card", 1);
            UiKit.Plate(Ensure<Image>(card), UiKit.Cream, 0.3f);
            Place(card, new Vector2(400f, 0f), new Vector2(640f, 940f), new Vector2(0f, 0.5f));

            var title = Find<TMP_Text>(scene, "Greeting");
            UiKit.Localize(title, "menu.title");
            UiKit.Style(title, 58f, UiKit.Red, true);
            title.alignment = TextAlignmentOptions.Center;
            Place(title.rectTransform, new Vector2(400f, 380f), new Vector2(580f, 100f), new Vector2(0f, 0.5f));
            var subtitle = canvas.Find("Subtitle") != null
                ? canvas.Find("Subtitle").GetComponent<TMP_Text>()
                : UiKit.Text("Subtitle", canvas, Vector2.zero, Vector2.zero, 28f, UiKit.Ink, "menu.subtitle");
            subtitle.fontStyle = FontStyles.Italic;
            Place(subtitle.rectTransform, new Vector2(400f, 312f), new Vector2(580f, 44f), new Vector2(0f, 0.5f));

            var settings = canvas.Find("SettingsPanel") != null
                ? canvas.Find("SettingsPanel").gameObject
                : (GameObject)PrefabUtility.InstantiatePrefab(settingsPrefab, canvas);
            UiKit.Stretch(settings.GetComponent<RectTransform>());
            var open = Find<Button>(scene, "Button_settings");
            if (open == null)
            {
                open = UiKit.Button("Button_settings", canvas, Vector2.zero, Vector2.zero, "menu.main.settings");
                UnityEventTools.AddPersistentListener(open.onClick, settings.GetComponent<SettingsView>().Open);
            }

            var y = 210f;
            foreach (var name in new[] { "Button_continue", "Button_play", "Button_explore", "Button_settings", "Button_quit" })
            {
                var button = Find<Button>(scene, name);
                UiKit.Style(button, name == "Button_play", 34f);
                Place((RectTransform)button.transform, new Vector2(400f, y), new Vector2(500f, 86f), new Vector2(0f, 0.5f));
                y -= 106f;
            }

            foreach (var (name, x) in new[] { ("Button_tr", 270f), ("Button_en", 530f) })
            {
                var button = Find<Button>(scene, name);
                UiKit.Style(button, false, 26f);
                Place((RectTransform)button.transform, new Vector2(x, -385f), new Vector2(240f, 64f), new Vector2(0f, 0.5f));
            }

            var list = (RectTransform)Find<Image>(scene, "ContinuePanel").transform;
            UiKit.Plate(list.GetComponent<Image>(), UiKit.Cream, 0.3f);
            Ensure<CanvasGroup>(list);
            Ensure<PanelFade>(list);
            Place(list, new Vector2(1030f, 40f), new Vector2(560f, 480f), new Vector2(0f, 0.5f));
            UiKit.Style(Find<Button>(scene, "ContinueEntryTemplate"), false, 26f);
            settings.transform.SetAsLastSibling();
            Sounds(canvas);
            Save(scene);
        }

        private static void StyleLobby()
        {
            var scene = EditorSceneManager.OpenScene(Scenes + "Lobby.unity", OpenSceneMode.Single);
            var canvas = Find<Canvas>(scene, "Canvas").transform;
            UiKit.Scale(canvas.GetComponent<CanvasScaler>());
            Background(canvas, "Background", 0);
            var card = Child(canvas, "Card", 1);
            UiKit.Plate(Ensure<Image>(card), UiKit.Cream, 0.3f);
            Place(card, Vector2.zero, new Vector2(1700f, 1020f), new Vector2(0.5f, 0.5f));

            foreach (var button in All<Button>(scene))
            {
                UiKit.Style(button, button.name == "StartButton" || button.name == "HostButton", button.name.StartsWith("Role_") ? 30f : 32f);
            }

            foreach (var text in All<TMP_Text>(scene).Where(t => t.GetComponentInParent<Button>(true) == null))
            {
                var title = text.name == "Title" || text.name == "LostTitle";
                var main = title && text.transform.parent == canvas;
                UiKit.Style(text, main ? 56f : title ? 38f : 32f, title || text.name == "Warning" ? UiKit.Red : UiKit.Ink, title);
            }

            var picker = All<MonoBehaviour>(scene).First(b => b != null && b.GetType().Name == "RolePickerView");
            UiKit.Set(picker, ("_freeColor", UiKit.CreamDark), ("_mineColor", UiKit.Red),
                ("_takenColor", new Color(0.78f, 0.73f, 0.65f)), ("_textColor", UiKit.Ink), ("_mineTextColor", UiKit.Cream));
            var hint = picker.transform.Find("Hint") != null
                ? picker.transform.Find("Hint").GetComponent<TMP_Text>()
                : UiKit.Text("Hint", picker.transform, new Vector2(0f, -225f), new Vector2(1500f, 70f), 28f, UiKit.Ink);
            hint.fontStyle = FontStyles.Italic;
            foreach (var (role, key) in new[]
                     {
                         ("Laundromat", "laundromat"), ("Brawler", "brawler"), ("CheatSpotter", "cheat_spotter"), ("Cashier", "cashier"),
                         ("Bartender", "bartender")
                     })
            {
                UiKit.Hint(Find<Button>(scene, "Role_" + role), "roles.desc." + key, hint);
            }

            Sounds(canvas);
            Save(scene);
        }

        private static void PlaceInVenue(params GameObject[] prefabs)
        {
            var scene = EditorSceneManager.OpenScene(Scenes + "Venue.unity", OpenSceneMode.Single);
            foreach (var prefab in prefabs.Where(p => scene.GetRootGameObjects().All(r => r.name != p.name)))
            {
                PrefabUtility.InstantiatePrefab(prefab, scene);
                EditorSceneManager.MarkSceneDirty(scene);
            }

            StyleVenueScreens(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Upgrades ya da Build Modu kurulumundan sonra: ekranlar yeniden menülerin renklerini alır.</summary>
        [MenuItem("MrWashee/Kurulum/Menüler (yalnızca mekan ekranları)")]
        public static void RunVenueScreens()
        {
            var scene = EditorSceneManager.OpenScene(Scenes + "Venue.unity", OpenSceneMode.Single);
            StyleVenueScreens(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }

        /// <summary>Geliştirme ve build ekranları sahnede durur (Upgrades kurulumu kurar); yalnızca renkleri burada.</summary>
        private static void StyleVenueScreens(Scene scene)
        {
            foreach (var name in new[] { "Upgrades_Screen", "Build_Screen" })
            {
                StylePanel(Find<Canvas>(scene, name));
            }
        }

        private static void StylePanel(Canvas canvas)
        {
            UiKit.Scale(canvas.GetComponent<CanvasScaler>());
            var root = canvas.transform.Find("Root/Panel") != null ? canvas.transform.Find("Root/Panel") : canvas.transform.Find("Root");
            UiKit.Plate(root.GetComponent<Image>(), UiKit.Cream, 0.3f);
            foreach (var text in root.GetComponentsInChildren<TMP_Text>(true).Where(t => t.GetComponentInParent<Button>(true) == null))
            {
                text.color = text.name == "Title" || text.name == "Status" ? UiKit.Red : UiKit.Ink;
            }

            foreach (var button in root.GetComponentsInChildren<Button>(true))
            {
                UiKit.Style(button, button.name == "DoneButton" || button.name == "Close", button.GetComponentInChildren<TMP_Text>(true).fontSize);
                button.GetComponentInChildren<TMP_Text>(true).margin = new Vector4(8f, 2f, 8f, 2f);
            }

            foreach (var image in root.GetComponentsInChildren<Image>(true))
            {
                if (image.name == "RowTemplate")
                {
                    UiKit.Plate(image, new Color(0.93f, 0.86f, 0.72f), 0.6f);
                }
                else if (image.name == "Scrollbar" || image.name == "Handle")
                {
                    UiKit.Plate(image, image.name == "Handle" ? UiKit.Red : UiKit.CreamDark, 1f);
                }
            }

            var hint = canvas.transform.Find("Hint");
            if (hint != null)
            {
                // Geliştirme panelinin altında kalmasın, zemin ne olursa olsun okunsun.
                var rect = (RectTransform)hint;
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, 60f);
                hint.GetComponent<TMP_Text>().fontSharedMaterial = hint.GetComponent<TMP_Text>().font.material;
            }
        }

        private static void Background(Transform canvas, string name, int index)
        {
            var rect = Child(canvas, name, index);
            UiKit.Stretch(rect);
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>(BackgroundPath);
            var image = Ensure<RawImage>(rect);
            image.texture = picture;
            image.color = picture != null ? Color.white : new Color(0.2f, 0.13f, 0.1f);
            image.raycastTarget = false;
            var fit = Ensure<AspectRatioFitter>(rect);
            fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            fit.aspectRatio = 16f / 9f;
        }

        private static void Sounds(Transform canvas)
        {
            var rect = Child(canvas, "MenuSounds", canvas.childCount);
            var source = Ensure<AudioSource>(rect);
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.outputAudioMixerGroup = AssetDatabase.LoadAssetAtPath<AudioMixer>(MixerPath).FindMatchingGroups("Ui").FirstOrDefault();
            UiKit.Set(Ensure<MenuSounds>(rect), ("_click", AssetDatabase.LoadAssetAtPath<AudioClip>(ClickPath)));
        }

        private static RectTransform Child(Transform parent, string name, int index)
        {
            var child = (RectTransform)parent.Find(name);
            child = child != null ? child : UiKit.Rect(name, parent, Vector2.zero, Vector2.zero);
            child.SetSiblingIndex(Mathf.Min(index, parent.childCount - 1));
            return child;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size, Vector2 anchor)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static T Ensure<T>(Component target) where T : Component =>
            target.TryGetComponent<T>(out var found) ? found : target.gameObject.AddComponent<T>();

        private static T[] All<T>(Scene scene) where T : Component =>
            scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<T>(true)).ToArray();

        private static T Find<T>(Scene scene, string name) where T : Component => All<T>(scene).FirstOrDefault(c => c.name == name);

        private static GameObject Save(GameObject root, string path)
        {
            var prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void Save(Scene scene)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
    }
}
