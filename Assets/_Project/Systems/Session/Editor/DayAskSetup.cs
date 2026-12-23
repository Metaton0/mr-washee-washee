using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace MrWashee.Session.Editor
{
    /// <summary>Gün düğmesinin "onay bekliyor" görünüşü ve metinleri (#176). Tekrar çalıştırılabilir.</summary>
    public static class DayAskSetup
    {
        private const string PrefabPath = "Assets/_Project/Systems/Session/Prefabs/DayButton.prefab";
        private const string ConfigPath = "Assets/_Project/Systems/Session/Data/SessionConfig.asset";
        private const string LampName = "AskLamp";

        private static readonly string[][] Texts =
        {
            new[] { DayPrompt.ApproveKey, "Arkadaşın günü bitirmek istiyor\nE · Onayla", "A friend wants to end the day\nE · Approve" },
            new[] { DayPrompt.WaitingKey, "Host'un onayı bekleniyor\nE · Zili çal", "Waiting for the host's approval\nE · Ring again" }
        };

        [MenuItem("MrWashee/Kurulum/Günü bitir isteği")]
        public static void Run()
        {
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var lamp = root.transform.Find(LampName);
                if (lamp == null)
                {
                    lamp = new GameObject(LampName, typeof(Light)).transform;
                    lamp.SetParent(root.transform, false);
                }

                // Kök ölçekli (0.25 × 0.12 × 0.25): lamba düğmenin ~30 cm üstünde.
                lamp.localPosition = new Vector3(0f, 2.5f, 0f);
                var light = lamp.GetComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, 0.22f, 0.12f);
                light.range = 1.8f;
                light.intensity = 0f;
                light.shadows = LightShadows.None;
                light.enabled = false;

                var button = new SerializedObject(root.GetComponent<DayButton>());
                button.FindProperty("_config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<SessionConfig>(ConfigPath);
                button.FindProperty("_body").objectReferenceValue = root.transform.Find("Model");
                button.FindProperty("_lamp").objectReferenceValue = light;
                button.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<SessionConfig>(ConfigPath));
            AddTexts();
            AssetDatabase.SaveAssets();
            Debug.Log("[DayAskSetup] Gün düğmesi hazır.");
        }

        private static void AddTexts()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection("UI");
            foreach (var row in Texts)
            {
                if (collection.SharedData.GetEntry(row[0]) == null)
                {
                    collection.SharedData.AddKey(row[0]);
                }

                foreach (var table in collection.StringTables)
                {
                    table.AddEntry(row[0], table.LocaleIdentifier.Code == "tr" ? row[1] : row[2]);
                    EditorUtility.SetDirty(table);
                }
            }

            EditorUtility.SetDirty(collection.SharedData);
        }
    }
}
