using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Tables.Editor
{
    /// <summary>
    /// Her masa yerine (<c>BackRoom.prefab</c> <c>TableSlot_N</c>) masanın başındaki oyuncuyu gören algılayıcıyı koyar
    /// (<see cref="TableAttendanceZone"/>, <c>Venue.unity</c>'de <c>TablesController</c> altında). O olmadan ne masa bonusu işler ne de
    /// yalnız müşteri oyuncuyla oynar. Tekrar çalıştırılabilir. Unity kapalıyken:
    /// <c>-executeMethod MrWashee.Tables.Editor.TableZonesSetup.Run</c>.
    /// </summary>
    public static class TableZonesSetup
    {
        public const string ScenePath = "Assets/_Project/Scenes/Venue.unity";
        public const string ZonePrefix = "TableZone_";

        private const string BackRoomPath = "Assets/_Project/Systems/Venue/Prefabs/BackRoom.prefab";
        private const string SlotPrefix = "TableSlot_";

        [MenuItem("MrWashee/Kurulum/Masa başı algılama")]
        public static void Run()
        {
            var scene = OpenVenue();
            var controller = scene.GetRootGameObjects().Select(r => r.GetComponentInChildren<TablesController>(true)).FirstOrDefault(c => c != null);
            var room = AssetDatabase.LoadAssetAtPath<GameObject>(BackRoomPath);
            if (controller == null || room == null)
            {
                Debug.LogError("[TableZonesSetup] TablesController ya da BackRoom.prefab yok.");
                return;
            }

            var slots = room.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith(SlotPrefix, System.StringComparison.Ordinal)).ToArray();
            foreach (var slot in slots)
            {
                var number = int.Parse(slot.name.Substring(SlotPrefix.Length), System.Globalization.CultureInfo.InvariantCulture);
                var name = ZonePrefix + number;
                var zone = controller.transform.Find(name);
                if (zone == null)
                {
                    zone = new GameObject(name, typeof(TableAttendanceZone)).transform;
                    zone.SetParent(controller.transform, false);
                }

                zone.SetPositionAndRotation(slot.position, slot.rotation);
                var data = new SerializedObject(zone.GetComponent<TableAttendanceZone>());
                data.FindProperty("_controller").objectReferenceValue = controller;
                data.FindProperty("_tableIndex").intValue = number - 1;
                data.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[TableZonesSetup] {slots.Length} masanın başı algılanıyor ({ScenePath}).");
        }

        private static Scene OpenVenue()
        {
            var open = SceneManager.GetSceneByPath(ScenePath);
            return open.isLoaded ? open : EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
    }
}
