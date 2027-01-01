using System;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace MrWashee.Machines.Tests
{
    /// <summary>Yıkayan makinenin camında dönen çamaşır (#218).</summary>
    public sealed class LaundrySpinTests
    {
        /// <summary>Kovanın iç yarıçapı ve camın arkası (Washer_* modelinden, m).</summary>
        private const float DrumRadius = 0.19f;
        private const float GlassX = -0.31f;

        private static TumbleSettings Tumble() =>
            AssetDatabase.LoadAssetAtPath<MachineConfig>("Assets/_Project/Systems/Machines/Data/MachineConfig.asset").Tumble;

        [Test]
        public void Laundry_Turns_WhileWashing_AndStopsWithoutPower()
        {
            var bus = new EventBus();
            using (var machines = new LaundromatMachines(new MachineRules(3, 0, 60f, 0f, 8f, 20), bus, new Treasury(0, bus, isAuthority: true),
                       isAuthority: true, new Random(1)))
            {
                Assert.AreEqual(LaundryLoad.None, machines.GetLaundry(0));
                bus.Publish(new CustomerRouted(1, "laundry", CustomerDestination.Machine, false, 0));
                Assert.AreEqual(LaundryLoad.Turning, machines.GetLaundry(0));
                bus.Publish(new PowerChanged(false));
                Assert.AreEqual(LaundryLoad.Stopped, machines.GetLaundry(0));
                bus.Publish(new PowerChanged(true));
                machines.Tick(60f);
                Assert.AreEqual(LaundryLoad.None, machines.GetLaundry(0));
            }
        }

        [Test]
        public void MoneyLoad_ShowsNoLaundry()
        {
            var bus = new EventBus();
            using (var machines = new LaundromatMachines(new MachineRules(3, 0, 60f, 0f, 8f, 20), bus, new Treasury(0, bus, isAuthority: true),
                       isAuthority: true, new Random(1)))
            {
                machines.TryStartLaunderLoad(0, loadId: 7);
                Assert.AreEqual(LaundryLoad.None, machines.GetLaundry(0));
            }
        }

        [Test]
        public void Pieces_StayInsideTheDrum()
        {
            var settings = Tumble();
            Assert.IsNotNull(settings.Model);
            var parts = settings.Model.GetComponentsInChildren<MeshFilter>();
            var clothes = Array.FindAll(parts, p => p.name.StartsWith("Cloth", StringComparison.Ordinal));
            var foam = Array.FindAll(parts, p => p.name.StartsWith("Foam", StringComparison.Ordinal));
            Assert.AreEqual(6, clothes.Length);
            Assert.AreEqual(8, foam.Length);
            for (var step = 0; step < 200; step++)
            {
                for (var i = 0; i < clothes.Length; i++)
                {
                    var bounds = clothes[i].sharedMesh.bounds;
                    var pose = DrumTumble.Cloth(i, clothes.Length, step * 0.1f, settings);
                    AssertInside(pose.position, settings, Mathf.Max(bounds.extents.x, bounds.extents.y, bounds.extents.z) * settings.Scale, clothes[i].name);
                }

                for (var i = 0; i < foam.Length; i++)
                {
                    AssertInside(DrumTumble.Foam(i, foam.Length, step * 0.1f, settings), settings,
                        foam[i].sharedMesh.bounds.extents.y * settings.Scale, foam[i].name);
                }
            }
        }

        [Test]
        public void Model_UsesKitMaterials()
        {
            foreach (var view in Tumble().Model.GetComponentsInChildren<MeshRenderer>())
            {
                foreach (var material in view.sharedMaterials)
                {
                    Assert.IsNotNull(material, view.name);
                    StringAssert.StartsWith("Assets/", AssetDatabase.GetAssetPath(material), view.name);
                }
            }
        }

        private static void AssertInside(Vector3 at, in TumbleSettings settings, float size, string name)
        {
            var side = new Vector2(at.y - settings.Center.y, at.z).magnitude;
            Assert.LessOrEqual(side + size, DrumRadius, name + " kovandan taşar.");
            Assert.GreaterOrEqual(at.x - size, GlassX, name + " camdan çıkar.");
        }
    }
}
