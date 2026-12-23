using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Orders.Tests
{
    /// <summary>İki paket üst üste doğmaz (#187).</summary>
    public sealed class DropSpotsTests
    {
        private static readonly Vector3 Drop = new Vector3(1.2f, 0f, 11.2f);
        private static readonly Vector3 Step = new Vector3(0f, 0f, 0.9f);

        [Test]
        public void EmptyDepot_UsesTheDropPoint() =>
            Assert.AreEqual(Drop, DropSpots.Free(Drop, Step, new List<Vector3>()));

        [Test]
        public void EveryNewBox_StandsApartFromTheOthers()
        {
            var taken = new List<Vector3>();
            for (var i = 0; i < 4; i++)
            {
                var spot = DropSpots.Free(Drop, Step, taken);
                foreach (var other in taken)
                {
                    Assert.GreaterOrEqual(Vector3.Distance(other, spot), Step.magnitude * 0.95f);
                }

                taken.Add(spot);
            }
        }

        [Test]
        public void BoxPushedHalfway_IsStillAvoided()
        {
            var taken = new List<Vector3> { Drop + Step * 0.5f + Vector3.up * 0.2f };
            var spot = DropSpots.Free(Drop, Step, taken);
            Assert.GreaterOrEqual(Mathf.Abs(spot.z - taken[0].z), Step.magnitude * 0.95f);
        }
    }
}
