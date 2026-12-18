using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace MrWashee.DayCycle.Editor
{
    /// <summary>
    /// Demo günlerinin kurulumu (tekrar çalıştırılabilir): gün tanımlarını oluşturur/günceller ve oyunun gün listesine
    /// (<c>Session/Data/SessionConfig</c>) gün sırasıyla ekler. Var olanı günceller, kopya üretmez.
    /// </summary>
    public static class DayCycleSetup
    {
        private const string DataFolder = "Assets/_Project/Systems/DayCycle/Data/";
        private const string SessionConfigPath = "Assets/_Project/Systems/Session/Data/SessionConfig.asset";
        private const float OpenSeconds = 720f;

        /// <summary>Gün → olaylar (zaman sn, olay kimliği). docs/05, docs/11.</summary>
        private static readonly Dictionary<int, (float time, string id)[]> Days = new Dictionary<int, (float, string)[]>
        {
            { 1, new (float, string)[0] },
            // 2. gün: senaryolu (öğretici) hileci; ısrarcılar müşteri karışımından gelir (CustomerArrivalConfig).
            { 2, new[] { (180f, "cheater_arrives") } },
            { 3, new[] { (240f, "gang_arrives") } },
            { 5, new[] { (150f, "basket_carrier") } },
        };

        [MenuItem("MrWashee/Kurulum/DayCycle")]
        public static void Run()
        {
            var definitions = new List<DayDefinition>();
            foreach (var pair in Days)
            {
                definitions.Add(EnsureDay(pair.Key, pair.Value));
            }

            var config = AssetDatabase.LoadAssetAtPath<ScriptableObject>(SessionConfigPath);
            if (config == null)
            {
                Debug.LogError($"[DayCycleSetup] {SessionConfigPath} yok.");
                return;
            }

            var so = new SerializedObject(config);
            var days = so.FindProperty("_days");
            var existing = new List<DayDefinition>();
            for (var i = 0; i < days.arraySize; i++)
            {
                if (days.GetArrayElementAtIndex(i).objectReferenceValue is DayDefinition d && !existing.Contains(d))
                {
                    existing.Add(d);
                }
            }

            foreach (var d in definitions)
            {
                if (!existing.Contains(d))
                {
                    existing.Add(d);
                }
            }

            existing.Sort((a, b) => a.DayNumber.CompareTo(b.DayNumber));
            days.arraySize = existing.Count;
            for (var i = 0; i < existing.Count; i++)
            {
                days.GetArrayElementAtIndex(i).objectReferenceValue = existing[i];
            }

            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(config);
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[DayCycleSetup] Gün listesi: {string.Join(", ", existing.ConvertAll(d => d.name))}");
        }

        private static DayDefinition EnsureDay(int number, (float time, string id)[] events)
        {
            var path = $"{DataFolder}Day{number}.asset";
            var day = AssetDatabase.LoadAssetAtPath<DayDefinition>(path);
            var created = day == null;
            if (created)
            {
                day = ScriptableObject.CreateInstance<DayDefinition>();
                AssetDatabase.CreateAsset(day, path);
            }

            var so = new SerializedObject(day);
            so.FindProperty("_dayNumber").intValue = number;
            so.FindProperty("_openDurationSeconds").floatValue = OpenSeconds;
            var list = so.FindProperty("_events");
            list.arraySize = events.Length;
            for (var i = 0; i < events.Length; i++)
            {
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("_timeSeconds").floatValue = events[i].time;
                e.FindPropertyRelative("_eventId").stringValue = events[i].id;
            }

            if (so.ApplyModifiedPropertiesWithoutUndo())
            {
                EditorUtility.SetDirty(day);
                Debug.Log($"[DayCycleSetup] {(created ? "Oluşturuldu" : "Güncellendi")}: {path}");
            }

            return day;
        }
    }
}
