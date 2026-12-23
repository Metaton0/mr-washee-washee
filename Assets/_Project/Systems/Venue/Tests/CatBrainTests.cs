using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using Random = System.Random;

namespace MrWashee.Venue.Tests
{
    public class CatBrainTests
    {
        // Sabit sayılar test kurgusu: zemin 0-1, uyku 2, raf 3, nöbet 4.
        private static readonly CatSpot[] Spots =
        {
            new CatSpot(new Vector3(0f, 0f, 0f), CatSpotKind.Floor),
            new CatSpot(new Vector3(2f, 0f, 0f), CatSpotKind.Floor),
            new CatSpot(new Vector3(0f, 1f, 3f), CatSpotKind.Sleep),
            new CatSpot(new Vector3(-2f, 1f, 0f), CatSpotKind.Shelf),
            new CatSpot(new Vector3(0f, 0f, -3f), CatSpotKind.Guard)
        };

        private static CatRules Rules(float floor = 1f, float sleep = 0f, float shelf = 0f) =>
            new CatRules(walkSpeed: 1f, hopSpeed: 10f, turnSpeed: 36000f, crouchSeconds: 0f, hopPitch: 0f, idleMin: 1f, idleMax: 1f,
                sleepMin: 10f, sleepMax: 10f, knockDuration: 2f, petDuration: 3f, petCooldown: 5f, floorWeight: floor,
                sleepWeight: sleep, shelfWeight: shelf);

        private static void Run(CatBrain brain, float seconds, float step = 0.1f)
        {
            for (var t = 0f; t < seconds; t += step)
            {
                brain.Tick(step);
            }
        }

        [Test]
        public void Start_IdlesAtStartSpot()
        {
            var brain = new CatBrain(Rules(), Spots, new Random(1));

            Assert.AreEqual(CatState.Idle, brain.State);
            Assert.AreEqual(Spots[0].Position, brain.Position);
        }

        [Test]
        public void IdleOver_WalksToAnotherFloorSpot()
        {
            var brain = new CatBrain(Rules(), Spots, new Random(1));

            Run(brain, 1.05f);

            Assert.AreEqual(CatState.Walking, brain.State);
            Assert.AreEqual(1, brain.SpotIndex);
        }

        [Test]
        public void Walk_ArrivesAndIdlesAgain()
        {
            var brain = new CatBrain(Rules(), Spots, new Random(1));

            Run(brain, 1.05f + 2.1f);

            Assert.AreEqual(CatState.Idle, brain.State);
            Assert.AreEqual(Spots[1].Position, brain.Position);
        }

        [Test]
        public void SleepWeight_GoesToSleepSpotAndSleeps()
        {
            var brain = new CatBrain(Rules(floor: 0f, sleep: 1f), Spots, new Random(1));

            Run(brain, 1.05f + 3.2f);

            Assert.AreEqual(CatState.Sleeping, brain.State);
            Assert.AreEqual(2, brain.SpotIndex);
            Assert.AreEqual(Spots[2].Position.y, brain.Position.y, 1e-4f, "zıplayıp üstüne çıktı");
        }

        [Test]
        public void ShelfWeight_KnocksOnArrival()
        {
            var brain = new CatBrain(Rules(floor: 0f, shelf: 1f), Spots, new Random(1));
            var knocked = new List<int>();
            brain.Knocked += knocked.Add;

            Run(brain, 1.05f + 2.4f);

            Assert.AreEqual(CatState.Knocking, brain.State);
            CollectionAssert.AreEqual(new[] { 3 }, knocked);
        }

        [Test]
        public void CopInside_WalksToGuardAndStaysUntilCopLeaves()
        {
            var brain = new CatBrain(Rules(), Spots, new Random(1));

            brain.SetCopInside(true);
            Run(brain, 3.2f);
            Assert.AreEqual(CatState.Guarding, brain.State);
            Assert.AreEqual(4, brain.SpotIndex);

            Run(brain, 30f);
            Assert.AreEqual(CatState.Guarding, brain.State, "polis çıkmadan kalkmaz");

            brain.SetCopInside(false);
            brain.Tick(0.1f);
            Assert.AreNotEqual(CatState.Guarding, brain.State);
        }

        [Test]
        public void CopArrives_WakesSleepingCat()
        {
            var brain = new CatBrain(Rules(floor: 0f, sleep: 1f), Spots, new Random(1));
            Run(brain, 1.05f + 3.2f);
            Assert.AreEqual(CatState.Sleeping, brain.State);

            brain.SetCopInside(true);

            Assert.AreEqual(CatState.Walking, brain.State);
            Assert.AreEqual(4, brain.SpotIndex);
        }

        [Test]
        public void Pet_Purrs_ThenCooldownRefusesUntilOver()
        {
            var brain = new CatBrain(Rules(), Spots, new Random(1));

            Assert.IsTrue(brain.Pet());
            Assert.AreEqual(CatState.Purring, brain.State);
            Assert.IsFalse(brain.Pet(), "bekleme süresi");

            Run(brain, 5.1f);
            Assert.IsTrue(brain.Pet());
        }

        [Test]
        public void CopArrives_InTheAir_CatLandsFirst()
        {
            var brain = new CatBrain(Rules(floor: 0f, sleep: 1f), Spots, new Random(1));
            for (var i = 0; i < 1000 && !brain.Body.InAir; i++)
            {
                brain.Tick(0.02f);
            }

            Assert.IsTrue(brain.Body.InAir);
            brain.SetCopInside(true);
            Assert.AreEqual(2, brain.SpotIndex, "havada yolunu değiştirmez");
            Assert.IsFalse(brain.Pet(), "havada sevilmez");

            Run(brain, 0.5f, 0.02f);

            Assert.AreEqual(CatState.Walking, brain.State);
            Assert.AreEqual(4, brain.SpotIndex, "konunca nöbete gider");
        }

        [Test]
        public void ClosedRoom_IsNeverChosen()
        {
            var spots = new List<CatSpot>(Spots)
            {
                new CatSpot(new Vector3(4f, 0f, 0f), CatSpotKind.Floor, "room.x"),
                new CatSpot(new Vector3(4f, 1f, 3f), CatSpotKind.Sleep, "room.x")
            };
            var brain = new CatBrain(Rules(floor: 1f, sleep: 1f), spots, new Random(7), isRoomOpen: _ => false);

            var visited = Visit(brain, 600f);

            CollectionAssert.IsSubsetOf(visited, new[] { 0, 1, 2 }, "duvarın arkasına yürümez");
        }

        [Test]
        public void OpenedRoom_JoinsTheChoices()
        {
            var spots = new List<CatSpot>(Spots) { new CatSpot(new Vector3(4f, 0f, 0f), CatSpotKind.Floor, "room.x") };
            var open = false;
            var brain = new CatBrain(Rules(), spots, new Random(7), isRoomOpen: id => open && id == "room.x");
            CollectionAssert.DoesNotContain(Visit(brain, 100f), 5);

            open = true;

            CollectionAssert.Contains(Visit(brain, 100f), 5, "duvar yıkılınca oraya da gider");
        }

        [Test]
        public void OnlyClosedSleepSpots_CatRestsOnTheFloor()
        {
            var spots = new[]
            {
                new CatSpot(new Vector3(0f, 0f, 0f), CatSpotKind.Floor),
                new CatSpot(new Vector3(2f, 0f, 0f), CatSpotKind.Floor),
                new CatSpot(new Vector3(4f, 1f, 3f), CatSpotKind.Sleep, "room.x")
            };
            var brain = new CatBrain(Rules(floor: 0f, sleep: 1f), spots, new Random(1), isRoomOpen: _ => false);

            CollectionAssert.DoesNotContain(Visit(brain, 60f), 2);
        }

        private static HashSet<int> Visit(CatBrain brain, float seconds)
        {
            var visited = new HashSet<int>();
            for (var t = 0f; t < seconds; t += 0.1f)
            {
                brain.Tick(0.1f);
                visited.Add(brain.SpotIndex);
            }

            return visited;
        }

        [Test]
        public void SameSeed_SameChoices()
        {
            var a = new CatBrain(Rules(1f, 1f, 1f), Spots, new Random(42));
            var b = new CatBrain(Rules(1f, 1f, 1f), Spots, new Random(42));

            Run(a, 60f);
            Run(b, 60f);

            Assert.AreEqual(a.SpotIndex, b.SpotIndex);
            Assert.AreEqual(a.State, b.State);
        }

        [Test]
        public void NoSpots_Throws()
        {
            Assert.Throws<ArgumentException>(() => new CatBrain(Rules(), Array.Empty<CatSpot>(), new Random(1)));
        }
    }
}
