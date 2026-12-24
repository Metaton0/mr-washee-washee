using System.Collections.Generic;
using MrWashee.Props;
using NUnit.Framework;
using UnityEditor;

namespace MrWashee.Combat.Tests
{
    public class HitTargetingTests
    {
        private const float Behind = 0.6f;

        private static HitCandidate Person(float distance, bool aimed = false) => new HitCandidate(distance, true, aimed);

        private static HitCandidate Prop(float distance, bool aimed = false) => new HitCandidate(distance, false, aimed);

        private static int Pick(params HitCandidate[] candidates) => HitTargeting.Pick(new List<HitCandidate>(candidates), Behind);

        [Test]
        public void NothingInReach_PicksNothing() => Assert.AreEqual(HitTargeting.None, Pick());

        [Test]
        public void NearestPersonWins() => Assert.AreEqual(1, Pick(Person(1.8f), Person(1.1f)));

        [Test]
        public void AimedPersonWinsOverNearerGrazedOne() => Assert.AreEqual(1, Pick(Person(0.9f), Person(1.6f, aimed: true)));

        [Test]
        public void SeatedPersonIsHitThroughTheChairBack() => Assert.AreEqual(1, Pick(Prop(1f, aimed: true), Person(1.4f)));

        [Test]
        public void PersonFarBehindTheTable_DoesNotShieldTheTable() => Assert.AreEqual(0, Pick(Prop(0.8f, aimed: true), Person(1.9f)));

        [Test]
        public void PropAloneIsHit() => Assert.AreEqual(0, Pick(Prop(1.2f)));

        [Test]
        public void AimedPropWinsOverNearerGrazedProp() => Assert.AreEqual(1, Pick(Prop(0.7f), Prop(1.5f, aimed: true)));

        [Test]
        public void PushDoesNoDamageButMovesProps()
        {
            var hits = new PropHitSettings(4.5f, 8f, 6f, 2.5f);

            Assert.AreEqual(0f, hits.ImpactSpeed(HitKind.Push, 0f));
            Assert.AreEqual(2.5f, hits.LaunchSpeed(HitKind.Push, 0f), 1e-4f);
        }

        [Test]
        public void ChargedPunchHitsHarderAndThrowsFurther()
        {
            var hits = new PropHitSettings(4.5f, 8f, 6f, 2.5f);

            Assert.AreEqual(4.5f, hits.ImpactSpeed(HitKind.Punch, 0.9f));
            Assert.AreEqual(8f, hits.ImpactSpeed(HitKind.Punch, 1f));
            Assert.AreEqual(6f, hits.ImpactSpeed(HitKind.Item, 0f));
            Assert.Greater(hits.LaunchSpeed(HitKind.Punch, 1f), hits.LaunchSpeed(HitKind.Punch, 0f));
        }

        /// <summary>Ayarlar birbirine uymalı: yumruk şişeyi ve sandalyeyi, güçlü yumruk her kırılabilir eşyayı kırabilir.</summary>
        [TestCase("Bottle", true)]
        [TestCase("Chair", true)]
        [TestCase("ShopWindow", false)]
        [TestCase("CasinoTable", false)]
        public void PunchSpeedsMatchPropThresholds(string prop, bool plainPunchCounts)
        {
            var hits = AssetDatabase.LoadAssetAtPath<CombatConfig>("Assets/_Project/Systems/Combat/Data/CombatConfig.asset").PropHits;
            var rules = AssetDatabase.LoadAssetAtPath<BreakablePropDefinition>($"Assets/_Project/Systems/Props/Data/Props/{prop}.asset").CreateRules();

            Assert.AreEqual(plainPunchCounts, hits.ImpactSpeed(HitKind.Punch, 0f) >= rules.MinImpactSpeed);
            Assert.GreaterOrEqual(hits.ImpactSpeed(HitKind.Punch, 1f), rules.MinImpactSpeed);
        }

        /// <summary>Oyuncunun vurabildiği eşya prefab'larında vurma arayüzü ve çarpıştırıcı durur.</summary>
        [TestCase("Bottle")]
        [TestCase("Chair")]
        [TestCase("ShopWindow")]
        [TestCase("CasinoTable")]
        public void BreakablePrefabsCanBeHit(string prop)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>($"Assets/_Project/Systems/Props/Prefabs/{prop}.prefab");
            var hittable = prefab.GetComponent<MrWashee.Shared.IHittable>();

            Assert.IsNotNull(hittable);
            Assert.IsTrue(hittable.CanBeHit);
            Assert.IsNotEmpty(prefab.GetComponentsInChildren<UnityEngine.Collider>());
        }
    }
}
