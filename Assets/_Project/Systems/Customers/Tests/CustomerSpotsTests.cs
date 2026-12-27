using MrWashee.Shared;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Customers.Tests
{
    public sealed class CustomerSpotsTests
    {
        // Laundromat.prefab değerleri: tezgah müşteri tarafı (-1,6; 2,5) işçiye (-X) bakar, kapı (0,0) içeri (+Z) bakar.
        private static CustomerSpots Create(int rowLength = int.MaxValue, float rowGap = 0f)
        {
            var counter = new Pose(new Vector3(-1.6f, 0f, 2.5f), Quaternion.LookRotation(Vector3.left));
            var door = new Pose(Vector3.zero, Quaternion.LookRotation(Vector3.forward));
            var spots = new CustomerSpots(counter, 0.8f, door, 3f, rowLength, rowGap);
            spots.AddMachine(new Pose(new Vector3(4.6f, 0f, 1.5f), Quaternion.LookRotation(Vector3.left)), 0.9f);
            spots.AddTable(new Vector3(-1.8f, 0f, 11f), new[] { new Vector3(-0.9f, 0f, 0f), new Vector3(0.9f, 0f, 0f) });
            return spots;
        }

        [Test]
        public void BrokenFurniture_StopsOnlyAffectedPosesUntilRepair()
        {
            var spots = Create();
            Assert.IsTrue(spots.TryGetSeatTable(0, out var table));
            spots.OnFurnitureBroken(new PropBroken(5, "chair", 0, table), 1);
            Assert.IsFalse(spots.CanSit(1, table));
            Assert.IsTrue(spots.CanSit(2, table));
            spots.OnFurnitureBroken(new PropBroken(6, "casino_table", 0, table), null);
            Assert.IsFalse(spots.CanSit(2, table));
            Assert.IsTrue(spots.CanSit(2, Vector3.zero));
            spots.ResetFurniture();
            Assert.IsTrue(spots.CanSit(1, table));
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
        public void LongQueue_TurnsBackInRows_EachStepIsShort()
        {
            var spots = Create(rowLength: 3, rowGap: 0.85f);
            AssertNear(new Vector3(0f, 0f, 2.5f), spots.QueueSlot(2));
            AssertNear(new Vector3(0f, 0f, 3.35f), spots.QueueSlot(3));
            AssertNear(new Vector3(-0.8f, 0f, 3.35f), spots.QueueSlot(4));
            AssertNear(new Vector3(-0.8f, 0f, 4.2f), spots.QueueSlot(5));
            AssertNear(new Vector3(0f, 0f, 4.2f), spots.QueueSlot(6));
            for (var i = 1; i < 12; i++)
            {
                Assert.That(Vector3.Distance(spots.QueueSlot(i - 1), spots.QueueSlot(i)), Is.LessThan(0.86f), $"{i}. kişi öndekinin arkasında");
                Assert.That(spots.QueueSlot(i).x, Is.LessThan(0.01f), "sıra makinelere uzamaz");
                Assert.That(Vector3.Distance(spots.QueueSlot(i), spots.CounterSide(0.9f)), Is.GreaterThan(0.6f), "sepetlinin yeri boş");
            }
        }

        [Test]
        public void Facing_CounterPersonAhead_Machine_AndCurtain()
        {
            var spots = Create(rowLength: 3, rowGap: 0.85f);
            spots.SetCurtain(new Pose(new Vector3(3f, 0f, 8f), Quaternion.identity), 1f);

            AssertFacing(Vector3.left, spots, CustomerTargetKind.QueueSlot, 0);
            AssertFacing(Vector3.left, spots, CustomerTargetKind.QueueSlot, 1);
            AssertFacing(Vector3.back, spots, CustomerTargetKind.QueueSlot, 3);
            AssertFacing(Vector3.right, spots, CustomerTargetKind.QueueSlot, 4);
            AssertFacing(Vector3.left, spots, CustomerTargetKind.CounterSide, 0);
            AssertFacing(Vector3.right, spots, CustomerTargetKind.Machine, 0);
            AssertFacing(Vector3.forward, spots, CustomerTargetKind.Curtain, 0);
        }

        [Test]
        public void Facing_IsFree_WhereNothingIsUsed()
        {
            var spots = Create();
            Assert.IsNull(spots.FacingOf(new CustomerTarget(CustomerTargetKind.Exit, 0)));
            Assert.IsNull(spots.FacingOf(new CustomerTarget(CustomerTargetKind.Inspection, 0)));
            Assert.IsNull(spots.FacingOf(new CustomerTarget(CustomerTargetKind.Seat, 0)), "oturan masaya döner");
            Assert.IsNull(spots.FacingOf(new CustomerTarget(CustomerTargetKind.Machine, 7)));
        }

        [TestCase(-1.3f, 0f, -1.08f, 0f)]
        [TestCase(1.3f, 0.2f, 1.08f, 0f)]
        [TestCase(0f, -1.3f, 0f, -0.73f)]
        [TestCase(-0.3f, 1.1f, 0f, 0.73f)]
        public void SitSpot_IsAlwaysTheSameDistanceFromTheTable(float x, float z, float expectedX, float expectedZ)
        {
            var table = new Vector3(2f, 0f, 17.5f);
            var spot = CustomerSpots.SitSpot(table + new Vector3(x, 0f, z), table, new Vector2(0.8f, 0.45f), 0.28f);
            AssertNear(table + new Vector3(expectedX, 0f, expectedZ), spot);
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

        private static void AssertFacing(Vector3 expected, CustomerSpots spots, CustomerTargetKind kind, int index)
        {
            var facing = spots.FacingOf(new CustomerTarget(kind, index));
            Assert.IsTrue(facing.HasValue, $"{kind} {index} bir yere bakmalı");
            AssertNear(expected, facing.Value);
        }

        private static void AssertNear(Vector3 expected, Vector3 actual) =>
            Assert.That(Vector3.Distance(expected, actual), Is.LessThan(0.001f), $"{expected} ≠ {actual}");

        [Test]
        public void RestingPlaces_StandInFrontOfTheSeat_AndKnowTheSeat()
        {
            var spots = Create();
            spots.AddChair(new Pose(new Vector3(4f, 0f, 8f), Quaternion.LookRotation(Vector3.left)));
            spots.AddStool(new Pose(new Vector3(-5f, 0f, 22f), Quaternion.LookRotation(Vector3.forward)));
            Assert.AreEqual(1, spots.ChairCount);
            Assert.AreEqual(1, spots.StoolCount);

            foreach (var kind in new[] { CustomerTargetKind.WaitingChair, CustomerTargetKind.BarStool })
            {
                var target = new CustomerTarget(kind, 0);
                Assert.IsTrue(spots.TryGetRest(target, out var seat), kind.ToString());
                var stand = spots.PositionOf(target);
                Assert.That(Vector3.Distance(stand, seat.position), Is.EqualTo(spots.RestStandOff).Within(0.01f), "Oturağın içinde durmaz.");
            }

            Assert.IsFalse(spots.TryGetRest(new CustomerTarget(CustomerTargetKind.Machine, 0), out _));
        }
    }
}
