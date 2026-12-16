using System.Collections.Generic;
using NUnit.Framework;

namespace MrWashee.Player.Tests
{
    public sealed class SpawnSlotsTests
    {
        [Test]
        public void PlayersInOrder_GetTheirOwnSlot()
        {
            var occupied = new List<int>();
            for (var order = 0; order < 5; order++)
            {
                var slot = SpawnSlots.Pick(order, occupied, 5);
                Assert.AreEqual(order, slot);
                occupied.Add(slot);
            }
        }

        [Test]
        public void OwnSlotTaken_GetsFirstFreeSlot()
        {
            Assert.AreEqual(0, SpawnSlots.Pick(2, new List<int> { 2 }, 5));
            Assert.AreEqual(1, SpawnSlots.Pick(2, new List<int> { 0, 2 }, 5));
        }

        [Test]
        public void HigherOrder_WrapsAround()
        {
            // Dönen oyuncu yeni bir kimlik almaz; ama 5'ten büyük sıra yine 0-4 arası bir nokta alır.
            Assert.AreEqual(1, SpawnSlots.Pick(6, new List<int>(), 5));
        }

        [Test]
        public void AllSlotsTaken_FallsBackToOwnSlot()
        {
            Assert.AreEqual(3, SpawnSlots.Pick(3, new List<int> { 0, 1, 2, 3, 4 }, 5));
        }

        [Test]
        public void NoSlots_ReturnsMinusOne()
        {
            Assert.AreEqual(-1, SpawnSlots.Pick(0, new List<int>(), 0));
        }

        [Test]
        public void NegativeOrder_StaysInRange()
        {
            var slot = SpawnSlots.Pick(-1, null, 5);
            Assert.That(slot, Is.InRange(0, 4));
        }
    }
}
