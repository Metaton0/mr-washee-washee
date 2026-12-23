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
            new CatRules(walkSpeed: 1f, hopDistance: 0.5f, idleMin: 1f, idleMax: 1f, sleepMin: 10f, sleepMax: 10f,
                knockDuration: 2f, petDuration: 3f, petCooldown: 5f, floorWeight: floor, sleepWeight: sleep, shelfWeight: shelf);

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
        public void Step_HopsOnlyNearTarget()
        {
            var from = new Vector3(0f, 0f, 0f);
            var to = new Vector3(2f, 1f, 0f);

            var far = CatBrain.Step(from, to, 1f, 0.5f, 1f);
            var near = CatBrain.Step(new Vector3(1.6f, 0f, 0f), to, 1f, 0.5f, 0.2f);

            Assert.AreEqual(0f, far.y, 1e-4f, "uzaktayken zeminde");
            Assert.Greater(near.y, 0f, "yaklaşınca yükselir");
            Assert.AreEqual(to, CatBrain.Step(new Vector3(1.95f, 0.9f, 0f), to, 1f, 0.5f, 1f));
        }

        [Test]
        public void Step_WalksAroundObstacle_AndArrives()
        {
            var obstacles = new[] { new CatObstacle(new Vector3(0f, 0f, 0f), 1f) };
            var to = new Vector3(3f, 0f, 0f);
            foreach (var startZ in new[] { 0f, 0.4f, -0.7f })
            {
                var at = new Vector3(-3f, 0f, startZ);
                var steps = 0;
                while (at != to && steps++ < 400)
                {
                    at = CatBrain.Step(at, to, 1f, 0.5f, 0.05f, obstacles);
                    Assert.GreaterOrEqual(new Vector2(at.x, at.z).magnitude, 1f - 0.01f, "engelin içine girdi");
                }

                Assert.AreEqual(to, at, "vardı");
                Assert.Less(steps * 0.05f, 8f, "kısa yoldan dolaştı");
            }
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
