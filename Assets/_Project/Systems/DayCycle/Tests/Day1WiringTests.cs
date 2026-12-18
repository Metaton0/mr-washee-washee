using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MrWashee.DayCycle.Tests
{
    /// <summary>#26, #27: 1. ve 2. günün parçaları Venue'de ve oyunun gün listesinde.</summary>
    public sealed class Day1WiringTests
    {
        private const string VenuePath = "Assets/_Project/Scenes/Venue.unity";

        [Test]
        public void Day1_IsDayOne_AndInTheSessionDayList()
        {
            var day1 = AssetDatabase.LoadAssetAtPath<DayDefinition>("Assets/_Project/Systems/DayCycle/Data/Day1.asset");
            Assert.IsNotNull(day1);
            Assert.AreEqual(1, day1.DayNumber);
            var session = System.IO.File.ReadAllText("Assets/_Project/Systems/Session/Data/SessionConfig.asset");
            StringAssert.Contains(AssetDatabase.AssetPathToGUID("Assets/_Project/Systems/DayCycle/Data/Day1.asset"), session);
        }

        [Test]
        public void Day2_BringsTheScriptedCheater_AndIsInTheSessionDayList()
        {
            const string path = "Assets/_Project/Systems/DayCycle/Data/Day2.asset";
            var day2 = AssetDatabase.LoadAssetAtPath<DayDefinition>(path);
            Assert.IsNotNull(day2);
            var plan = day2.ToPlan();
            Assert.AreEqual(2, plan.DayNumber);
            Assert.IsTrue(plan.Events.Any(e => e.EventId == "cheater_arrives"), "2. gün senaryolu hileci olayı yok.");
            var session = System.IO.File.ReadAllText("Assets/_Project/Systems/Session/Data/SessionConfig.asset");
            StringAssert.Contains(AssetDatabase.AssetPathToGUID(path), session);
        }

        [Test]
        public void Venue_HasOldMan_Machines_AndTables()
        {
            var open = UnityEngine.SceneManagement.SceneManager.GetSceneByPath(VenuePath);
            var wasOpen = open.isLoaded;
            var scene = wasOpen ? open : EditorSceneManager.OpenScene(VenuePath, OpenSceneMode.Additive);
            try
            {
                var behaviours = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<MonoBehaviour>(true)).ToList();
                var oldMan = behaviours.FirstOrDefault(b => b != null && b.GetType().Name == "OldManController");
                Assert.IsNotNull(oldMan, "Venue'de OldManController yok.");
                var so = new SerializedObject(oldMan);
                Assert.IsNotNull(so.FindProperty("_config").objectReferenceValue);
                Assert.IsNotNull(so.FindProperty("_prefab").objectReferenceValue);
                Assert.IsNotNull(so.FindProperty("_standSpot").objectReferenceValue);

                var controller = behaviours.FirstOrDefault(b => b != null && b.GetType().Name == "MachinesController");
                Assert.IsNotNull(controller, "Venue'de MachinesController yok.");
                var machines = behaviours.Where(b => b != null && b.GetType().Name == "LaundryMachineInteractable").ToList();
                // 3 makine 1. günden çalışır (MachineConfig); 4. yer "Yeni çamaşır makinesi" geliştirmesiyle açılır (#126).
                Assert.AreEqual(4, machines.Count);
                var indices = machines.Select(m =>
                {
                    var mso = new SerializedObject(m);
                    Assert.AreSame(controller, mso.FindProperty("_controller").objectReferenceValue);
                    Assert.IsNotNull(mso.FindProperty("_brokenIndicator").objectReferenceValue);
                    return mso.FindProperty("_machineIndex").intValue;
                }).OrderBy(i => i).ToArray();
                CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, indices);

                Assert.IsTrue(behaviours.Any(b => b != null && b.GetType().Name == "TablesController"), "Venue'de TablesController yok.");
                Assert.IsTrue(behaviours.Any(b => b != null && b.GetType().Name == "EntryController"), "Venue'de kapı masası yok.");
            }
            finally
            {
                if (!wasOpen)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
    }
}
