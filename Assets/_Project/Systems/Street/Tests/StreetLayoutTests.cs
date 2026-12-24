using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MrWashee.Street.Tests
{
    /// <summary>Yerleşim dosyası (#191): yollar engelsiz, oyuncu sınırdan çıkamaz, NPC noktaları boş, altta hep zemin var.</summary>
    public sealed class StreetLayoutTests
    {
        private const float Cell = 0.25f;

        /// <summary>Kapı önünden yürüyerek ulaşılan her yer (0,25 m ızgara, oyuncu yarıçapı 0,3).</summary>
        private static HashSet<Vector2Int> Reachable(StreetLayout layout, float radius)
        {
            var seen = new HashSet<Vector2Int>();
            var open = new Queue<Vector2Int>();
            open.Enqueue(new Vector2Int(0, Mathf.RoundToInt(-2f / Cell)));
            while (open.Count > 0)
            {
                var c = open.Dequeue();
                var p = new Vector2(c.x * Cell, c.y * Cell);
                if (Mathf.Abs(p.x) > 60f || Mathf.Abs(p.y) > 60f)
                {
                    Assert.Fail("Oyuncu mahalleden çıkabiliyor: " + p);
                }

                if (p.y > -0.2f && Mathf.Abs(p.x) < 6.5f)
                {
                    continue; // Dükkanın içi bu testin konusu değil.
                }

                if (seen.Contains(c) || IsWall(layout, p, radius))
                {
                    continue;
                }

                seen.Add(c);
                open.Enqueue(c + Vector2Int.up);
                open.Enqueue(c + Vector2Int.down);
                open.Enqueue(c + Vector2Int.left);
                open.Enqueue(c + Vector2Int.right);
            }

            return seen;
        }

        private static bool IsWall(StreetLayout layout, Vector2 p, float radius)
        {
            foreach (var wall in layout.walls)
            {
                if (wall.Contains(p, radius))
                {
                    return true;
                }
            }

            return false;
        }

        internal static IEnumerable<Vector2> PlayerSpots(StreetLayout layout)
        {
            foreach (var c in Reachable(layout, 0.3f))
            {
                if (c.x % 4 == 0 && c.y % 4 == 0)
                {
                    yield return new Vector2(c.x * Cell, c.y * Cell);
                }
            }
        }

        private static bool InSolid(StreetPiece piece, Vector2 p, float radius)
        {
            if (piece.solidW <= 0f)
            {
                return false;
            }

            var yaw = piece.yaw * Mathf.Deg2Rad;
            var forward = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
            var right = new Vector2(forward.y, -forward.x);
            var d = p - new Vector2(piece.x, piece.z);
            return Mathf.Abs(Vector2.Dot(d, right)) < piece.solidW * piece.scaleX * 0.5f + radius && Mathf.Abs(Vector2.Dot(d, forward)) < piece.solidD * 0.5f + radius;
        }

        [Test]
        public void Player_CannotLeave_AndCanReachBothSidewalksAndThePark()
        {
            var layout = StreetTestData.Layout();
            var reach = Reachable(layout, 0.05f); // İnce boşluklar da kapalı olmalı.
            Assert.IsTrue(Has(reach, 21f, -3f), "yakın kaldırım doğu");
            Assert.IsTrue(Has(reach, -21f, -3f), "yakın kaldırım batı");
            Assert.IsTrue(Has(reach, 0f, -15f), "karşı kaldırım");
            Assert.IsTrue(Has(reach, -19.5f, -20f), "park");
            Assert.IsTrue(Has(reach, 15.5f, -20f), "yan sokak");
            Assert.IsTrue(Has(reach, -13f, 3f), "ara sokak");
        }

        private static bool Has(HashSet<Vector2Int> reach, float x, float z) => reach.Contains(new Vector2Int(Mathf.RoundToInt(x / Cell), Mathf.RoundToInt(z / Cell)));

        [Test]
        public void Ground_ReachesFiveMetresBeyondEveryPlaceThePlayerCanStand()
        {
            var layout = StreetTestData.Layout();
            foreach (var p in PlayerSpots(layout))
            {
                foreach (var d in new[] { Vector2.zero, Vector2.left * 5f, Vector2.right * 5f, Vector2.down * 5f })
                {
                    var q = p + d;
                    if (q.y > -0.2f && Mathf.Abs(q.x) < 12f)
                    {
                        continue; // Dükkanın ve komşusunun kendi zemini.
                    }

                    var found = false;
                    foreach (var floor in layout.floors)
                    {
                        found |= floor.Contains(q, 0.01f);
                    }

                    Assert.IsTrue(found, "Zemin yok: " + q);
                }
            }
        }

        [Test]
        public void NpcPoints_AreFree()
        {
            var layout = StreetTestData.Layout();
            // Müşteri/çete girişi, kurye, kaçış noktaları (Customers, Gang, Orders).
            foreach (var p in new[] { new Vector2(0f, -3f), new Vector2(-1.5f, -3f), new Vector2(1.5f, -3f), new Vector2(8f, -4f), new Vector2(-8.5f, -4.5f), new Vector2(8.5f, -4.5f), new Vector2(0f, -1f) })
            {
                Assert.IsFalse(IsWall(layout, p, 0.4f), p.ToString());
                foreach (var piece in layout.pieces)
                {
                    Assert.IsFalse(InSolid(piece, p, 0.4f), piece.model + " " + p);
                }
            }

            // Kuryenin düz yolu
            for (var t = 0f; t <= 1f; t += 0.02f)
            {
                var p = Vector2.Lerp(new Vector2(8f, -4f), new Vector2(0f, -1f), t);
                foreach (var piece in layout.pieces)
                {
                    Assert.IsFalse(InSolid(piece, p, 0.35f), piece.model + " " + p);
                }
            }
        }

        [Test]
        public void WalkingRoutes_DoNotGoThroughFurniture()
        {
            var layout = StreetTestData.Layout();
            var graph = new WalkGraph(layout.nodes, layout.edges, layout.crossings);
            foreach (var edge in layout.edges)
            {
                var a = graph.Nodes[graph.IndexOf(edge.a)].Point;
                var b = graph.Nodes[graph.IndexOf(edge.b)].Point;
                var right = new Vector2((b - a).normalized.y, -(b - a).normalized.x);
                for (var t = 0f; t <= 1f; t += 0.02f)
                {
                    foreach (var side in new[] { -edge.half, 0f, edge.half })
                    {
                        var p = Vector2.Lerp(a, b, t) + right * side;
                        foreach (var piece in layout.pieces)
                        {
                            Assert.IsFalse(InSolid(piece, p, 0.12f), $"{edge.a}-{edge.b}: {piece.model} ({piece.x}, {piece.z})");
                        }
                    }
                }
            }
        }

        [Test]
        public void Lanes_StayClearOfSidewalksAndParkedCars()
        {
            var layout = StreetTestData.Layout();
            var network = new LaneNetwork(layout.lanes, layout.crossings);
            foreach (var lane in network.Lanes)
            {
                for (var s = 0f; s < lane.Length; s += 0.5f)
                {
                    var p = lane.Path.Point(s);
                    foreach (var piece in layout.pieces)
                    {
                        Assert.IsFalse(InSolid(piece, p, 1.05f), lane.Spec.id + ": " + piece.model + p);
                    }

                    foreach (var parked in layout.parked)
                    {
                        Assert.IsTrue(Mathf.Abs(p.y - parked.z) > 1.9f || Mathf.Abs(p.x - parked.x) > 3.4f, lane.Spec.id + ": park eden " + parked.vehicle);
                    }
                }
            }
        }

        [Test]
        public void Network_HasOneExitForEveryEntry_AndDoorsAreReachable()
        {
            var layout = StreetTestData.Layout();
            var network = new LaneNetwork(layout.lanes, layout.crossings);
            var entries = 0;
            var exits = 0;
            foreach (var lane in network.Lanes)
            {
                entries += lane.IsEntry ? 1 : 0;
                exits += lane.IsExit ? 1 : 0;
            }

            Assert.AreEqual(3, entries);
            Assert.AreEqual(3, exits);
            var graph = new WalkGraph(layout.nodes, layout.edges, layout.crossings);
            for (var i = 0; i < graph.Nodes.Count; i++)
            {
                Assert.IsNotEmpty(graph.FindPath(graph.IndexOf("n5"), i), graph.Nodes[i].id);
            }
        }

        [TestCase(0f, -2.6f, 0f, TestName = "Kaldirim")]
        [TestCase(0f, -8f, -0.12f, TestName = "YayaGecidi")]
        [TestCase(0f, -15f, 0.012f, TestName = "KarsiKaldirim")]
        [TestCase(-19.6f, -17.4f, 0.15f, TestName = "ParkBasamagi")]
        [TestCase(-19.6f, -23f, 0.3f, TestName = "Park")]
        [TestCase(500f, 500f, 7f, TestName = "ZeminYoksaVerilen")]
        public void Ground_IsTheTopOfTheFloorUnderTheFoot(float x, float z, float expected) =>
            Assert.AreEqual(expected, StreetGround.HeightAt(StreetTestData.Layout().floors, x, z, 7f), 0.001f);
    }
}
