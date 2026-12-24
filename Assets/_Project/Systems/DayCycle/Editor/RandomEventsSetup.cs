using MrWashee.Shared;
using UnityEditor;
using UnityEngine;

namespace MrWashee.DayCycle.Editor
{
    /// <summary>
    /// Rastgele olay havuzunu kurar ve oturuma bağlar (docs/30, öneri). Satırlar yalnızca eksikse eklenir; sayılar sonra
    /// asset'ten ayarlanır. Menü <c>MrWashee/Kurulum/Rastgele Olaylar</c>.
    /// </summary>
    public static class RandomEventsSetup
    {
        public const string PoolPath = "Assets/_Project/Systems/DayCycle/Data/RandomEventPool.asset";
        private const string SessionPath = "Assets/_Project/Systems/Session/Data/SessionConfig.asset";

        // Olay, en erken gün, sıklık. Polis olayları polisin geldiği günden (4), sepetçi tanıtıldığı günden (5) sonra.
        private static readonly (string id, int fromDay, float weight)[] Events =
        {
            (RandomEventIds.PowerCut, 2, 1f), (RandomEventIds.Wedding, 2, 1f), (RandomEventIds.MachineLeak, 2, 1f),
            (RandomEventIds.Celebrity, 2, 0.7f), ("cheater_arrives", 3, 0.8f), (RandomEventIds.Inspector, 4, 0.6f),
            (RandomEventIds.GrocerTip, 4, 0.6f), ("basket_carrier", 6, 0.6f)
        };

        [MenuItem("MrWashee/Kurulum/Rastgele Olaylar")]
        public static void Run()
        {
            var pool = AssetDatabase.LoadAssetAtPath<RandomEventPool>(PoolPath);
            if (pool == null)
            {
                pool = ScriptableObject.CreateInstance<RandomEventPool>();
                AssetDatabase.CreateAsset(pool, PoolPath);
            }

            var so = new SerializedObject(pool);
            var rows = so.FindProperty("_events");
            foreach (var (id, fromDay, weight) in Events)
            {
                if (!Has(rows, id))
                {
                    rows.arraySize++;
                    var row = rows.GetArrayElementAtIndex(rows.arraySize - 1);
                    row.FindPropertyRelative("EventId").stringValue = id;
                    row.FindPropertyRelative("FromDay").intValue = fromDay;
                    row.FindPropertyRelative("Weight").floatValue = weight;
                }
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            var session = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(SessionPath));
            session.FindProperty("_randomEvents").objectReferenceValue = pool;
            session.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("[RandomEventsSetup] Tamam: " + pool.Events.Length + " olay");
        }

        private static bool Has(SerializedProperty rows, string id)
        {
            for (var i = 0; i < rows.arraySize; i++)
            {
                if (rows.GetArrayElementAtIndex(i).FindPropertyRelative("EventId").stringValue == id)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
