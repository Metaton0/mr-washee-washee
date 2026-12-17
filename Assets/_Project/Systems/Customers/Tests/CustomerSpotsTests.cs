using MrWashee.Shared;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Customers.Tests
{
    public sealed class CustomerSpotsTests
    {
        // Laundromat.prefab değerleri: tezgah müşteri tarafı (-1,6; 2,5) işçiye (-X) bakar, kapı (0,0) içeri (+Z) bakar.
        private static CustomerSpots Create()
        {
            var counter = new Pose(new Vector3(-1.6f, 0f, 2.5f), Quaternion.LookRotation(Vector3.left));
            var door = new Pose(Vector3.zero, Quaternion.LookRotation(Vector3.forward));
            var spots = new CustomerSpots(counter, 0.8f, door, 3f);
            spots.AddMachine(new Pose(new Vector3(4.6f, 0f, 1.5f), Quaternion.LookRotation(Vector3.left)), 0.9f);
            spots.AddTable(new Vector3(-1.8f, 0f, 11f), new[] { new Vector3(-0.9f, 0f, 0f), new Vector3(0.9f, 0f, 0f) });
            return spots;
        }

        [Test]
        public void SeatTable_IsTheTableTheSeatBelongsTo()
        {
            var spots = Create();
            spots.AddTable(new Vector3(2f, 0f, 11.5f), new[] { new Vector3(0f, 0f, 1f) });

            Assert.IsTrue(spots.TryGetSeatTable(1, out var first));
            AssertNear(new Vector3(-1.8f, 0f, 11f), first);
            Assert.IsTrue(spots.TryGetSeatTable(2, out var second));
            AssertNear(new Vector3(2f, 0f, 11.5f), second);
            Assert.IsFalse(spots.TryGetSeatTable(3, out _));
            Assert.IsFalse(spots.TryGetSeatTable(-1, out _));
        }

        [Test]
        public void Queue_StartsAtCounter_AndGrowsAwayFromWorker()
        {
            var spots = Create();
            AssertNear(new Vector3(-1.6f, 0f, 2.5f), spots.QueueSlot(0));
            AssertNear(new Vector3(-0.8f, 0f, 2.5f), spots.QueueSlot(1));
        }

        [Test]
        public void Street_IsOutsideTheDoor_MachineAndSeatsAreInFront()
        {
            var spots = Create();
            AssertNear(new Vector3(0f, 0f, -3f), spots.Street);
            AssertNear(new Vector3(3.7f, 0f, 1.5f), spots.PositionOf(new CustomerTarget(CustomerTargetKind.Machine, 0)));
            AssertNear(new Vector3(-0.9f, 0f, 11f), spots.PositionOf(new CustomerTarget(CustomerTargetKind.Seat, 1)));
            Assert.AreEqual(2, spots.SeatCount);
        }

        [Test]
        public void Curtain_StandsOnLaundromatSide_OrFallsBackToCounter()
        {
            var spots = Create();
            AssertNear(spots.QueueSlot(0), spots.PositionOf(new CustomerTarget(CustomerTargetKind.Curtain, 0)));
            spots.SetCurtain(new Pose(new Vector3(3f, 0f, 8f), Quaternion.identity), 1f);
            AssertNear(new Vector3(3f, 0f, 7f), spots.PositionOf(new CustomerTarget(CustomerTargetKind.Curtain, 0)));
        }

        [Test]
        public void UnknownSlot_FallsBackToStreet()
        {
            var spots = Create();
            AssertNear(spots.Street, spots.PositionOf(new CustomerTarget(CustomerTargetKind.Machine, 5)));
            AssertNear(spots.Street, spots.PositionOf(new CustomerTarget(CustomerTargetKind.Exit, 0)));
        }

        [Test]
        public void SlotPool_ReservesFirstFree_AndReleases()
        {
            var pool = new SlotPool(2);
            Assert.AreEqual(0, pool.Reserve(10));
            Assert.AreEqual(1, pool.Reserve(11));
            Assert.AreEqual(-1, pool.Reserve(12));
            pool.Release(0);
            Assert.AreEqual(1, pool.FreeCount);
            Assert.AreEqual(0, pool.Reserve(12));
        }

        private static void AssertNear(Vector3 expected, Vector3 actual) =>
            Assert.That(Vector3.Distance(expected, actual), Is.LessThan(0.001f), $"{expected} ≠ {actual}");
    }
}
