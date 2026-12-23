using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Venue.Tests
{
    /// <summary>Kedinin yolu (#187): dibine atlar, zeminde yürür, kapıdan geçer, zıplar. Sayılar test kurgusu.</summary>
    public sealed class CatBodyTests
    {
        private const float Dt = 0.02f;
        private const float HopPitch = 50f;

        // Dolap: kenarı x 2,5'te, üstü 1,2 m. Duvar z 5'te, kapısı x 2'de.
        private static readonly CatSpot[] Spots =
        {
            new CatSpot(new Vector3(0f, 0f, 0f), CatSpotKind.Floor),
            new CatSpot(new Vector3(3f, 1.2f, 0f), CatSpotKind.Sleep, new Vector3(2f, 0f, 0f), 270f),
            new CatSpot(new Vector3(-1f, 0f, 8f), CatSpotKind.Floor),
            new CatSpot(new Vector3(-2f, 2f, 7f), CatSpotKind.Shelf, new Vector3(-1f, 0f, 7f), 90f)
        };

        private static readonly CatDoor Door = new CatDoor(new Vector3(2f, 0f, 4.5f), new Vector3(2f, 0f, 5.5f));

        private static CatBody Create(int at, float yaw = 0f, IReadOnlyList<CatObstacle> obstacles = null)
        {
            var rules = new CatRules(walkSpeed: 1f, hopSpeed: 2.5f, turnSpeed: 400f, crouchSeconds: 0.25f, hopPitch: HopPitch,
                idleMin: 1f, idleMax: 1f, sleepMin: 1f, sleepMax: 1f, knockDuration: 1f, petDuration: 1f, petCooldown: 1f,
                floorWeight: 1f, sleepWeight: 0f, shelfWeight: 0f);
            var body = new CatBody(rules, Spots, obstacles, Door);
            body.Place(Spots[at].Position, yaw, at);
            return body;
        }

        private static IEnumerable<CatBody> Steps(CatBody body, float seconds = 60f, float dt = Dt)
        {
            for (var t = 0f; t < seconds && body.Walking; t += dt)
            {
                body.Tick(dt);
                yield return body;
            }
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        [TestCase(1, 3)]
        [TestCase(3, 1)]
        public void Route_StaysOnTheFloor_AndOnlyHopsBetweenFootAndTop(int from, int to)
        {
            var body = Create(from);
            var hops = 0;
            var wasInAir = false;
            body.WalkTo(to);
            foreach (var step in Steps(body))
            {
                hops += step.InAir && !wasInAir ? 1 : 0;
                wasInAir = step.InAir;
                if (!step.InAir && step.Position != Spots[from].Position && step.Position != Spots[to].Position)
                {
                    Assert.AreEqual(0f, step.Position.y, 1e-4f, "yürürken ayağı yerde: " + step.Position);
                }
            }

            Assert.IsFalse(body.Walking, "vardı");
            Assert.AreEqual(Spots[to].Position, body.Position);
            Assert.AreEqual((Spots[from].IsHigh ? 1 : 0) + (Spots[to].IsHigh ? 1 : 0), hops);
        }

        [TestCase(0, 1)]
        [TestCase(1, 0)]
        public void Hop_IsAboveTheTop_WhereTheEdgeIs(int from, int to)
        {
            const float edge = 2.5f;
            var body = Create(from);
            body.WalkTo(to);
            var last = body.Position;
            var crossed = false;
            foreach (var step in Steps(body))
            {
                if (step.InAir && (last.x - edge) * (step.Position.x - edge) <= 0f)
                {
                    crossed = true;
                    Assert.GreaterOrEqual(Mathf.Min(last.y, step.Position.y), 1.1f, "kenarın içinden geçti");
                }

                last = step.Position;
            }

            Assert.IsTrue(crossed);
        }

        [Test]
        public void Hop_CrouchesFirst_AndTheBodyFollowsTheArc()
        {
            var up = Create(0);
            up.WalkTo(1);
            var highest = 0f;
            var crouched = false;
            foreach (var step in Steps(up))
            {
                crouched |= step.Hopping && !step.InAir && step.Crouch > 0.5f;
                Assert.LessOrEqual(Mathf.Abs(step.Pitch), HopPitch + 0.01f);
                Assert.IsTrue(step.InAir || step.Pitch == 0f, "yerde düz durur");
                highest = Mathf.Max(highest, step.Pitch);
            }

            Assert.IsTrue(crouched, "zıplamadan çömeldi");
            Assert.Greater(highest, 30f, "çıkarken burnu yukarıda");

            var down = Create(1, 270f);
            down.WalkTo(0);
            var lowest = 0f;
            foreach (var step in Steps(down))
            {
                lowest = Mathf.Min(lowest, step.Pitch);
            }

            Assert.Less(lowest, -30f, "inerken ön ayakları önde");
        }

        [TestCase(0, 2)]
        [TestCase(2, 0)]
        [TestCase(1, 3)]
        public void OtherRoom_IsReachedThroughTheDoor(int from, int to)
        {
            const float wall = 5f;
            var body = Create(from);
            body.WalkTo(to);
            var last = body.Position;
            var crossings = 0;
            foreach (var step in Steps(body))
            {
                if ((last.z - wall) * (step.Position.z - wall) < 0f)
                {
                    crossings++;
                    Assert.AreEqual(2f, step.Position.x, 0.05f, "duvardan geçti");
                }

                last = step.Position;
            }

            Assert.AreEqual(1, crossings);
            Assert.AreEqual(Spots[to].Position, body.Position);
        }

        [Test]
        public void Walk_TurnsFirst_NeverSlidesBackwards()
        {
            var body = Create(0, yaw: 270f); // Hedef tam arkasında.
            body.WalkTo(1);
            var last = body.Position;
            var turning = 0f;
            foreach (var step in Steps(body))
            {
                var moved = step.Position - last;
                last = step.Position;
                if (step.InAir)
                {
                    break;
                }

                Assert.GreaterOrEqual(Vector3.Dot(moved, Quaternion.Euler(0f, step.Yaw, 0f) * Vector3.forward), -1e-4f, "geri geri yürüdü");
                turning += moved.sqrMagnitude < 1e-8f ? Dt : 0f;
            }

            Assert.Greater(turning, 0.15f, "önce olduğu yerde döndü");
        }

        [Test]
        public void AfterArriving_TurnsToTheSpotsYaw()
        {
            var body = Create(0);
            body.WalkTo(1);
            foreach (var _ in Steps(body))
            {
            }

            for (var i = 0; i < 50; i++)
            {
                body.Tick(Dt);
            }

            Assert.AreEqual(0f, Mathf.DeltaAngle(270f, body.Yaw), 0.1f);
        }

        [Test]
        public void Walk_GoesAroundTheObstacle()
        {
            var spots = new[]
            {
                new CatSpot(new Vector3(3f, 0f, 0f), CatSpotKind.Floor)
            };
            var obstacles = new[] { new CatObstacle(new Vector3(0f, 0f, 0f), 1f) };
            foreach (var startZ in new[] { 0f, 0.4f, -0.7f })
            {
                var body = new CatBody(new CatRules(1f, 2f, 400f, 0f, 0f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 0f, 0f), spots, obstacles);
                body.Place(new Vector3(-3f, 0f, startZ), 90f);
                body.WalkTo(0);
                var seconds = 0f;
                foreach (var step in Steps(body))
                {
                    seconds += Dt;
                    Assert.GreaterOrEqual(new Vector2(step.Position.x, step.Position.z).magnitude, 1f - 0.01f, "engelin içine girdi");
                }

                Assert.AreEqual(spots[0].Position, body.Position, "vardı");
                Assert.Less(seconds, 8f, "kısa yoldan dolaştı");
            }
        }

        [Test]
        public void FrameRate_DoesNotChangeTheRoute()
        {
            var smooth = Create(1);
            var choppy = Create(1);
            smooth.WalkTo(3);
            choppy.WalkTo(3);
            for (var second = 0; second < 25; second++)
            {
                for (var i = 0; i < 100; i++)
                {
                    smooth.Tick(0.01f);
                }

                for (var i = 0; i < 20; i++)
                {
                    choppy.Tick(0.05f);
                }

                Assert.Less(Vector3.Distance(smooth.Position, choppy.Position), 0.2f, second + ". saniye");
            }

            Assert.AreEqual(Spots[3].Position, smooth.Position);
            Assert.AreEqual(Spots[3].Position, choppy.Position);
        }

        [Test]
        public void Follow_LateClient_CatchesUp()
        {
            var host = Create(1);
            var client = Create(1);
            host.WalkTo(0);
            client.WalkTo(0);
            for (var i = 0; i < 100; i++)
            {
                host.Tick(Dt);
            }

            client.Follow(host.Walked);

            Assert.Less(Vector3.Distance(host.Position, client.Position), 0.1f);
        }

        [Test]
        public void Follow_EarlyClient_WaitsForTheHost()
        {
            var host = Create(0, 90f);
            var client = Create(0, 90f);
            host.WalkTo(1);
            client.WalkTo(1);
            for (var i = 0; i < 25; i++)
            {
                host.Tick(Dt);
                client.Tick(Dt);
                client.Tick(Dt);
            }

            var ahead = client.Position;
            client.Follow(host.Walked);
            for (var i = 0; i < 25; i++)
            {
                host.Tick(Dt);
                client.Tick(Dt);
                Assert.GreaterOrEqual(client.Position.x, ahead.x, "geri sıçramaz");
            }

            Assert.AreEqual(host.Position.x, client.Position.x, 0.05f);
        }
    }
}
