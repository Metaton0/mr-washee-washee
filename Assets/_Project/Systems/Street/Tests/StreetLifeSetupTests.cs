using System.IO;
using MrWashee.Street.Editor;
using MrWashee.Venue;
using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Street.Tests
{
    /// <summary>Kurulumun çıktısı (#191): prefab'lar bağlı, bütçe içinde, sahne ışığı yok, eski sınır kapalı.</summary>
    public sealed class StreetLifeSetupTests
    {
        private const int TriangleBudget = 350000;

        private static GameObject Street()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StreetLifeSetup.StreetPath);
            Assert.IsNotNull(prefab, "MrWashee/Kurulum/Canlı Sokak çalıştır.");
            return prefab;
        }

        [Test]
        public void Laundromat_HasTheStreet_AndOldLimitsAreOff()
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.RoomPrefabPath(KitRoom.Laundromat)).transform;
            Assert.IsNotNull(root.Find(StreetLifeSetup.InstanceName));
            Assert.IsFalse(root.Find(StreetSetup.LimitsName).gameObject.activeSelf);
            Assert.IsFalse(root.Find("Shell/Street").GetComponent<MeshRenderer>().enabled);
            Assert.IsNull(root.Find(StreetSetup.RootName + "/Ext_Ground"), "Önce Sokak ve Cephe çalıştır.");
        }

        [Test]
        public void Street_StaysInBudget_WithEverythingMoving()
        {
            var config = AssetDatabase.LoadAssetAtPath<StreetLifeConfig>(StreetLifeSetup.ConfigPath);
            var car = 0;
            foreach (var kind in config.Cars)
            {
                car = Mathf.Max(car, StreetLifeSetup.Triangles(AssetDatabase.LoadAssetAtPath<GameObject>(StreetLifeSetup.VehiclePath(kind.id))));
            }

            Assert.LessOrEqual(car, 9000);
            Assert.LessOrEqual(config.Traffic.maxCars, 8);
            Assert.LessOrEqual(config.Pedestrians.count, 14);
            Assert.LessOrEqual(StreetLifeSetup.Triangles(Street()) + car * config.Traffic.maxCars, TriangleBudget);
        }

        [Test]
        public void Street_AddsNoLights_AndEveryMaterialIsThere()
        {
            Assert.IsNull(Street().GetComponentInChildren<Light>(true));
            foreach (var r in Street().GetComponentsInChildren<Renderer>(true))
            {
                CollectionAssert.AllItemsAreNotNull(r.sharedMaterials, r.name);
            }
        }

        [Test]
        public void Bounds_MatchTheLayoutFile()
        {
            var layout = JsonUtility.FromJson<StreetLayout>(File.ReadAllText(StreetLifeSetup.LayoutPath));
            Assert.AreEqual(layout.floors.Length + layout.walls.Length, Street().transform.Find(StreetLifeSetup.BoundsName).childCount, "Yerleşim değişmiş: Canlı Sokak kurulumunu yeniden çalıştır.");
        }

        [Test]
        public void Vehicles_HaveALoopingEngineSound_OnTheAmbienceSlider()
        {
            foreach (var guid in AssetDatabase.FindAssets("Vehicle_ t:Prefab", new[] { StreetLifeSetup.PrefabFolder }))
            {
                var engine = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)).GetComponent<AudioSource>();
                Assert.IsNotNull(engine.clip, engine.name);
                Assert.IsTrue(engine.loop, engine.name);
                Assert.AreEqual(1f, engine.spatialBlend, engine.name);
                Assert.AreEqual("Ambience", engine.outputAudioMixerGroup.name, engine.name);
            }
        }

        [Test]
        public void Street_HasItsOwnAmbience_ThatDoesNotReachTheCasino()
        {
            const float casinoStartsAt = 10f; // Gazino dükkanın arkasındadır.
            var sources = Street().transform.Find(StreetLifeSetup.AmbienceName).GetComponentsInChildren<AudioSource>();
            Assert.AreEqual(3, sources.Length);
            foreach (var source in sources)
            {
                Assert.IsNotNull(source.clip);
                Assert.IsTrue(source.loop && source.playOnAwake);
                Assert.AreEqual("Ambience", source.outputAudioMixerGroup.name);
                Assert.Less(source.transform.position.z + source.maxDistance, casinoStartsAt);
            }
        }

        [Test]
        public void Vehicles_AreNotSolidUntilTheyStop()
        {
            var config = AssetDatabase.LoadAssetAtPath<StreetLifeConfig>(StreetLifeSetup.ConfigPath);
            foreach (var kind in config.Cars)
            {
                var vehicle = AssetDatabase.LoadAssetAtPath<GameObject>(StreetLifeSetup.VehiclePath(kind.id)).GetComponent<StreetVehicle>();
                Assert.IsFalse(vehicle.Solid.enabled, kind.id);
            }
        }
    }
}
