using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace MrWashee.Economy.Tests
{
    /// <summary>Mafya vadesi kurulumu (#144): sayılar docs/10'la, sahne bağlantısı kurulum scriptiyle tutarlı mı?</summary>
    public class DebtSetupTests
    {
        private const string ConfigPath = "Assets/_Project/Systems/Economy/Data/DebtConfig.asset";

        [Test]
        public void DebtConfig_NumbersMatchDocs10()
        {
            var config = AssetDatabase.LoadAssetAtPath<DebtConfig>(ConfigPath);

            Assert.IsNotNull(config, "DebtConfig yok: MrWashee/Kurulum/Mafya Vadesi");
            Assert.AreEqual(5, config.AnnounceDay, "demo 5. gün sonu yalnızca haber");
            Assert.AreEqual(10, config.FirstDueDay);
            Assert.AreEqual(5, config.IntervalDays);
            Assert.AreEqual(3000, config.FirstAmount);
            Assert.AreEqual(1.5f, config.Growth, 1e-5f);
            Assert.AreEqual(2f, config.UnpaidMultiplier, 1e-5f);
            Assert.AreEqual(5, config.PenaltyDays);
            Assert.AreEqual(2, config.StrikesToLose);
        }

        [Test]
        public void DebtConfig_FirstDueIsAfterDemo()
        {
            var config = AssetDatabase.LoadAssetAtPath<DebtConfig>(ConfigPath);

            Assert.Greater(config.FirstDueDay, 5, "demo 1-5. günlerde ödeme istenmez");
        }

        [Test]
        public void VenueScene_HasWiredDebtController()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Venue.unity", OpenSceneMode.Additive);
            try
            {
                DebtController controller = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    controller = controller != null ? controller : root.GetComponentInChildren<DebtController>(true);
                }

                Assert.IsNotNull(controller, "Economy_Debt yok");
                var so = new SerializedObject(controller);
                Assert.IsNotNull(so.FindProperty("_config").objectReferenceValue);
                Assert.IsNotNull(so.FindProperty("_view").objectReferenceValue);
                Assert.IsNotNull(controller.GetComponent<FishNet.Object.NetworkObject>());
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
