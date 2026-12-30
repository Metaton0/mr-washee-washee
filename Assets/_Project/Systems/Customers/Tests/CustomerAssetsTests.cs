using System.Linq;
using System.Reflection;
using FishNet.Object;
using MrWashee.Characters;
using MrWashee.Shared;
using MrWashee.Venue;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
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

        [TestCase(1, 14, 6, 1)]
        [TestCase(2, 16, 9, 2)]
        [TestCase(3, 16, 10, 2)]
        [TestCase(4, 18, 11, 3)]
        [TestCase(5, 18, 12, 3)]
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
            Assert.AreEqual(18, config.CountsFor(9).Single(c => c.TypeId == "laundry").Count);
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

        /// <summary>Kedi müşteri sırasının içinde oyalanmaz (#187).</summary>
        [Test]
        public void CatFloorSpots_AreOutOfTheQueue()
        {
            const int longQueue = 14;
            const float personAndCat = 0.55f;
            var flow = AssetDatabase.LoadAssetAtPath<CustomerFlowConfig>(Root + "Data/CustomerFlowConfig.asset");
            var cat = AssetDatabase.LoadAssetAtPath<CatConfig>("Assets/_Project/Systems/Venue/Data/CatConfig.asset");
            var counter = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Systems/Venue/Prefabs/Laundromat.prefab")
                .GetComponentsInChildren<Transform>(true).Single(t => t.name == "CounterCustomer");
            var spots = new CustomerSpots(new Pose(counter.position, counter.rotation), flow.QueueSpacing, Pose.identity, 0f,
                flow.QueueRow, flow.QueueRowGap);
            foreach (var spot in cat.Spots.Where(s => s.Kind == CatSpotKind.Floor))
            {
                for (var i = 0; i < longQueue; i++)
                {
                    Assert.Greater(Vector3.Distance(spots.QueueSlot(i), spot.Position), personAndCat, $"{spot.Position}: sıradaki {i}. kişi");
                }
            }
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
        public void EveryMoment_HasLinesInBothLanguages()
        {
            var config = AssetDatabase.LoadAssetAtPath<CustomerFlowConfig>(Root + "Data/CustomerFlowConfig.asset");
            foreach (var language in new[] { "tr", "en" })
            {
                var table = AssetDatabase.LoadAssetAtPath<UnityEngine.Localization.Tables.StringTable>(
                    "Assets/_Project/Shared/Localization/Data/Tables/Customers_" + language + ".asset");
                foreach (CustomerMoment moment in System.Enum.GetValues(typeof(CustomerMoment)))
                {
                    var lines = config.LinesFor(moment);
                    Assert.Greater(lines.Length, 1, moment.ToString());
                    foreach (var key in lines)
                    {
                        Assert.IsNotEmpty(table.GetEntry(key)?.Value ?? string.Empty, language + ": " + key);
                    }
                }
            }
        }

        [Test]
        public void Habits_AreConfigured_AndPlacesToSitExist()
        {
            var habits = AssetDatabase.LoadAssetAtPath<CustomerFlowConfig>(Root + "Data/CustomerFlowConfig.asset").Habits;
            Assert.Greater(habits.LoadSeconds, 0f);
            Assert.Greater(habits.AloneSeconds, 0f);
            Assert.Greater(habits.ExploreSeconds, 0f);
            Assert.LessOrEqual(habits.ChairShare + habits.FloorShare, 1f);

            var chairs = Anchors("Laundromat", VenueAnchors.WaitingChairPrefix);
            var stools = Anchors("Bar", VenueAnchors.BarStoolPrefix);
            Assert.Greater(chairs, habits.SparedChairs, "Yıkaması sürene de yer kalmalı.");
            Assert.AreEqual(3, stools, "Bar önündeki tabure sayısı.");
        }

        private static int Anchors(string prefab, string prefix)
        {
            var root = AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>("Assets/_Project/Systems/Venue/Prefabs/" + prefab + ".prefab");
            var anchors = root.transform.Find(VenueAnchors.Root);
            var count = 0;
            while (anchors.Find(VenueAnchors.Numbered(prefix, count + 1)) != null)
            {
                count++;
            }

            return count;
        }

        [Test]
        public void Types_KnowHowTheyBehaveInTheCasino()
        {
            CustomerTypeSpec Spec(string file) => AssetDatabase.LoadAssetAtPath<CustomerTypeDefinition>(Root + "Data/" + file + ".asset").ToSpec();
            Assert.IsTrue(Spec("RegularCustomer").NeedsCompany);
            Assert.IsFalse(Spec("GluttonCustomer").NeedsCompany, "Oburun derdi yemek.");
            Assert.IsTrue(Spec("LaundryCustomer").ComesBack, "Perdeden geçirilen çamaşır müşterisi dükkanı terk etmez.");
            Assert.IsFalse(Spec("CopCustomer").ComesBack);
            Assert.AreEqual(0f, Spec("CopCustomer").CasinoCuriosity, "Polis masaya oturmaz.");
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
