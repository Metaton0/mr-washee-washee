using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MrWashee.Gang.Tests
{
    /// <summary>Çete devireceği makineyi mekanın alt sahnesinde bulur (#187); çetenin kendi sahnesinde makine yok.</summary>
    public sealed class GangMachineSlotsTests
    {
        [Test]
        public void MachineSlots_AreFoundInTheOtherLoadedScenes()
        {
            var venue = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Venue.unity", OpenSceneMode.Additive);
            var laundromat = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Venue_Laundromat.unity", OpenSceneMode.Additive);
            try
            {
                GangController gang = null;
                foreach (var root in venue.GetRootGameObjects())
                {
                    gang = gang != null ? gang : root.GetComponentInChildren<GangController>(true);
                }

                Assert.IsNotNull(gang, "Venue sahnesinde GangController yok");
                var find = typeof(GangController).GetMethod("MachinePose", BindingFlags.Instance | BindingFlags.NonPublic);
                var pose = (Pose?)find.Invoke(gang, new object[] { 2 });

                Assert.IsTrue(pose.HasValue, "3. makinenin yeri bulunamadı");
                Transform slot = null;
                foreach (var root in laundromat.GetRootGameObjects())
                {
                    foreach (var t in root.GetComponentsInChildren<Transform>(true))
                    {
                        slot = t.name == "MachineSlot_3" ? t : slot;
                    }
                }

                Assert.IsNotNull(slot);
                Assert.That(Vector3.Distance(slot.position, pose.Value.position), Is.LessThan(1e-3f));
            }
            finally
            {
                EditorSceneManager.CloseScene(laundromat, true);
                EditorSceneManager.CloseScene(venue, true);
            }
        }
    }
}
