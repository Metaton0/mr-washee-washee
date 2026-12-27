using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Props.Tests
{
    /// <summary>Greybox eşyalar gerçek ölçüde ve kırık kopyalarıyla aynı boyda (kök ölçeği 1).</summary>
    public sealed class PropSizeTests
    {
        [TestCase("Chair")]
        [TestCase("Bottle")]
        [TestCase("CasinoTable")]
        [TestCase("ShopWindow")]
        public void IntactAndFractured_RootsAreUnscaled(string name)
        {
            var intact = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Systems/Props/Prefabs/{name}.prefab");
            var fractured = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Systems/Props/Prefabs/Fractured/{name}_Fractured.prefab");
            Assert.IsNotNull(intact);
            Assert.IsNotNull(fractured);
            Assert.AreEqual(Vector3.one, intact.transform.localScale, "Sağlam eşyanın kökü ölçeklenmemeli; boyut parçalarda.");
            Assert.AreEqual(Vector3.one, fractured.transform.localScale);
        }

        [Test]
        public void Chair_SeatIsAtSittingHeight()
        {
            var chair = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Systems/Props/Prefabs/Chair.prefab");
            var seat = chair.transform.Find("Intact/Seat");
            Assert.IsNotNull(seat);
            Assert.That(seat.position.y, Is.InRange(0.4f, 0.5f), "Oturma yüksekliği ~45 cm.");
        }

        [Test]
        public void VenueScene_CountsBrokenProps()
        {
            // Oyun testi: hesabı tutan nesne sahnede yoktu, kırılan camın ve masanın parası kesilmiyordu.
            var scene = System.IO.File.ReadAllText("Assets/_Project/Scenes/Venue.unity");
            var guid = UnityEditor.AssetDatabase.AssetPathToGUID("Assets/_Project/Systems/Props/Runtime/PropsController.cs");
            Assert.IsNotEmpty(guid);
            StringAssert.Contains(guid, scene);
        }
    }
}
