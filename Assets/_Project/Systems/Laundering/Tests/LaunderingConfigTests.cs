using System.Linq;
using FishNet.Managing.Object;
using FishNet.Object;
using MrWashee.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Laundering.Tests
{
    public class LaunderingConfigTests
    {
        private const string AssetPath = "Assets/_Project/Systems/Laundering/Data/LaunderingConfig.asset";

        [Test]
        public void Asset_Exists_AndMatchesDocs()
        {
            var config = AssetDatabase.LoadAssetAtPath<LaunderingConfig>(AssetPath);
            Assert.IsNotNull(config, AssetPath);

            var rules = config.CreateRules();
            Assert.AreEqual(150, rules.MaxLoadAmount);
            Assert.AreEqual(2, rules.SafeConcurrentLoads);
            Assert.AreEqual(1.5f, rules.StandInSlowdown, 0.0001f);
            Assert.AreEqual(0.85f, rules.AutoLaunderShare, 0.0001f);
            Assert.AreEqual(4f, config.CopSeeDistance, "docs/10: polis 4 m'den görür.");
            Assert.IsNotNull(config.NoteMaterial);
            Assert.IsNotNull(config.FoamMaterial);
        }

        [Test]
        public void SackPrefab_IsReadyToCarryAndSpawn()
        {
            var sack = AssetDatabase.LoadAssetAtPath<LaunderingConfig>(AssetPath).SackPrefab;
            Assert.IsNotNull(sack, "Çuval prefab'ı ayara bağlı değil (MrWashee/Kurulum/Para Cuvali).");
            Assert.IsNotNull(sack.GetComponent<GrabbableBody>());
            Assert.AreEqual(1, sack.GetComponentsInChildren<Collider>().Length);
            Assert.IsNotEmpty(sack.GetComponentsInChildren<MeshRenderer>(), "Çuvalın modeli eksik.");

            var list = AssetDatabase.LoadAssetAtPath<DefaultPrefabObjects>("Assets/DefaultPrefabObjects.asset");
            Assert.Contains(sack.GetComponent<NetworkObject>(), list.Prefabs.ToList(), "Çuval ağ prefab listesinde yok.");
        }

        [Test]
        public void Defaults_MatchTheAsset()
        {
            var config = ScriptableObject.CreateInstance<LaunderingConfig>();
            try
            {
                var rules = config.CreateRules();
                Assert.AreEqual(150, rules.MaxLoadAmount);
                Assert.AreEqual(10, rules.CashOutCommission);
                Assert.AreEqual(30f, rules.CashOutTicketSeconds);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(config);
            }
        }
    }
}
