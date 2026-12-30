using FishNet.Object;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace MrWashee.Orders.Tests
{
    /// <summary>Kurulumun (<c>MrWashee/Kurulum/Siparis</c>) ürettiği asset, prefab ve sahne bağlantıları (#142).</summary>
    public sealed class OrdersSetupTests
    {
        private const string Root = "Assets/_Project/Systems/Orders/";

        [Test]
        public void Config_Asset_HasCatalogAndDocsNumbers()
        {
            var config = AssetDatabase.LoadAssetAtPath<OrdersConfig>(Root + "Data/OrdersConfig.asset");

            Assert.IsNotNull(config);
            Assert.IsNotEmpty(config.CreateCatalog());
            var rules = config.CreateRules();
            Assert.AreEqual(120f, rules.DeliveryMinSeconds);
            Assert.AreEqual(240f, rules.DeliveryMaxSeconds);
            Assert.AreEqual(45f, rules.UnattendedSeconds);
            Assert.AreEqual(0.4f, rules.ThiefChance, 1e-4f);
            Assert.AreEqual(0.15f, rules.InsuranceRatio, 1e-4f);
        }

        [TestCase("OrderCourier", OrderNpc.NpcRole.Courier)]
        [TestCase("OrderThief", OrderNpc.NpcRole.Thief)]
        public void NpcPrefab_IsNetworkedAgentWithCombatBody(string name, OrderNpc.NpcRole role)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/" + name + ".prefab");

            Assert.IsNotNull(prefab);
            Assert.IsNotNull(prefab.GetComponent<NetworkObject>());
            Assert.IsNotNull(prefab.GetComponent<NavMeshAgent>());
            Assert.IsNotNull(prefab.GetComponent<Combat.CombatBody>());
            Assert.AreEqual(role, prefab.GetComponent<OrderNpc>().Role);
            Assert.IsInstanceOf<INpcIdentity>(prefab.GetComponent<OrderNpc>());
            var hands = prefab.GetComponent<OrderHands>();
            Assert.IsNotNull(hands, "elleri bağlı değil: MrWashee/Kurulum/Siparis Elleri");
            var box = new SerializedObject(hands).FindProperty("_boxModel").objectReferenceValue as GameObject;
            Assert.AreEqual(role == OrderNpc.NpcRole.Courier, box != null, "koli modeli yalnızca kuryede");
            foreach (var behaviour in prefab.GetComponents<MonoBehaviour>())
            {
                Assert.IsNotNull(behaviour, "eksik script");
                Assert.AreNotEqual("GangMember", behaviour.GetType().Name);
            }
        }

        [Test]
        public void PackagePrefab_IsGrabbableAndOpenable()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/OrderPackage.prefab");

            Assert.IsNotNull(prefab);
            Assert.IsNotNull(prefab.GetComponent<NetworkObject>());
            Assert.IsNotNull(prefab.GetComponent<Player.GrabbableBody>());
            Assert.IsInstanceOf<IInteractable>(prefab.GetComponent<OrderPackage>());
        }

        /// <summary>Eller kolinin gerçek boyuna göre durur; kurye bırakınca yerine aynı boyda paket doğar (#187).</summary>
        [TestCase("OrderCourier")]
        [TestCase("OrderThief")]
        public void HandsKnowTheRealPackageSize(string name)
        {
            var package = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/OrderPackage.prefab");
            var hands = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/" + name + ".prefab").GetComponent<OrderHands>();
            var collider = package.GetComponent<BoxCollider>();
            var real = Vector3.Scale(collider.size, package.transform.localScale);

            Assert.That(Vector3.Distance(real, hands.Moves.Size), Is.LessThan(0.01f), $"paket {real}, eller {hands.Moves.Size}");
        }

        [Test]
        public void VenueScene_HasWiredTerminal()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Venue.unity", OpenSceneMode.Additive);
            try
            {
                GameObject terminal = null;
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (root.name == "Orders_Terminal")
                    {
                        terminal = root;
                    }
                }

                Assert.IsNotNull(terminal, "Orders_Terminal yok");
                Assert.IsNotNull(terminal.GetComponent<NetworkObject>());
                Assert.IsNotNull(terminal.GetComponent<Collider>());
                var controller = new SerializedObject(terminal.GetComponent<OrdersController>());
                foreach (var field in new[] { "_config", "_packagePrefab", "_courierPrefab", "_thiefPrefab", "_streetSpawn", "_dropPoint" })
                {
                    Assert.IsNotNull(controller.FindProperty(field).objectReferenceValue, field);
                }

                Assert.AreEqual(2, controller.FindProperty("_escapePoints").arraySize);
                var terminalSo = new SerializedObject(terminal.GetComponent<OrderTerminal>());
                Assert.IsNotNull(terminalSo.FindProperty("_view").objectReferenceValue);
                Assert.IsNotNull(terminalSo.FindProperty("_controller").objectReferenceValue);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void CourierSpeaks_AndOpenedPackageSaysWhatIsInside()
        {
            var config = UnityEditor.AssetDatabase.LoadAssetAtPath<OrdersConfig>("Assets/_Project/Systems/Orders/Data/OrdersConfig.asset");
            Assert.Greater(config.CourierLines.Count, 0);
            Assert.IsNotNull(config.SpeechFont);
            Assert.IsNotNull(config.SpeechBubble);
            foreach (var language in new[] { "tr", "en" })
            {
                var dialogue = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Localization.Tables.StringTable>(
                    "Assets/_Project/Shared/Localization/Data/Tables/Dialogue_" + language + ".asset");
                foreach (var key in config.CourierLines)
                {
                    Assert.IsNotEmpty(dialogue.GetEntry(key)?.Value ?? string.Empty, language + ": " + key);
                }

                var ui = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.Localization.Tables.StringTable>(
                    "Assets/_Project/Shared/Localization/Data/Tables/UI_" + language + ".asset");
                foreach (var placeable in new[] { true, false })
                {
                    var text = ui.GetEntry(config.OpenedKey(placeable))?.Value ?? string.Empty;
                    StringAssert.Contains("{0}", text);
                    StringAssert.Contains("{1}", text);
                }

                foreach (var item in config.CatalogEntries)
                {
                    Assert.IsNotEmpty(ui.GetEntry("orders.item." + item.id)?.Value ?? string.Empty, item.id);
                    Assert.IsNotEmpty(ui.GetEntry("orders.gives." + item.id)?.Value ?? string.Empty, "gives " + item.id);
                    if (!item.placeable)
                    {
                        // Sarf malzemesinin ne işe yaradığı ve ne kadar kaldığı yazar.
                        StringAssert.Contains("{0}", ui.GetEntry("orders.effect." + item.id)?.Value ?? string.Empty);
                        StringAssert.Contains("{0}", ui.GetEntry("orders.left." + item.id)?.Value ?? string.Empty);
                        Assert.Greater(item.uses, 1, item.id);
                    }
                }
            }
        }
    }
}
