using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Tables.Tests
{
    /// <summary>#15 Unity bağlaması: müşteride hile işareti, Venue'de masalar + hile denetimi.</summary>
    public sealed class TablesWiringTests
    {
        private const string CustomerPath = "Assets/_Project/Systems/Customers/Prefabs/Customer.prefab";

        [Test]
        public void CustomerPrefab_HasCheatSuspect_WithHiddenSign()
        {
            var customer = AssetDatabase.LoadAssetAtPath<GameObject>(CustomerPath);
            Assert.IsNotNull(customer);
            var suspect = customer.GetComponent<CheatSuspect>();
            Assert.IsNotNull(suspect, "Müşteri kökünde CheatSuspect yok.");
            var sign = new SerializedObject(suspect).FindProperty("_signIndicator").objectReferenceValue as GameObject;
            Assert.IsNotNull(sign, "Sign Indicator atanmamış.");
            Assert.IsFalse(sign.activeSelf, "İşaret başta kapalı olmalı.");
            Assert.IsNull(sign.GetComponent<Collider>(), "İşaret ragdoll'a çarpmamalı.");
        }

        [Test]
        public void VenueScene_HasTablesAndCheatingWired()
        {
            var text = System.IO.File.ReadAllText("Assets/_Project/Scenes/Venue.unity");
            var controllerGuid = AssetDatabase.AssetPathToGUID("Assets/_Project/Systems/Tables/Runtime/CheatingController.cs");
            var tablesGuid = AssetDatabase.AssetPathToGUID("Assets/_Project/Systems/Tables/Runtime/TablesController.cs");
            StringAssert.Contains(controllerGuid, text, "Venue'de CheatingController yok.");
            StringAssert.Contains(tablesGuid, text, "Venue'de TablesController yok.");
        }
    }
}
