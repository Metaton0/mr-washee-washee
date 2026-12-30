using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Localization.Tables;

namespace MrWashee.OldMan.Tests
{
    public class OldManAssetsTests
    {
        private const string ConfigPath = "Assets/_Project/Systems/OldMan/Data/OldManConfig.asset";
        private const string PrefabPath = "Assets/_Project/Systems/OldMan/Prefabs/OldMan.prefab";
        private const string TablesFolder = "Assets/_Project/Shared/Localization/Data/Tables/";

        private static OldManConfig Config() => AssetDatabase.LoadAssetAtPath<OldManConfig>(ConfigPath);

        [Test]
        public void Config_HasDay1KeysVisit()
        {
            var config = Config();
            Assert.IsNotNull(config);

            var specs = config.CreateSpecs();
            var keys = specs.SingleOrDefault(s => s.VisitId == "day1_keys");

            Assert.IsNotNull(keys, "1. gün anahtar ziyareti olmalı (docs/05).");
            Assert.IsTrue(keys.ArrivesAtDayStart(1));
            Assert.IsTrue(keys.GivesKeys);
        }

        [TestCase(1, null)]
        [TestCase(2, null)]
        [TestCase(3, null)]
        [TestCase(4, StoryFacts.GangPaid)]
        [TestCase(4, StoryFacts.GangFightWon)]
        [TestCase(4, StoryFacts.GangFightLost)]
        [TestCase(4, StoryFacts.GangNone)]
        [TestCase(5, null)]
        public void EveryDemoDay_HasExactlyOneMorningVisit(int day, string fact)
        {
            var visits = Config().CreateSpecs().Where(s => s.ArrivesAtDayStart(day) && (s.RequiredFact == null || s.RequiredFact == fact));

            Assert.AreEqual(1, visits.Count());
        }

        [Test]
        public void EveryVisitText_ExistsInBothLanguages()
        {
            var tr = AssetDatabase.LoadAssetAtPath<StringTable>(TablesFolder + "OldMan_tr.asset");
            var en = AssetDatabase.LoadAssetAtPath<StringTable>(TablesFolder + "OldMan_en.asset");
            Assert.IsNotNull(tr);
            Assert.IsNotNull(en);

            foreach (var spec in Config().CreateSpecs())
            {
                var keys = spec.NoteKey == null ? spec.LineKeys : spec.LineKeys.Concat(new[] { spec.NoteKey });
                foreach (var key in keys)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(tr.GetEntry(key)?.Value), $"tr: '{key}' yok.");
                    Assert.IsFalse(string.IsNullOrEmpty(en.GetEntry(key)?.Value), $"en: '{key}' yok.");
                }
            }
        }

        [Test]
        public void Prefab_HasNpcWithBubble()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<OldManNpc>(PrefabPath);

            Assert.IsNotNull(prefab);
            Assert.IsNotNull(prefab.GetComponent<FishNet.Object.NetworkObject>());
            Assert.IsNotNull(prefab.GetComponentInChildren<TMPro.TMP_Text>());
            Assert.IsNotNull(prefab.GetComponentInChildren<UnityEngine.Collider>());
        }

        [Test]
        public void Prefab_WalksOnTheHost_AndClientsFollow()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<OldManNpc>(PrefabPath);

            var agent = prefab.GetComponent<UnityEngine.AI.NavMeshAgent>();
            Assert.IsNotNull(agent);
            Assert.IsFalse(agent.enabled, "İstemcide NavMesh yok; ajanı yalnızca host açar.");
            var sync = prefab.GetComponent<FishNet.Component.Transforming.NetworkTransform>();
            Assert.IsNotNull(sync);
            Assert.IsFalse(new SerializedObject(sync).FindProperty("_clientAuthoritative").boolValue);
        }
    }
}
