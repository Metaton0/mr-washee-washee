using System;
using System.Collections.Generic;
using System.Linq;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Props.Tests
{
    public class PropsTests
    {
        private const string DataFolder = "Assets/_Project/Systems/Props/Data/";

        private static PropDamageRules Rules(int hits = 1, float minSpeed = 4f, float cooldown = 0.25f, int cost = 30) =>
            new PropDamageRules("chair", hits, minSpeed, cooldown, cost);

        [Test]
        public void SingleHitProp_BreaksOnFirstHardImpact()
        {
            var damage = new PropDamage(Rules(hits: 1));

            Assert.IsTrue(damage.RegisterImpact(5f, 0f));
            Assert.IsTrue(damage.IsBroken);
        }

        [Test]
        public void SoftImpact_DoesNotCount()
        {
            var damage = new PropDamage(Rules(hits: 1, minSpeed: 4f));

            Assert.IsFalse(damage.RegisterImpact(3.9f, 0f));
            Assert.AreEqual(0, damage.Hits);
            Assert.IsFalse(damage.IsBroken);
        }

        [Test]
        public void TwoHitProp_BreaksOnSecondHardImpact()
        {
            var damage = new PropDamage(Rules(hits: 2));

            Assert.IsFalse(damage.RegisterImpact(6f, 0f));
            Assert.IsTrue(damage.RegisterImpact(6f, 1f));
            Assert.IsTrue(damage.IsBroken);
        }

        [Test]
        public void BounceWithinCooldown_CountsOnce()
        {
            var damage = new PropDamage(Rules(hits: 2, cooldown: 0.25f));

            damage.RegisterImpact(6f, 0f);
            damage.RegisterImpact(6f, 0.1f);

            Assert.AreEqual(1, damage.Hits);
            Assert.IsFalse(damage.IsBroken);
        }

        [Test]
        public void BrokenProp_IgnoresImpacts_UntilRepaired()
        {
            var damage = new PropDamage(Rules(hits: 1));
            damage.RegisterImpact(6f, 0f);

            Assert.IsFalse(damage.RegisterImpact(6f, 5f), "Kırık eşya ikinci kez kırılmaz.");

            damage.Repair();
            Assert.IsFalse(damage.IsBroken);
            Assert.AreEqual(0, damage.Hits);
            Assert.IsTrue(damage.RegisterImpact(6f, 5.1f));
        }

        [Test]
        public void Rules_RejectInvalidValues()
        {
            Assert.Throws<ArgumentException>(() => new PropDamageRules("", 1, 1f, 0f, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PropDamageRules("x", 0, 1f, 0f, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PropDamageRules("x", 1, -1f, 0f, 1));
            Assert.Throws<ArgumentOutOfRangeException>(() => new PropDamageRules("x", 1, 1f, 0f, -1));
        }

        [Test]
        public void RepairBill_SumsBrokenProps_AndPublishesAtDayEnd()
        {
            var bus = new EventBus();
            var ready = new List<RepairBillReady>();
            bus.Subscribe<RepairBillReady>(ready.Add);
            using (var bill = new RepairBill(bus))
            {
                bus.Publish(new DayStarted(3));
                bus.Publish(new PropBroken(1, "bottle", 5, Vector3.zero));
                bus.Publish(new PropBroken(2, "bottle", 5, Vector3.zero));
                bus.Publish(new PropBroken(3, "shop_window", 150, Vector3.zero));

                Assert.AreEqual(160, bill.Total);
                Assert.AreEqual(3, bill.BrokenCount);
                var lines = bill.Lines;
                Assert.AreEqual("bottle", lines[0].TypeId);
                Assert.AreEqual(2, lines[0].Count);
                Assert.AreEqual(10, lines[0].Total);
                Assert.AreEqual(150, lines[1].Total);

                bus.Publish(new DayEnded(3));
            }

            Assert.AreEqual(1, ready.Count);
            Assert.AreEqual(3, ready[0].DayNumber);
            Assert.AreEqual(160, ready[0].Total);
            Assert.AreEqual(3, ready[0].BrokenCount);
        }

        [Test]
        public void RepairBill_ResetsOnNewDay()
        {
            var bus = new EventBus();
            using (var bill = new RepairBill(bus))
            {
                bus.Publish(new DayStarted(1));
                bus.Publish(new PropBroken(1, "chair", 30, Vector3.zero));
                bus.Publish(new DayEnded(1));

                bus.Publish(new DayStarted(2));

                Assert.AreEqual(0, bill.Total);
                Assert.IsEmpty(bill.Lines);
            }
        }

        [Test]
        public void RepairBill_EmptyDay_PublishesZero()
        {
            var bus = new EventBus();
            var ready = new List<RepairBillReady>();
            bus.Subscribe<RepairBillReady>(ready.Add);
            using (new RepairBill(bus))
            {
                bus.Publish(new DayStarted(1));
                bus.Publish(new DayEnded(1));
            }

            Assert.AreEqual(0, ready.Single().Total);
        }

        [Test]
        public void ImpactReport_AcceptedOnlyFromOwnerNearby()
        {
            Assert.IsTrue(ImpactReportRules.IsAcceptable(true, true, 1f, 3f));
            Assert.IsFalse(ImpactReportRules.IsAcceptable(true, false, 1f, 3f), "Başkasının cismini bildiremez.");
            Assert.IsFalse(ImpactReportRules.IsAcceptable(true, true, 10f, 3f), "Uzaktaki cisim çarpamaz.");
            Assert.IsFalse(ImpactReportRules.IsAcceptable(false, true, 1f, 3f), "Ayar yoksa reddedilir.");
            Assert.IsFalse(ImpactReportRules.IsAcceptable(true, true, -1f, 3f), "Cisim yoksa reddedilir.");
        }

        [Test]
        public void ImpactReport_SpeedIsClamped()
        {
            Assert.AreEqual(20f, ImpactReportRules.ClampSpeed(500f, 20f));
            Assert.AreEqual(8f, ImpactReportRules.ClampSpeed(8f, 20f));
            Assert.AreEqual(0f, ImpactReportRules.ClampSpeed(-3f, 20f));
            Assert.AreEqual(0f, ImpactReportRules.ClampSpeed(float.NaN, 20f));
            Assert.AreEqual(0f, ImpactReportRules.ClampSpeed(8f, 0f));
        }

        [Test]
        public void ReportBudget_LimitsPerClientWithinWindow()
        {
            var budget = new ImpactReportBudget(2, 1f);

            Assert.IsTrue(budget.TryConsume(1, 0f));
            Assert.IsTrue(budget.TryConsume(1, 0.1f));
            Assert.IsFalse(budget.TryConsume(1, 0.2f), "Pencerede üçüncü bildirim reddedilir.");
            Assert.IsTrue(budget.TryConsume(2, 0.2f), "Başka bağlantının bütçesi ayrı.");
            Assert.IsTrue(budget.TryConsume(1, 1.05f), "Pencere kayınca yeniden açılır.");
        }

        [Test]
        public void DebrisQueue_EvictsOldestBeyondCapacity()
        {
            var queue = new DebrisQueue<string>(3);
            queue.Add("a");
            queue.Add("b");
            queue.Add("c");

            var evicted = queue.Add("d");

            CollectionAssert.AreEqual(new[] { "a" }, evicted);
            Assert.AreEqual(3, queue.Count);
        }

        [Test]
        public void DebrisQueue_RemovedPieceFreesRoom()
        {
            var queue = new DebrisQueue<string>(2);
            queue.Add("a");
            queue.Add("b");

            Assert.IsTrue(queue.Remove("a"));
            var evicted = queue.Add("c");

            Assert.IsEmpty(evicted);
            Assert.AreEqual(2, queue.Count);
        }

        [TestCase("Bottle", "bottle", 1, 5)]
        [TestCase("Chair", "chair", 2, 30)]
        [TestCase("CasinoTable", "casino_table", 1, 120)]
        [TestCase("ShopWindow", "shop_window", 1, 150)]
        public void PropDefinitions_MatchDocs(string asset, string typeId, int hits, int cost)
        {
            var definition = AssetDatabase.LoadAssetAtPath<BreakablePropDefinition>(DataFolder + "Props/" + asset + ".asset");
            Assert.IsNotNull(definition, asset);

            var rules = definition.CreateRules();

            Assert.AreEqual(typeId, rules.TypeId);
            Assert.AreEqual(hits, rules.HitsToBreak);
            Assert.AreEqual(cost, rules.RepairCost);
        }

        [Test]
        public void Config_DefaultsMatchDocs()
        {
            var config = AssetDatabase.LoadAssetAtPath<PropsConfig>(DataFolder + "PropsConfig.asset");

            Assert.IsNotNull(config);
            Assert.AreEqual(6f, config.DebrisLifetimeSeconds);
            Assert.AreEqual(40, config.MaxDebrisPieces);
        }

        [TestCase("Bottle")]
        [TestCase("Chair")]
        [TestCase("CasinoTable")]
        [TestCase("ShopWindow")]
        public void Prefab_IsWiredUp(string name)
        {
            var prop = AssetDatabase.LoadAssetAtPath<BreakableProp>("Assets/_Project/Systems/Props/Prefabs/" + name + ".prefab");
            Assert.IsNotNull(prop, name);
            Assert.IsNotNull(prop.GetComponent<FishNet.Object.NetworkObject>());
            Assert.IsNotNull(prop.Definition);

            var so = new SerializedObject(prop);
            var intact = so.FindProperty("_intact").objectReferenceValue as GameObject;
            var fractured = so.FindProperty("_fracturedPrefab").objectReferenceValue as GameObject;
            Assert.IsNotNull(so.FindProperty("_config").objectReferenceValue);
            Assert.IsNotNull(intact);
            Assert.IsNotNull(intact.GetComponentInChildren<Collider>(), "Sağlam modelin çarpıştırıcısı olmalı.");
            Assert.IsNotNull(fractured);
            Assert.GreaterOrEqual(fractured.GetComponentsInChildren<Rigidbody>().Length, 2, "Parçalanmış kopyada parçalar olmalı.");
            Assert.IsNull(fractured.GetComponent<FishNet.Object.NetworkObject>(), "Enkaz ağ nesnesi değil.");
        }
    }
}
