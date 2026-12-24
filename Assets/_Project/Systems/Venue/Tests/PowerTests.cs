using System.Collections.Generic;
using MrWashee.Shared;
using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Venue.Tests
{
    /// <summary>Elektrik kesintisi (docs/30, öneri).</summary>
    public sealed class PowerTests
    {
        private EventBus _bus;
        private List<bool> _changes;
        private PowerGrid _grid;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _changes = new List<bool>();
            _bus.Subscribe<PowerChanged>(e => _changes.Add(e.IsOn));
            _grid = new PowerGrid(_bus, 60f);
        }

        [TearDown]
        public void TearDown() => _grid.Dispose();

        [Test]
        public void OnlyItsOwnEvent_CutsThePower()
        {
            _bus.Publish(new DayEventTriggered(3, RandomEventIds.Wedding));
            Assert.IsTrue(_grid.IsOn);
            _bus.Publish(new DayEventTriggered(3, RandomEventIds.PowerCut));
            Assert.IsFalse(_grid.IsOn);
            _grid.Cut();
            CollectionAssert.AreEqual(new[] { false }, _changes);
        }

        [Test]
        public void Breaker_BringsItBack_Once()
        {
            Assert.IsFalse(_grid.Restore());
            _grid.Cut();
            Assert.IsTrue(_grid.Restore());
            Assert.IsFalse(_grid.Restore());
            CollectionAssert.AreEqual(new[] { false, true }, _changes);
        }

        [Test]
        public void ComesBackAlone_WhenTimeIsUp()
        {
            _grid.Cut();
            _grid.Tick(59f);
            Assert.IsFalse(_grid.IsOn);
            _grid.Tick(1.1f);
            Assert.IsTrue(_grid.IsOn);
        }

        [Test]
        public void DayEnd_RestoresPower()
        {
            _grid.Cut();
            _bus.Publish(new DayEnded(3));
            Assert.IsTrue(_grid.IsOn);
        }

        [Test]
        public void Prefab_HasLeverLampAndADarkVolumeThatStartsOff()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PowerSetup.PrefabPath);
            Assert.IsNotNull(prefab, PowerSetup.PrefabPath);
            var controller = prefab.GetComponentInChildren<PowerController>();
            Assert.IsNotNull(controller);
            Assert.IsTrue(controller.GetComponent<Collider>().isTrigger);
            var volume = prefab.GetComponentInChildren<Volume>(true);
            Assert.AreEqual(0f, volume.weight);
            Assert.IsNotNull(volume.sharedProfile);
            Assert.AreEqual(VenueCameraStyle.LightVolumeLayer, volume.gameObject.layer);
            Assert.IsNull(volume.GetComponentInParent<PowerController>(), "Karanlık hacim E hedefi olmamalı.");
            Assert.IsFalse(prefab.GetComponentInChildren<Light>(true).enabled);
            Assert.AreEqual(2, prefab.GetComponentsInChildren<MeshRenderer>(true).Length);
        }
    }
}
