using System;
using MrWashee.Shared;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace MrWashee.Customers.Editor
{
    /// <summary>
    /// Rastgele olayların getirdiği müşterileri kurar (docs/30, öneri): düğün kafilesi, ünlü konuk ve hayranları, elektrik
    /// kesilince söylenenler. Sayılar yalnızca ilk kurulumda yazılır. Menü <c>MrWashee/Kurulum/Olay Misafirleri</c>.
    /// </summary>
    public static class EventGuestsSetup
    {
        private const string Systems = "Assets/_Project/Systems/";
        private const string FlowPath = Systems + "Customers/Data/CustomerFlowConfig.asset";

        private static readonly string[][] Texts =
        {
            new[] { "entry.wedding.line1", "Düğünden geliyoruz, {0} lazım! Oyna oyna kurudu boğaz.", "Straight from the wedding, we need {0}! All that dancing." },
            new[] { "entry.wedding.line2", "Gelin dedi ki \"{0}\". Ben anlamadım ama söylüyorum.", "The bride said \"{0}\". No idea why, but I'm saying it." },
            new[] { "entry.wedding.line3", "Takıları bozdurduk, {0} nerede?", "We cashed in the gifts. Where's the {0}?" },
            new[] { "wedding.table.line1", "Damadın şerefine!", "To the groom!" },
            new[] { "wedding.table.line2", "Halay bitti, kağıtlar gelsin!", "Dancing's over, bring the cards!" },
            new[] { "wedding.table.line3", "Çeyrek altın oynuyorum, olur mu?", "I'm betting a gold coin. Is that fine?" },
            new[] { "wedding.table.line4", "Kaynanam duymasın.", "Don't tell my mother-in-law." },
            new[] { "entry.celebrity.line1", "Canım, {0}. Fotoğraf yok lütfen.", "Darling, {0}. No photos, please." },
            new[] { "entry.celebrity.line2", "{0} diyecektim… Beni tanıdın mı? Tanımadın say.", "I was told to say {0}… You recognise me? No you don't." },
            new[] { "celebrity.table.line1", "Ben kaybetmem, canım. Unuturum.", "I don't lose, darling. I forget." },
            new[] { "celebrity.table.line2", "Işık biraz soldan gelsin.", "The light should come from the left." },
            new[] { "celebrity.table.line3", "Bu eli anılarıma yazacağım.", "This hand goes in my memoirs." },
            new[] { "customers.dark.line1", "Ne oldu, elektrik mi gitti?", "What happened, did the power go out?" },
            new[] { "customers.dark.line2", "Sigorta atmıştır. Kutusu arkada, depoda olur.", "Must be the breaker. The box is usually out back, in the storeroom." },
            new[] { "customers.dark.line3", "Çorabımın teki içeride kaldı!", "One of my socks is still in there!" },
            new[] { "customers.dark.line4", "Kim bastı ayağıma?", "Who stepped on my foot?" },
            new[] { "customers.dark.line5", "Faturayı ödemediniz mi?", "Did you forget to pay the bill?" }
        };

        [MenuItem("MrWashee/Kurulum/Olay Misafirleri")]
        public static void Run()
        {
            AddTexts();
            var wedding = Type("WeddingGuest", CustomerTypeIds.Wedding, string.Empty, 85f, 110f, 150f, 1.3f, "wedding.table.line", 4);
            var celebrity = Type("CelebrityGuest", CustomerTypeIds.Celebrity, "diva", 70f, 170f, 220f, 0.95f, "celebrity.table.line", 3);
            AddLines(CustomerTypeIds.Wedding, "entry.wedding.line", 3);
            AddLines(CustomerTypeIds.Celebrity, "entry.celebrity.line", 2);
            AddRow(Systems + "Tables/Data/TableConfig.asset", "_playShares", "TypeId", CustomerTypeIds.Celebrity, row => row.FindPropertyRelative("Share").floatValue = 3f);

            var laundry = AssetDatabase.LoadAssetAtPath<CustomerTypeDefinition>(Systems + "Customers/Data/LaundryCustomer.asset");
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<CustomerFlowConfig>(FlowPath));
            var guests = so.FindProperty("_eventGuests");
            if (guests.arraySize == 0)
            {
                Guests(guests, RandomEventIds.Wedding, wedding, 6, 14f, true);
                Guests(guests, RandomEventIds.Celebrity, celebrity, 1, 0f, false);
                Guests(guests, RandomEventIds.Celebrity, laundry, 4, 10f, true);
            }

            var dark = so.FindProperty("_darkLines");
            if (dark.arraySize == 0)
            {
                Keys(dark, "customers.dark.line", 5);
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("[EventGuestsSetup] Tamam");
        }

        private static CustomerTypeDefinition Type(string asset, string id, string look, float mood, float playMin, float playMax, float speed, string lines, int lineCount)
        {
            var path = Systems + "Customers/Data/" + asset + ".asset";
            var type = AssetDatabase.LoadAssetAtPath<CustomerTypeDefinition>(path);
            if (type != null)
            {
                return type;
            }

            type = ScriptableObject.CreateInstance<CustomerTypeDefinition>();
            AssetDatabase.CreateAsset(type, path);
            var so = new SerializedObject(type);
            so.FindProperty("_id").stringValue = id;
            so.FindProperty("_destination").enumValueIndex = (int)CustomerDestination.Casino;
            so.FindProperty("_baseMood").floatValue = mood;
            so.FindProperty("_waitMoodLossPer10s").floatValue = 5f;
            so.FindProperty("_serviceSecondsMin").floatValue = playMin;
            so.FindProperty("_serviceSecondsMax").floatValue = playMax;
            so.FindProperty("_walkSpeed").floatValue = speed;
            so.FindProperty("_lookId").stringValue = look;
            so.FindProperty("_tableMoodLossPer10s").floatValue = 3f;
            Keys(so.FindProperty("_tableLineKeys"), lines, lineCount);
            so.ApplyModifiedPropertiesWithoutUndo();
            return type;
        }

        private static void Guests(SerializedProperty list, string eventId, CustomerTypeDefinition type, int count, float seconds, bool scaled)
        {
            list.arraySize++;
            var row = list.GetArrayElementAtIndex(list.arraySize - 1);
            row.FindPropertyRelative("EventId").stringValue = eventId;
            row.FindPropertyRelative("Type").objectReferenceValue = type;
            row.FindPropertyRelative("Count").intValue = count;
            row.FindPropertyRelative("Seconds").floatValue = seconds;
            row.FindPropertyRelative("Scaled").boolValue = scaled;
        }

        private static void AddLines(string typeId, string prefix, int count) =>
            AddRow(Systems + "Entry/Data/EntryConfig.asset", "_typeLines", "_typeId", typeId, row =>
            {
                row.FindPropertyRelative("_words").intValue = 1; // Şifreyi doğru söyler (WordSource.Password).
                Keys(row.FindPropertyRelative("_lineKeys"), prefix, count);
            });

        private static void Keys(SerializedProperty list, string prefix, int count)
        {
            list.arraySize = count;
            for (var i = 0; i < count; i++)
            {
                list.GetArrayElementAtIndex(i).stringValue = prefix + (i + 1);
            }
        }

        private static void AddRow(string assetPath, string listName, string idName, string id, Action<SerializedProperty> fill)
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath));
            var list = so.FindProperty(listName);
            for (var i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative(idName).stringValue == id)
                {
                    return;
                }
            }

            list.arraySize++;
            var row = list.GetArrayElementAtIndex(list.arraySize - 1);
            row.FindPropertyRelative(idName).stringValue = id;
            fill(row);
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddTexts()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(LocTables.Customers);
            foreach (var row in Texts)
            {
                if (collection.SharedData.GetEntry(row[0]) == null)
                {
                    collection.SharedData.AddKey(row[0]);
                }

                foreach (var table in collection.StringTables)
                {
                    if (table.GetEntry(row[0]) == null)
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
