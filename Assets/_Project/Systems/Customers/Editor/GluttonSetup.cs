using MrWashee.Shared;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace MrWashee.Customers.Editor
{
    /// <summary>
    /// Obur misafiri kurar (#159, öneri): müşteri tipi, geliş planı, cümleler, masa payı ve bar iştahı. Sayılar yalnızca ilk
    /// kurulumda yazılır; sonra asset'lerden ayarlanır. Tekrar çalıştırmak güvenli. Menü <c>MrWashee/Kurulum/Obur Misafir</c>.
    /// </summary>
    public static class GluttonSetup
    {
        private const string Systems = "Assets/_Project/Systems/";
        public const string TypePath = Systems + "Customers/Data/GluttonCustomer.asset";

        private static readonly string[][] Texts =
        {
            new[] { "entry.glutton.line1", "{0} yahnisi var mı? Kokusu sokaktan geliyor.", "Got any {0} stew? I smelled it from the street." },
            new[] { "entry.glutton.line2", "Geçen {0} dediler, ben tabak sandım. Açım.", "Someone said {0}, I heard \"plate\". I'm starving." },
            new[] { "entry.glutton.line3", "Bir {0}, yanına da ne varsa. Oyun mu? Oynarız bir el.", "One {0}, and whatever comes with it. Cards? Sure, one hand." },
            new[] { "glutton.table.line1", "Bir tabak daha alayım.", "I'll have another plate." },
            new[] { "glutton.table.line2", "Böreğin yanına çay yok mu?", "No tea with the pastry?" },
            new[] { "glutton.table.line3", "Siz oynayın, ben yiyorum.", "You play. I'm eating." },
            new[] { "glutton.table.line4", "Bu porsiyonlar küçülmüş.", "These portions got smaller." },
            new[] { "glutton.table.line5", "Kartlar yağlandıysa kusura bakmayın.", "Sorry if the cards got greasy." }
        };

        [MenuItem("MrWashee/Kurulum/Obur Misafir")]
        public static void Run()
        {
            var type = AssetDatabase.LoadAssetAtPath<CustomerTypeDefinition>(TypePath);
            if (type == null)
            {
                type = ScriptableObject.CreateInstance<CustomerTypeDefinition>();
                AssetDatabase.CreateAsset(type, TypePath);
                var so = new SerializedObject(type);
                so.FindProperty("_id").stringValue = CustomerTypeIds.Glutton;
                so.FindProperty("_destination").enumValueIndex = (int)CustomerDestination.Casino;
                so.FindProperty("_baseMood").floatValue = 60f;
                so.FindProperty("_waitMoodLossPer10s").floatValue = 5f;
                so.FindProperty("_serviceSecondsMin").floatValue = 150f;
                so.FindProperty("_serviceSecondsMax").floatValue = 200f;
                so.FindProperty("_walkSpeed").floatValue = 1.1f;
                so.FindProperty("_lookId").stringValue = CustomerTypeIds.Glutton;
                so.FindProperty("_tableMoodLossPer10s").floatValue = 4f;
                so.FindProperty("_greyboxColor").colorValue = new Color(0.85f, 0.78f, 0.6f);
                var lines = so.FindProperty("_tableLineKeys");
                lines.arraySize = 5;
                for (var i = 0; i < 5; i++)
                {
                    lines.GetArrayElementAtIndex(i).stringValue = "glutton.table.line" + (i + 1);
                }

                so.ApplyModifiedPropertiesWithoutUndo();
            }

            AddToArrivals(type);
            AddLines();
            AddRow(Systems + "Tables/Data/TableConfig.asset", "_playShares", row => row.FindPropertyRelative("Share").floatValue = 0.1f);
            AddRow(Systems + "Bar/Data/BarConfig.asset", "_appetites", row =>
            {
                row.FindPropertyRelative("Price").intValue = 12;
                row.FindPropertyRelative("MoodGain").floatValue = 15f;
                row.FindPropertyRelative("PlayTimeBonus").floatValue = 0.05f;
                row.FindPropertyRelative("MaxEffective").intValue = 10;
            });
            AddTexts();
            AssetDatabase.SaveAssets();
            Debug.Log("[GluttonSetup] Tamam");
        }

        /// <summary>Her gün bir tane.</summary>
        private static void AddToArrivals(CustomerTypeDefinition type)
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(Systems + "Customers/Data/CustomerArrivalConfig.asset"));
            var days = so.FindProperty("_days");
            for (var i = 0; i < days.arraySize; i++)
            {
                var counts = days.GetArrayElementAtIndex(i).FindPropertyRelative("Counts");
                var found = false;
                for (var j = 0; j < counts.arraySize; j++)
                {
                    found |= counts.GetArrayElementAtIndex(j).FindPropertyRelative("Type").objectReferenceValue == type;
                }

                if (!found)
                {
                    counts.arraySize++;
                    var row = counts.GetArrayElementAtIndex(counts.arraySize - 1);
                    row.FindPropertyRelative("Type").objectReferenceValue = type;
                    row.FindPropertyRelative("Count").intValue = 1;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AddLines()
        {
            AddRow(Systems + "Entry/Data/EntryConfig.asset", "_typeLines", row =>
            {
                row.FindPropertyRelative("_words").intValue = 1; // Şifreyi doğru söyler (WordSource.Password).
                var keys = row.FindPropertyRelative("_lineKeys");
                keys.arraySize = 3;
                for (var i = 0; i < 3; i++)
                {
                    keys.GetArrayElementAtIndex(i).stringValue = "entry.glutton.line" + (i + 1);
                }
            }, "_typeId");
        }

        private static void AddRow(string assetPath, string listName, System.Action<SerializedProperty> fill, string idName = "TypeId")
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath));
            var list = so.FindProperty(listName);
            for (var i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).FindPropertyRelative(idName).stringValue == CustomerTypeIds.Glutton)
                {
                    return;
                }
            }

            list.arraySize++;
            var row = list.GetArrayElementAtIndex(list.arraySize - 1);
            row.FindPropertyRelative(idName).stringValue = CustomerTypeIds.Glutton;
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
                    var value = table.LocaleIdentifier.Code == "tr" ? row[1] : row[2];
                    var entry = table.GetEntry(row[0]);
                    if (entry == null)
                    {
                        table.AddEntry(row[0], value);
                    }
                    else if (string.IsNullOrEmpty(entry.Value))
                    {
                        entry.Value = value;
                    }

                    EditorUtility.SetDirty(table);
                }
            }

            EditorUtility.SetDirty(collection.SharedData);
        }
    }
}
