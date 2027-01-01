using MrWashee.Shared;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace MrWashee.Customers.Editor
{
    /// <summary>
    /// E ile konuşmayı kurar (#191, öneri): müşterinin cümleleri ve <see cref="CustomerTalk"/> bileşeni, sokaktaki yayanın
    /// selamları. Sayılar asset'te kalır, yeniden yazılmaz. Tekrar çalıştırmak güvenli. Menü <c>MrWashee/Kurulum/Konuşma</c>.
    /// </summary>
    public static class TalkSetup
    {
        private const string Systems = "Assets/_Project/Systems/";
        private const string DeskPath = "Assets/_Project/Systems/Entry/Prefabs/EntryDesk.prefab";
        private const string PrefabPath = Systems + "Customers/Prefabs/Customer.prefab";
        private const string FlowPath = Systems + "Customers/Data/CustomerFlowConfig.asset";
        private const string StreetPath = Systems + "Street/Data/StreetLifeConfig.asset";
        public const string ConfigPath = Systems + "Customers/Data/SmallTalkConfig.asset";

        private static readonly string[][] Prompts =
        {
            new[] { "customers.prompt.talk", "Konuş", "Talk" },
            new[] { "bar.moment.wants", "İçki istiyor", "Wants a drink" },
            new[] { "bar.moment.serve", "İçki ver", "Serve drink" },
            new[] { "street.prompt.greet", "Selam ver", "Say hi" },
            new[] { "entry.prompt.machine.full", "Boş makine yok", "No free machine" },
            new[] { "entry.prompt.casino.full", "Boş koltuk yok", "No free seat" }
        };

        // Cümleler tipi ele vermez: polis de, şifreli müşteri de aynı listeden konuşur.
        private static readonly (string Field, string Key, string[][] Lines)[] Topics =
        {
            ("_waiting", "talk.waiting", new[]
            {
                new[] { "Sıra bana gelene kadar çoraplar kendi kendine yıkanır.", "By the time it's my turn, these socks will wash themselves." },
                new[] { "Kolay gelsin usta. İşler nasıl?", "Keep it up, boss. How's business?" },
                new[] { "Bizim mahallede senden başka çamaşırcı kalmadı.", "You're the last laundromat left around here." },
                new[] { "Kediyi sevebiliyor muyuz?", "Are we allowed to pet the cat?" },
                new[] { "Burası sabun kokuyor. Başka ne kokacaktı zaten.", "Smells like soap in here. What else would it smell like." }
            }),
            ("_impatient", "talk.impatient", new[]
            {
                new[] { "Ben burada kök saldım.", "I've grown roots standing here." },
                new[] { "Biri daha öne geçerse giderim.", "One more person cuts in and I'm gone." },
                new[] { "Acele etme. Beklerken emekli oldum nasılsa.", "No rush. I retired while waiting." }
            }),
            ("_walking", "talk.walking", new[]
            {
                new[] { "Buradan değil mi?", "This way, right?" },
                new[] { "Tamam tamam, yolu buldum.", "Alright, alright, I found it." },
                new[] { "Sonra konuşalım, geç kaldım.", "Talk later, I'm late." }
            }),
            ("_atMachine", "talk.machine", new[]
            {
                new[] { "Bu makine benim gömleği yemez inşallah.", "Hope this thing doesn't eat my shirt." },
                new[] { "Beyazlarla renklileri karıştırdım. Olan oldu.", "I mixed whites with colours. What's done is done." },
                new[] { "Dönüşünü izlemek insanı dinlendiriyor.", "Watching it spin is kind of relaxing." },
                new[] { "Kırk derece mi, altmış mı? Ben hep elliye veriyorum.", "Forty degrees or sixty? I always go for fifty." }
            }),
            ("_leavingHappy", "talk.happy", new[]
            {
                new[] { "Eline sağlık, yine gelirim.", "Nice work, I'll be back." },
                new[] { "Komşulara söyleyeceğim burayı.", "I'll tell the neighbours about this place." },
                new[] { "Hadi bana müsaade.", "Right, I'm off." }
            }),
            ("_leavingUpset", "talk.upset", new[]
            {
                new[] { "Bir daha mı? Zor.", "Come back? Doubt it." },
                new[] { "Böyle esnaflık mı olur?", "Is this how you run a shop?" },
                new[] { "Şikayet yazacağım. Kalem bulunca.", "I'm writing a complaint. Once I find a pen." }
            })
        };

        private static readonly string[][] Greetings =
        {
            new[] { "Selam komşu.", "Hey, neighbour." },
            new[] { "Kolay gelsin, dükkan nasıl gidiyor?", "Hi there, how's the shop doing?" },
            new[] { "Sizin ışık geceleri hiç sönmüyor.", "Your lights never go out at night." },
            new[] { "Akşama yağmur varmış, çamaşır asma.", "They say rain tonight. Don't hang laundry." },
            new[] { "Geçen sizden çıkan biri çok neşeliydi. Deterjandan herhalde.", "Someone left your place awfully cheerful. Must be the detergent." },
            new[] { "Şimdi acelem var, dönüşte uğrarım.", "In a hurry, I'll stop by on the way back." },
            new[] { "Bu sokak eskiden daha sakindi.", "This street used to be quieter." },
            new[] { "Kediniz yine kaldırımı teftiş ediyordu.", "Your cat was inspecting the pavement again." }
        };

        [MenuItem("MrWashee/Kurulum/Konuşma")]
        public static void Run()
        {
            foreach (var row in Prompts)
            {
                AddText(LocTables.UI, row[0], row[1], row[2]);
            }

            var config = AssetDatabase.LoadAssetAtPath<SmallTalkConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<SmallTalkConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }

            var so = new SerializedObject(config);
            foreach (var (field, key, lines) in Topics)
            {
                SetLines(so.FindProperty(field), LocTables.Customers, key, lines);
            }

            so.ApplyModifiedPropertiesWithoutUndo();

            var flow = new SerializedObject(AssetDatabase.LoadAssetAtPath<CustomerFlowConfig>(FlowPath));
            flow.FindProperty("_smallTalk").objectReferenceValue = config;
            flow.ApplyModifiedPropertiesWithoutUndo();

            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var talk = root.GetComponent<CustomerTalk>();
                if (talk == null)
                {
                    talk = root.AddComponent<CustomerTalk>();
                }

                var link = new SerializedObject(talk);
                link.FindProperty("_config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<CustomerFlowConfig>(FlowPath);
                link.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            SetUpStreet();
            SetUpRouteButtons();
            AssetDatabase.SaveAssets();
            Debug.Log("[TalkSetup] Tamam");
        }

        /// <summary>Tezgahtaki "makineye" ve "gazinoya" düğmeleri yer yokken bunu yazar.</summary>
        private static void SetUpRouteButtons()
        {
            var root = PrefabUtility.LoadPrefabContents(DeskPath);
            try
            {
                foreach (var behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    var so = new SerializedObject(behaviour);
                    var full = so.FindProperty("_fullPromptKey");
                    var prompt = so.FindProperty("_promptKey");
                    if (full != null && prompt != null && !prompt.stringValue.EndsWith("refuse", System.StringComparison.Ordinal))
                    {
                        full.stringValue = prompt.stringValue + ".full";
                        so.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, DeskPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Yayanın balonu müşterininkiyle aynı yazı tipi ve malzemeyi kullanır.</summary>
        private static void SetUpStreet()
        {
            var agent = new SerializedObject(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath).GetComponent<CustomerAgent>());
            var street = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(StreetPath));
            street.FindProperty("_speechFont").objectReferenceValue = agent.FindProperty("_speechFont").objectReferenceValue;
            street.FindProperty("_speechBubble").objectReferenceValue = agent.FindProperty("_speechBubble").objectReferenceValue;
            SetLines(street.FindProperty("_greetings"), LocTables.Dialogue, "street.greet", Greetings);
            street.ApplyModifiedPropertiesWithoutUndo();
        }

        internal static void SetLines(SerializedProperty list, string table, string key, string[][] lines)
        {
            list.arraySize = lines.Length;
            for (var i = 0; i < lines.Length; i++)
            {
                var lineKey = key + ".line" + (i + 1);
                list.GetArrayElementAtIndex(i).stringValue = lineKey;
                AddText(table, lineKey, lines[i][0], lines[i][1]);
            }
        }

        /// <summary>Tabloda elle düzeltilmiş metne dokunmaz.</summary>
        internal static void AddText(string tableName, string key, string turkish, string english)
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(tableName);
            if (collection.SharedData.GetEntry(key) == null)
            {
                collection.SharedData.AddKey(key);
                EditorUtility.SetDirty(collection.SharedData);
            }

            foreach (var table in collection.StringTables)
            {
                var entry = table.GetEntry(key);
                if (entry != null && !string.IsNullOrEmpty(entry.Value))
                {
                    continue;
                }

                table.AddEntry(key, table.LocaleIdentifier.Code == LanguageCodes.Turkish ? turkish : english);
                EditorUtility.SetDirty(table);
            }
        }
    }
}
