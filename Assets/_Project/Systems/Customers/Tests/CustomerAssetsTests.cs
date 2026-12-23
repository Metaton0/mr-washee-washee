using System.Linq;
using System.Reflection;
using FishNet.Object;
using MrWashee.Characters;
using MrWashee.Shared;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.AI;

namespace MrWashee.Customers.Tests
{
    public sealed class CustomerAssetsTests
    {
        private const string Root = "Assets/_Project/Systems/Customers/";

        [TestCase("LaundryCustomer", "laundry", CustomerDestination.Machine)]
        [TestCase("RegularCustomer", "regular", CustomerDestination.Casino)]
        [TestCase("PersistentCustomer", "persistent", CustomerDestination.Outside)]
        public void TypeAssets_HaveFixedIdsAndDestinations(string file, string id, CustomerDestination destination)
        {
            var type = AssetDatabase.LoadAssetAtPath<CustomerTypeDefinition>(Root + "Data/" + file + ".asset");
            Assert.IsNotNull(type, file);
            Assert.AreEqual(id, type.Id);
            Assert.AreEqual(destination, type.Destination);
            var spec = type.ToSpec();
            Assert.AreEqual(50f, spec.BaseMood);
            Assert.AreEqual(5f, spec.WaitMoodLossPer10s);
        }

        [TestCase(1, 10, 6, 1)]
        [TestCase(2, 12, 9, 2)]
        [TestCase(3, 12, 10, 2)]
        [TestCase(4, 14, 11, 3)]
        [TestCase(5, 14, 12, 3)]
        public void ArrivalConfig_MatchesDocs10Table(int day, int laundry, int regular, int persistent)
        {
            var config = AssetDatabase.LoadAssetAtPath<CustomerArrivalConfig>(Root + "Data/CustomerArrivalConfig.asset");
            var counts = config.CountsFor(day);
            Assert.AreEqual(laundry, counts.Single(c => c.TypeId == "laundry").Count);
            Assert.AreEqual(regular, counts.Single(c => c.TypeId == "regular").Count);
            Assert.AreEqual(persistent, counts.Single(c => c.TypeId == "persistent").Count);
        }

        [Test]
        public void PersistentCustomer_InsistsHalfTheTime()
        {
            var type = AssetDatabase.LoadAssetAtPath<CustomerTypeDefinition>(Root + "Data/PersistentCustomer.asset");
            Assert.AreEqual(0.5f, type.ToSpec().InsistChance);
            Assert.IsTrue(type.ToSpec().IsTrespasser);
        }

        [Test]
        public void ArrivalConfig_RepeatsLastDayAfterTable()
        {
            var config = AssetDatabase.LoadAssetAtPath<CustomerArrivalConfig>(Root + "Data/CustomerArrivalConfig.asset");
            Assert.AreEqual(14, config.CountsFor(9).Single(c => c.TypeId == "laundry").Count);
        }

        [Test]
        public void FlowConfig_IsWired_AndPrefabIsNetworked()
        {
            var config = AssetDatabase.LoadAssetAtPath<CustomerFlowConfig>(Root + "Data/CustomerFlowConfig.asset");
            Assert.IsNotNull(config.Arrivals);
            Assert.IsNotNull(config.PlayerScaling);
            Assert.AreEqual(720f, config.OpenSecondsFor(1));
            Assert.IsNotNull(config.CustomerPrefab);
            var prefab = config.CustomerPrefab.gameObject;
            Assert.IsNotNull(prefab.GetComponent<NetworkObject>());
            Assert.IsNotNull(prefab.GetComponent<NavMeshAgent>());
            Assert.IsNotNull(prefab.GetComponent<FishNet.Component.Transforming.NetworkTransform>());
        }

        /// <summary>FishNet ağdan gelen değerleri bildirim sırasıyla okur ve hemen haber verir: yer, onu kullanan durumdan önce olmalı.</summary>
        [TestCase("_table", "_seated")]
        [TestCase("_standSpot", "_stand")]
        public void Agent_SendsThePlace_BeforeTheStateThatUsesIt(string place, string state)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public; // FishNet derlerken alanı herkese açar.
            var first = typeof(CustomerAgent).GetField(place, flags);
            var second = typeof(CustomerAgent).GetField(state, flags);
            Assert.IsNotNull(first, place);
            Assert.IsNotNull(second, state);
            Assert.Less(first.MetadataToken, second.MetadataToken, place + " " + state + " alanından önce bildirilmeli");
        }

        [Test]
        public void Prefab_CarriesThings_AndStandsOnTheFloor()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(Root + "Prefabs/Customer.prefab");
            Assert.Greater(prefab.GetComponent<CharacterView>().GroundOffset, 0f, "NavMesh zeminden yukarıda; ayak zemine inmeli");
            var hands = new SerializedObject(prefab.GetComponent<CustomerHands>());
            foreach (var model in new[] { "_basketModel", "_laundryModel", "_bagModel" })
            {
                Assert.IsNotNull(hands.FindProperty(model).objectReferenceValue, model);
            }

            var boots = hands.FindProperty("_boots");
            Assert.AreEqual(4, boots.arraySize, "iki ayak, iki konç");
            for (var i = 0; i < boots.arraySize; i++)
            {
                Assert.IsNotNull(boots.GetArrayElementAtIndex(i).FindPropertyRelative("Model").objectReferenceValue);
            }
        }

        [Test]
        public void VenueScene_HasCustomerDirector()
        {
            var scene = System.IO.File.ReadAllText("Assets/_Project/Scenes/Venue.unity");
            var guid = AssetDatabase.AssetPathToGUID(Root + "Runtime/CustomerDirector.cs");
            StringAssert.Contains(guid, scene);
            StringAssert.Contains("m_Name: CustomerDirector", scene);
        }
    }
}
