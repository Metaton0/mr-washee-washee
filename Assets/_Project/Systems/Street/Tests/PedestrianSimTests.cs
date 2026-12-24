using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Street.Tests
{
    /// <summary>Yayalar (#191): koridorda yürür, sırayla geçer, takılınca kurtulur, aynı rotada dönmez.</summary>
    public sealed class PedestrianSimTests
    {
        private const float Dt = 1f / 30f;

        private static PedestrianSim Sim(StreetLayout layout, PedestrianTuning tuning, int seed) =>
            new PedestrianSim(new WalkGraph(layout.nodes, layout.edges, layout.crossings), tuning, layout.seats, layout.spots, seed);

        [Test]
        public void Everyone_StaysOnWalkableGround()
        {
            var layout = StreetTestData.Layout();
            for (var seed = 0; seed < 3; seed++)
            {
                var sim = StreetTestData.Street(layout, new TrafficTuning(), new PedestrianTuning { count = 10, couples = 2 }, seed);
                for (var t = 0f; t < 300f; t += Dt)
                {
                    sim.Step(Dt, StreetTestData.Nobody, StreetTestData.NoPlayers, Vector2.zero);
                    foreach (var p in sim.Pedestrians.People)
                    {
                        if (p.IsVisible)
                        {
                            Assert.Less(DistanceToNetwork(layout, p.Position), 1.45f, $"tohum {seed}, yaya {p.Id} {p.State} {p.Position} yoldan çıktı");
                        }
                    }
                }
            }
        }

        [Test]
        public void People_DoEverything_OverTime()
        {
            var layout = StreetTestData.Layout();
            var sim = StreetTestData.Street(layout, new TrafficTuning(), new PedestrianTuning { count = 10 }, 4);
            var seen = new HashSet<PedestrianState>();
            var talked = false;
            var crossed = false;
            for (var t = 0f; t < 600f; t += Dt)
            {
                sim.Step(Dt, StreetTestData.Nobody, StreetTestData.NoPlayers, Vector2.zero);
                foreach (var p in sim.Pedestrians.People)
                {
                    seen.Add(p.State);
                    talked |= p.Talking;
                    crossed |= p.OnCrossing;
                }
            }

            foreach (var state in new[] { PedestrianState.Inside, PedestrianState.Walk, PedestrianState.WaitToCross, PedestrianState.Look, PedestrianState.Phone, PedestrianState.Chat, PedestrianState.Sit })
            {
                Assert.IsTrue(seen.Contains(state), state.ToString());
            }

            Assert.IsTrue(talked);
            Assert.IsTrue(crossed);
        }

        [Test]
        public void NextGoals_AreNotRepeated_WithinMemory()
        {
            var layout = StreetTestData.Layout();
            var tuning = new PedestrianTuning { count = 6, couples = 0 };
            var sim = Sim(layout, tuning, 8);
            var goals = new Dictionary<int, List<int>>();
            for (var t = 0f; t < 900f; t += Dt)
            {
                sim.Step(Dt, StreetTestData.Nobody, StreetTestData.NoPlayers, _ => true, Vector2.zero);
                foreach (var p in sim.People)
                {
                    if (!goals.TryGetValue(p.Id, out var list))
                    {
                        goals.Add(p.Id, list = new List<int>());
                    }

                    if (p.IsVisible && (list.Count == 0 || list[list.Count - 1] != p.GoalKey))
                    {
                        list.Add(p.GoalKey);
                    }
                }
            }

            foreach (var list in goals.Values)
            {
                Assert.Greater(list.Count, 6);
                for (var i = 1; i < list.Count; i++)
                {
                    for (var back = 1; back < tuning.memory && back <= i; back++)
                    {
                        Assert.AreNotEqual(list[i], list[i - back], "Yakında gidilen yere hemen dönülmez.");
                    }
                }
            }
        }

        [Test]
        public void SamePlaces_AreReachedByDifferentWays()
        {
            var layout = StreetTestData.Layout();
            var graph = new WalkGraph(layout.nodes, layout.edges, layout.crossings);
            var random = new System.Random(1);
            var ways = new HashSet<string>();
            for (var i = 0; i < 40; i++)
            {
                ways.Add(string.Join(",", graph.FindPath(graph.IndexOf("p2"), graph.IndexOf("p4"), random, 0.5f)));
            }

            Assert.Greater(ways.Count, 1, "Havuzun iki yanından da geçilir.");
        }

        [Test]
        public void Pedestrian_WaitsUntilTheCrossingIsClear()
        {
            var layout = StreetTestData.Layout();
            var sim = Sim(layout, new PedestrianTuning { count = 10, couples = 0 }, 6);
            var waited = false;
            for (var t = 0f; t < 240f; t += Dt)
            {
                sim.Step(Dt, StreetTestData.Nobody, StreetTestData.NoPlayers, _ => false, Vector2.zero);
                foreach (var p in sim.People)
                {
                    waited |= p.State == PedestrianState.WaitToCross;
                    Assert.IsFalse(p.OnCrossing, "Araç gelirken adım atılmaz.");
                }
            }

            Assert.IsTrue(waited);
        }

        [Test]
        public void StuckPedestrian_FindsAnotherWay_OrGoesHome()
        {
            // Tek koridorun ortasına biri dikilir: karşıya geçilemez, yaya yine de donup kalmaz.
            var nodes = new[]
            {
                new WalkNode { id = "a", x = 0f, z = 0f, kind = WalkNode.Hide }, new WalkNode { id = "b", x = 4f, z = 0f },
                new WalkNode { id = "c", x = 16f, z = 0f }, new WalkNode { id = "d", x = 20f, z = 0f, kind = WalkNode.Hide }
            };
            var edges = new[] { new WalkEdge { a = "a", b = "b", half = 0.2f }, new WalkEdge { a = "b", b = "c", half = 0.2f }, new WalkEdge { a = "c", b = "d", half = 0.2f } };
            var tuning = new PedestrianTuning { count = 1, couples = 0, insideSeconds = new Vector2(0.5f, 1f) };
            var sim = new PedestrianSim(new WalkGraph(nodes, edges, new CrossingSpec[0]), tuning, new WalkSeat[0], new WalkSpot[0], 2);
            var wall = new List<RoadPerson> { new RoadPerson(new Vector2(10f, 0f), Vector2.zero, 0.3f) };
            var p = sim.People[0];
            var trips = 0;
            var last = -1;
            var stood = 0f;
            var longest = 0f;
            for (var t = 0f; t < 180f; t += Dt)
            {
                sim.Step(Dt, wall, StreetTestData.NoPlayers, null, Vector2.zero);
                trips += p.Generation != last ? 1 : 0;
                last = p.Generation;
                stood = p.IsVisible && p.Velocity.magnitude < 0.1f ? stood + Dt : 0f;
                longest = Mathf.Max(longest, stood);
                Assert.Greater(Vector2.Distance(p.Position, wall[0].Position), 0.2f, "Duran kişinin içinden geçilmez.");
            }

            Assert.Greater(trips, 3);
            Assert.Less(longest, tuning.stuckSeconds.z + 1f);
        }

        [Test]
        public void TwoPeople_PassEachOther_WithoutMerging()
        {
            var nodes = new[]
            {
                new WalkNode { id = "a", x = 0f, z = 0f, kind = WalkNode.Hide }, new WalkNode { id = "b", x = 3f, z = 0f },
                new WalkNode { id = "c", x = 23f, z = 0f }, new WalkNode { id = "d", x = 26f, z = 0f, kind = WalkNode.Hide }
            };
            var edges = new[] { new WalkEdge { a = "a", b = "b", half = 0.2f }, new WalkEdge { a = "b", b = "c", half = 1f }, new WalkEdge { a = "c", b = "d", half = 0.2f } };
            var tuning = new PedestrianTuning { count = 2, couples = 0, insideSeconds = new Vector2(0.1f, 0.2f) };
            var sim = new PedestrianSim(new WalkGraph(nodes, edges, new CrossingSpec[0]), tuning, new WalkSeat[0], new WalkSpot[0], 3);
            var closest = float.PositiveInfinity;
            for (var t = 0f; t < 120f; t += Dt)
            {
                sim.Step(Dt, StreetTestData.Nobody, StreetTestData.NoPlayers, null, Vector2.zero);
                var a = sim.People[0];
                var b = sim.People[1];
                if (a.IsVisible && b.IsVisible && a.Position.x > 5f && a.Position.x < 21f && b.Position.x > 5f && b.Position.x < 21f)
                {
                    closest = Mathf.Min(closest, Vector2.Distance(a.Position, b.Position));
                }
            }

            Assert.Greater(closest, 0.4f);
            Assert.Less(closest, 3f, "Karşılaşmış olmalılar.");
        }

        [Test]
        public void Alarm_NearbyFlee_FartherOnesStopAndLook()
        {
            var layout = StreetTestData.Layout();
            var tuning = new PedestrianTuning { count = 10, couples = 1 };
            var fled = false;
            var stared = false;
            for (var seed = 0; seed < 6; seed++)
            {
                var sim = Sim(layout, tuning, seed);
                for (var t = 0f; t < 60f; t += Dt)
                {
                    sim.Step(Dt, StreetTestData.Nobody, StreetTestData.NoPlayers, _ => true, Vector2.zero);
                }

                sim.Alarm(new Vector2(0f, -2.5f), true);
                foreach (var p in sim.People)
                {
                    fled |= p.Fleeing;
                    stared |= p.State == PedestrianState.Startled && p.Gaze.HasValue;
                }

                for (var t = 0f; t < 30f; t += Dt)
                {
                    sim.Step(Dt, StreetTestData.Nobody, StreetTestData.NoPlayers, _ => true, Vector2.zero);
                }

                foreach (var p in sim.People)
                {
                    Assert.AreNotEqual(PedestrianState.Startled, p.State, "İrkilme biter.");
                }
            }

            Assert.IsTrue(fled);
            Assert.IsTrue(stared);
        }

        [Test]
        public void Pedestrian_LooksAtANearbyPlayer_ButNotAllTheTime()
        {
            var layout = StreetTestData.Layout();
            var sim = Sim(layout, new PedestrianTuning { count = 10, couples = 0 }, 12);
            var player = new List<Vector2> { new Vector2(-6f, -3.9f) };
            var body = new List<RoadPerson> { new RoadPerson(player[0], Vector2.zero, 0.3f) };
            var looked = 0f;
            var near = 0f;
            for (var t = 0f; t < 400f; t += Dt)
            {
                sim.Step(Dt, body, player, _ => true, Vector2.zero);
                foreach (var p in sim.People)
                {
                    if (p.IsVisible && p.State == PedestrianState.Walk && Vector2.Distance(p.Position, player[0]) < 3f)
                    {
                        near += Dt;
                        looked += p.Gaze.HasValue ? Dt : 0f;
                    }
                }
            }

            Assert.Greater(looked, 0f);
            Assert.Less(looked, near);
        }

        [Test]
        public void Couple_StaysTogether()
        {
            var layout = StreetTestData.Layout();
            var sim = Sim(layout, new PedestrianTuning { count = 4, couples = 1 }, 5);
            var apart = 0f;
            for (var t = 0f; t < 400f; t += Dt)
            {
                sim.Step(Dt, StreetTestData.Nobody, StreetTestData.NoPlayers, _ => true, Vector2.zero);
                var a = sim.People[0];
                var b = sim.People[1];
                if (a.IsVisible && b.IsVisible)
                {
                    apart = Mathf.Max(apart, Vector2.Distance(a.Position, b.Position));
                }
            }

            Assert.Less(apart, 2.6f);
        }

        private static float DistanceToNetwork(StreetLayout layout, Vector2 p)
        {
            var at = new Dictionary<string, Vector2>();
            foreach (var n in layout.nodes)
            {
                at[n.id] = n.Point;
            }

            var best = float.PositiveInfinity;
            foreach (var e in layout.edges)
            {
                var a = at[e.a];
                var ab = at[e.b] - a;
                var t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t) - e.half);
            }

            foreach (var s in layout.spots)
            {
                best = Mathf.Min(best, Vector2.Distance(p, s.Point));
            }

            foreach (var s in layout.seats)
            {
                best = Mathf.Min(best, Vector2.Distance(p, s.Point));
            }

            return best;
        }
    }
}
