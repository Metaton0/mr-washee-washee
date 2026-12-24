using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Street.Tests
{
    /// <summary>Trafik (#191): şerit takibi, güvenli mesafe, insanın önünde durma, ışık ve kavşak sırası, gizli doğuş.</summary>
    public sealed class TrafficSimTests
    {
        private const float Dt = 1f / 30f;

        private static void Run(TrafficSim sim, float seconds, System.Action each = null, IReadOnlyList<RoadPerson> people = null)
        {
            for (var t = 0f; t < seconds; t += Dt)
            {
                sim.Step(Dt, people ?? StreetTestData.Nobody, null);
                each?.Invoke();
            }
        }

        [Test]
        public void Path_RoundsCorners_AndKeepsTheRadius()
        {
            var path = StreetPath.FromCorners(new[] { new PathCorner(0f, 0f), new PathCorner(10f, 0f, 4f), new PathCorner(10f, 10f) });

            Assert.AreEqual(12f + Mathf.PI * 2f, path.Length, 0.05f);
            Assert.AreEqual(4f, path.Radius(6f + Mathf.PI), 0.3f);
            Assert.IsTrue(float.IsInfinity(path.Radius(2f)));
        }

        [Test]
        public void Car_FollowsItsLane_ThroughATurn_WithoutDrifting()
        {
            var layout = StreetTestData.Layout();
            var network = new LaneNetwork(layout.lanes, layout.crossings);
            var sim = new TrafficSim(network, StreetTestData.Manual(), StreetTestData.Kinds(), 3);
            var lane = network.IndexOf("e_right");
            var car = sim.Add(0, lane, 0.1f, 3f);
            var worst = 0f;
            var turned = 0f;
            Run(sim, 4f, () =>
            {
                var path = car.Lane.Path;
                worst = Mathf.Max(worst, Vector2.Distance(car.PointAt(0f), path.Point(car.S)));
                turned = Vector2.Angle(new Vector2(1f, 0f), car.Heading);
            });

            Assert.Less(worst, 0.01f);
            Assert.AreEqual(90f, turned, 3f, "Yan sokağa dönmüş olmalı.");
            Assert.AreEqual("south_out", car.Lane.Spec.id);
        }

        [Test]
        public void Car_SlowsDownForCorners()
        {
            var layout = StreetTestData.Layout();
            var tuning = StreetTestData.Manual();
            var network = new LaneNetwork(layout.lanes, layout.crossings);
            var sim = new TrafficSim(network, tuning, StreetTestData.Kinds(), 3);
            var car = sim.Add(0, network.IndexOf("east_out"), 1f, tuning.driving.cruiseSpeed);
            var side = 0f;
            Run(sim, 8f, () => side = Mathf.Max(side, car.Speed * car.Speed / car.Lane.Path.Radius(Mathf.Min(car.S, car.Lane.Length))));

            Assert.Less(side, tuning.driving.corneringGrip * 1.6f);
        }

        [Test]
        public void Follower_KeepsASafeGap_WhenTheLeaderStops()
        {
            var tuning = StreetTestData.Manual();
            var sim = StreetTestData.Straight(tuning);
            var wall = new List<RoadPerson> { new RoadPerson(new Vector2(70f, 0f), Vector2.zero, 0.3f) };
            var lead = sim.Add(0, 0, 30f, 6f);
            var follow = sim.Add(1, 0, 20f, 7f);
            var closest = float.PositiveInfinity;
            Run(sim, 20f, () => closest = Mathf.Min(closest, lead.S - follow.S - (lead.Kind.length + follow.Kind.length) * 0.5f), wall);

            Assert.Less(lead.Speed, 0.05f);
            Assert.Less(follow.Speed, 0.05f);
            Assert.Greater(closest, 0.7f);
            Assert.IsTrue(lead.Braking);
        }

        [Test]
        public void Car_StopsInFrontOfAPerson_AndGoesOnWhenTheyLeave()
        {
            var tuning = StreetTestData.Manual();
            var sim = StreetTestData.Straight(tuning);
            var people = new List<RoadPerson> { new RoadPerson(new Vector2(40f, 0.4f), Vector2.zero, 0.32f) };
            var car = sim.Add(0, 0, 5f, 6f);
            Run(sim, 15f, null, people);
            var front = car.S + car.Kind.length * 0.5f;

            Assert.Less(car.Speed, 0.05f);
            Assert.Greater(40f - front, 1f, "Önünde durur, dokunmaz.");
            Assert.Less(40f - front, 4f, "Uzakta da kalmaz.");

            Run(sim, 60f, null, people);
            Assert.Less(car.S + car.Kind.length * 0.5f, 39f, "Kişi durduğu sürece bekler, sıkılıp ezmez.");

            people.Clear();
            Run(sim, 4f, null, people);
            Assert.Greater(car.S, 42f);
        }

        [Test]
        public void Car_NeverTouches_APersonWhoStepsOutSuddenly()
        {
            var sim = StreetTestData.Straight(StreetTestData.Manual());
            var people = new List<RoadPerson>();
            var car = sim.Add(0, 0, 5f, 6.5f);
            Run(sim, 3f, null, people);
            var at = car.S + car.Kind.length * 0.5f + 1.4f;
            people.Add(new RoadPerson(new Vector2(at, 0f), Vector2.zero, 0.32f));
            Run(sim, 5f, null, people);

            Assert.Less(car.S + car.Kind.length * 0.5f, at - 0.32f + 0.001f);
        }

        [Test]
        public void Car_IgnoresPeopleOnTheSidewalk()
        {
            var sim = StreetTestData.Straight(StreetTestData.Manual());
            var people = new List<RoadPerson> { new RoadPerson(new Vector2(40f, 1.7f), Vector2.zero, 0.32f) };
            var car = sim.Add(0, 0, 5f, 6f);
            Run(sim, 8f, null, people);

            Assert.Greater(car.S, 45f);
        }

        [Test]
        public void Crossing_CarYields_OnlyUntilThePersonHasCrossed()
        {
            var sim = StreetTestData.Straight(StreetTestData.Manual(), true);
            var car = sim.Add(0, 0, 20f, 6f);
            Run(sim, 7f, () => sim.AskToCross(0));

            Assert.Less(car.Speed, 0.1f);
            Assert.Less(car.S + car.Kind.length * 0.5f, 49f);
            Assert.IsTrue(sim.IsCrossingClear(0), "Duran aracın önünden geçilir.");

            Run(sim, 5f);
            Assert.Greater(car.S, 52f, "Geçen yoksa yoluna gider.");
        }

        [Test]
        public void Crossing_IsNotClear_WhileACarCannotStop()
        {
            var sim = StreetTestData.Straight(StreetTestData.Manual(), true);
            sim.Add(0, 0, 44f, 6f);
            Run(sim, 0.1f);

            Assert.IsFalse(sim.IsCrossingClear(0));
        }

        [Test]
        public void Crossing_LoiteringPerson_DoesNotBlockTheStreetForever()
        {
            var tuning = StreetTestData.Manual();
            var sim = StreetTestData.Straight(tuning, true);
            var car = sim.Add(0, 0, 20f, 6f);
            Run(sim, tuning.loiterSeconds + 12f, () => sim.AskToCross(0));

            Assert.Greater(car.S, 55f);
        }

        [Test]
        public void Signals_NeverGiveGreenToBothRoads()
        {
            var plan = new SignalPlan(new SignalTuning());
            var main = 0;
            var side = 0;
            for (var t = 0f; t < plan.Cycle * 2f; t += 0.05f)
            {
                plan.Tick(0.05f);
                var a = plan.Color(SignalPlan.Main);
                var b = plan.Color(SignalPlan.Side);
                Assert.IsTrue(a == SignalColor.Red || b == SignalColor.Red);
                main += a == SignalColor.Green ? 1 : 0;
                side += b == SignalColor.Green ? 1 : 0;
            }

            Assert.Greater(main, side);
            Assert.Greater(side, 0);
        }

        [Test]
        public void Junction_LeftTurn_WaitsForOncomingTraffic()
        {
            var layout = StreetTestData.Layout();
            var network = new LaneNetwork(layout.lanes, layout.crossings);
            var sim = new TrafficSim(network, StreetTestData.Manual(), StreetTestData.Kinds(), 5);
            var west = network.IndexOf("west_in");
            var east = network.IndexOf("east_in");
            var left = network.IndexOf("w_left");
            var turning = sim.Add(0, east, network.Lanes[east].Length - 9f, 4f, left);
            var oncoming = sim.Add(0, west, network.Lanes[west].Length - 14f, 6f, network.IndexOf("e_straight"));
            var turnedFirst = false;
            Run(sim, 9f, () => turnedFirst |= turning.Lane.Index == left && oncoming.Lane.Index == west);

            Assert.IsFalse(turnedFirst, "Karşıdan gelen önce geçer.");
            Assert.AreNotEqual(east, turning.Lane.Index, "Yol boşalınca döner.");
        }

        [Test]
        public void Junction_ConflictingPaths_AreNeverUsedTogether()
        {
            var layout = StreetTestData.Layout();
            for (var seed = 0; seed < 4; seed++)
            {
                var sim = StreetTestData.Traffic(layout, new TrafficTuning { maxCars = 8, spawnSeconds = new Vector2(0.5f, 2f) }, seed);
                Run(sim, 240f, () =>
                {
                    foreach (var a in sim.Cars)
                    {
                        foreach (var b in sim.Cars)
                        {
                            if (a.Id < b.Id && a.Lane.IsConnector && b.Lane.IsConnector)
                            {
                                CollectionAssert.DoesNotContain(a.Lane.Conflicts, b.Lane.Index, $"{a.Lane.Spec.id} / {b.Lane.Spec.id}");
                            }
                        }
                    }
                });
            }
        }

        [Test]
        public void Cars_NeverOverlap_AndTrafficKeepsMoving()
        {
            var layout = StreetTestData.Layout();
            for (var seed = 0; seed < 4; seed++)
            {
                var sim = StreetTestData.Traffic(layout, new TrafficTuning { maxCars = 8, spawnSeconds = new Vector2(0.5f, 2f) }, seed);
                var seen = new HashSet<int>();
                Run(sim, 300f, () =>
                {
                    foreach (var a in sim.Cars)
                    {
                        seen.Add(a.Id);
                        foreach (var b in sim.Cars)
                        {
                            Assert.IsTrue(a.Id >= b.Id || !Overlap(a, b), $"tohum {seed}: {a.Lane.Spec.id}@{a.S:0.0} / {b.Lane.Spec.id}@{b.S:0.0}");
                        }
                    }

                    Assert.LessOrEqual(sim.Cars.Count, 8);
                });
                Assert.Greater(seen.Count, 40, "Beş dakikada akış durmamalı.");
            }
        }

        [Test]
        public void LargeCars_StayOutOfNarrowStreets()
        {
            var sim = StreetTestData.Traffic(StreetTestData.Layout(), new TrafficTuning { maxCars = 8, spawnSeconds = new Vector2(0.5f, 2f) }, 9);
            var large = 0;
            Run(sim, 200f, () =>
            {
                foreach (var car in sim.Cars)
                {
                    large += car.Kind.large ? 1 : 0;
                    Assert.IsFalse(car.Kind.large && car.Lane.Spec.narrow);
                }
            });

            Assert.Greater(large, 0);
        }

        [Test]
        public void Spawn_HappensOnlyWhereHidden()
        {
            var layout = StreetTestData.Layout();
            var sim = StreetTestData.Traffic(layout, new TrafficTuning { spawnSeconds = new Vector2(0.2f, 0.4f) }, 2);
            for (var t = 0f; t < 20f; t += Dt)
            {
                sim.Step(Dt, StreetTestData.Nobody, (_, __) => false);
            }

            Assert.AreEqual(0, sim.Cars.Count);
        }

        [Test]
        public void EntriesAndExits_AreHidden_FromEverywhereThePlayerCanStand()
        {
            var layout = StreetTestData.Layout();
            var network = new LaneNetwork(layout.lanes, layout.crossings);
            var sight = new SightBlockers(layout.blockers);
            foreach (var eye in StreetLayoutTests.PlayerSpots(layout))
            {
                foreach (var lane in network.Lanes)
                {
                    if (lane.IsEntry)
                    {
                        Assert.IsTrue(sight.IsHidden(eye, lane.Path.Point(2.6f), 2.6f), $"{lane.Spec.id} başı {eye} noktasından görünüyor");
                    }

                    if (lane.IsExit)
                    {
                        Assert.IsTrue(sight.IsHidden(eye, lane.Path.Point(lane.Length - 2.6f), 2.6f), $"{lane.Spec.id} sonu {eye} noktasından görünüyor");
                    }
                }
            }
        }

        private static bool Overlap(Car a, Car b)
        {
            if ((a.Position - b.Position).sqrMagnitude > 40f)
            {
                return false;
            }

            return !Separated(a, b) && !Separated(b, a);
        }

        /// <summary>a'nın eksenlerinden biri iki gövdeyi ayırıyor mu.</summary>
        private static bool Separated(Car a, Car b)
        {
            var f = a.Heading;
            var r = new Vector2(f.y, -f.x);
            var g = b.Heading;
            var q = new Vector2(g.y, -g.x);
            var d = b.Position - a.Position;
            foreach (var (axis, half) in new[] { (f, a.Kind.length * 0.5f), (r, a.Kind.width * 0.5f) })
            {
                var other = Mathf.Abs(Vector2.Dot(axis, g)) * b.Kind.length * 0.5f + Mathf.Abs(Vector2.Dot(axis, q)) * b.Kind.width * 0.5f;
                if (Mathf.Abs(Vector2.Dot(d, axis)) > half + other)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
