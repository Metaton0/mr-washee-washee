using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>Kaldırım noktası. <c>kind = "hide"</c>: kapının ardı, dışarıdan görünmez.</summary>
    [Serializable]
    public struct WalkNode
    {
        public string id;
        public float x;
        public float y;
        public float z;
        public string kind;

        public const string Hide = "hide";

        public Vector2 Point => new Vector2(x, z);
        public bool IsHidden => kind == Hide;
    }

    /// <summary>İki nokta arasındaki yürüme koridoru.</summary>
    [Serializable]
    public struct WalkEdge
    {
        public string a;
        public string b;

        /// <summary>Koridorun yarı genişliği (m).</summary>
        public float half;

        /// <summary>Doluysa bu yaya geçidinin üstünden geçer.</summary>
        public string crossing;
    }

    /// <summary>Oturma yeri; yaya <see cref="node"/>'dan yaklaşır.</summary>
    [Serializable]
    public struct WalkSeat
    {
        public string id;
        public float x;
        public float y;
        public float z;
        public float yaw;
        public string node;

        public Vector2 Point => new Vector2(x, z);
    }

    /// <summary>Durulan yer: vitrine bakma (look), telefon (phone), sohbet (chat).</summary>
    [Serializable]
    public struct WalkSpot
    {
        public string node;
        public float x;
        public float z;
        public float yaw;
        public string kind;

        public const string Look = "look";
        public const string Phone = "phone";
        public const string Chat = "chat";

        public Vector2 Point => new Vector2(x, z);
    }

    /// <summary>Kaldırım ağı ve üstünde yol bulma.</summary>
    public sealed class WalkGraph
    {
        public readonly struct Link
        {
            public readonly int To;
            public readonly float Half;
            public readonly int Crossing;
            public readonly float Length;

            public Link(int to, float half, int crossing, float length)
            {
                To = to;
                Half = half;
                Crossing = crossing;
                Length = length;
            }
        }

        private const float CrossingCost = 5f;

        private readonly Dictionary<string, int> _byId = new Dictionary<string, int>();
        private readonly List<Link>[] _links;

        public WalkGraph(IReadOnlyList<WalkNode> nodes, IReadOnlyList<WalkEdge> edges, IReadOnlyList<CrossingSpec> crossings)
        {
            Nodes = nodes;
            _links = new List<Link>[nodes.Count];
            for (var i = 0; i < nodes.Count; i++)
            {
                _byId.Add(nodes[i].id, i);
                _links[i] = new List<Link>();
            }

            foreach (var edge in edges)
            {
                var a = IndexOf(edge.a);
                var b = IndexOf(edge.b);
                var crossing = CrossingIndex(crossings, edge.crossing);
                var length = Vector2.Distance(nodes[a].Point, nodes[b].Point);
                _links[a].Add(new Link(b, edge.half, crossing, length));
                _links[b].Add(new Link(a, edge.half, crossing, length));
            }
        }

        public IReadOnlyList<WalkNode> Nodes { get; }

        public int IndexOf(string id) => _byId.TryGetValue(id ?? string.Empty, out var i) ? i : throw new ArgumentException("Yürüme noktası yok: " + id);

        public IReadOnlyList<Link> LinksOf(int node) => _links[node];

        public Link LinkBetween(int from, int to)
        {
            foreach (var link in _links[from])
            {
                if (link.To == to)
                {
                    return link;
                }
            }

            throw new ArgumentException($"{Nodes[from].id} ile {Nodes[to].id} bağlı değil.");
        }

        public int Nearest(Vector2 p)
        {
            var best = -1;
            var distance = float.PositiveInfinity;
            for (var i = 0; i < Nodes.Count; i++)
            {
                var d = (Nodes[i].Point - p).sqrMagnitude;
                if (d < distance && !Nodes[i].IsHidden)
                {
                    distance = d;
                    best = i;
                }
            }

            return best;
        }

        /// <summary>
        /// En ucuz yol (ilk eleman <paramref name="from"/>); yoksa boş. <paramref name="taste"/> 0'dan büyükse uzunluklar biraz
        /// oynar: aynı iki nokta arasında hep aynı yol seçilmez.
        /// </summary>
        public List<int> FindPath(int from, int to, System.Random random = null, float taste = 0f)
        {
            var cost = new float[Nodes.Count];
            var previous = new int[Nodes.Count];
            var done = new bool[Nodes.Count];
            for (var i = 0; i < cost.Length; i++)
            {
                cost[i] = float.PositiveInfinity;
                previous[i] = -1;
            }

            cost[from] = 0f;
            while (true)
            {
                var node = -1;
                for (var i = 0; i < cost.Length; i++)
                {
                    if (!done[i] && !float.IsInfinity(cost[i]) && (node < 0 || cost[i] < cost[node]))
                    {
                        node = i;
                    }
                }

                if (node < 0 || node == to)
                {
                    break;
                }

                done[node] = true;
                if (Nodes[node].IsHidden && node != from)
                {
                    continue; // Dükkanın içinden geçilmez.
                }

                foreach (var link in _links[node])
                {
                    var noise = random != null ? 1f + (float)random.NextDouble() * taste : 1f;
                    var next = cost[node] + (link.Length + (link.Crossing >= 0 ? CrossingCost : 0f)) * noise;
                    if (next < cost[link.To])
                    {
                        cost[link.To] = next;
                        previous[link.To] = node;
                    }
                }
            }

            var path = new List<int>();
            if (float.IsInfinity(cost[to]))
            {
                return path;
            }

            for (var i = to; i >= 0; i = previous[i])
            {
                path.Insert(0, i);
            }

            return path;
        }

        private static int CrossingIndex(IReadOnlyList<CrossingSpec> crossings, string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return -1;
            }

            for (var i = 0; i < crossings.Count; i++)
            {
                if (crossings[i].id == id)
                {
                    return i;
                }
            }

            throw new ArgumentException("Yaya geçidi yok: " + id);
        }
    }
}
