using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>Bir şeridin verisi (yerleşim dosyasından).</summary>
    [Serializable]
    public sealed class LaneSpec
    {
        public string id = string.Empty;
        public PathCorner[] corners = new PathCorner[0];
        public string[] next = new string[0];

        /// <summary>Doluysa şeridin sonu bu trafik ışığı grubunun durma çizgisidir.</summary>
        public string signal = string.Empty;

        /// <summary>Bu şeride girmeden yol verilecek şeritler (sola dönüşte karşıdan gelen).</summary>
        public string[] yields = new string[0];

        /// <summary>Kavşakta seçilme ağırlığı.</summary>
        public float weight = 1f;

        /// <summary>Dar dönüş ya da dar sokak: büyük araç girmez.</summary>
        public bool narrow;
    }

    /// <summary>Yaya geçidi: yerdeki dikdörtgen.</summary>
    [Serializable]
    public sealed class CrossingSpec
    {
        public string id = string.Empty;
        public float x0;
        public float x1;
        public float z0;
        public float z1;

        public bool Contains(Vector2 p, float margin = 0f) =>
            p.x >= x0 - margin && p.x <= x1 + margin && p.y >= z0 - margin && p.y <= z1 + margin;
    }

    /// <summary>Şeridin üstündeki yaya geçidi: geçidin başladığı ve bittiği uzunluk.</summary>
    public readonly struct LaneCrossing
    {
        public readonly int Crossing;
        public readonly float Enter;
        public readonly float Exit;

        public LaneCrossing(int crossing, float enter, float exit)
        {
            Crossing = crossing;
            Enter = enter;
            Exit = exit;
        }
    }

    /// <summary>Kurulmuş şerit.</summary>
    public sealed class Lane
    {
        public int Index;
        public LaneSpec Spec;
        public StreetPath Path;
        public int[] Next = new int[0];
        public int[] Yields = new int[0];

        /// <summary>Bu şeritle yolu kesişen, başka yerden gelen şeritler.</summary>
        public int[] Conflicts = new int[0];

        public LaneCrossing[] Crossings = new LaneCrossing[0];

        /// <summary>Tek devamı varsa o şerit.</summary>
        public Lane Following;

        public bool IsEntry;
        public bool IsConnector;

        public float Length => Path.Length;
        public bool IsExit => Next.Length == 0;
    }

    /// <summary>Şerit ağı: bağlantılar, kesişmeler ve yaya geçitleri veriden hesaplanır.</summary>
    public sealed class LaneNetwork
    {
        private const float ConflictDistance = 1.9f;
        private const float Step = 0.5f;

        private readonly Dictionary<string, int> _byId = new Dictionary<string, int>();

        public LaneNetwork(IReadOnlyList<LaneSpec> lanes, IReadOnlyList<CrossingSpec> crossings)
        {
            Lanes = new Lane[lanes.Count];
            for (var i = 0; i < lanes.Count; i++)
            {
                if (_byId.ContainsKey(lanes[i].id))
                {
                    throw new ArgumentException("Aynı şerit iki kez: " + lanes[i].id);
                }

                _byId.Add(lanes[i].id, i);
                Lanes[i] = new Lane { Index = i, Spec = lanes[i], Path = StreetPath.FromCorners(lanes[i].corners), IsEntry = true };
            }

            Crossings = crossings;
            foreach (var lane in Lanes)
            {
                lane.Next = Resolve(lane.Spec.next);
                lane.Yields = Resolve(lane.Spec.yields);
                lane.Following = lane.Next.Length == 1 ? Lanes[lane.Next[0]] : null;
                lane.Crossings = FindCrossings(lane.Path);
                foreach (var next in lane.Next)
                {
                    Lanes[next].IsEntry = false;
                    Lanes[next].IsConnector |= !string.IsNullOrEmpty(lane.Spec.signal);
                }
            }

            foreach (var lane in Lanes)
            {
                if (lane.IsConnector)
                {
                    lane.Conflicts = FindConflicts(lane);
                }
            }
        }

        public Lane[] Lanes { get; }

        public IReadOnlyList<CrossingSpec> Crossings { get; }

        public int IndexOf(string id) => _byId.TryGetValue(id, out var i) ? i : throw new ArgumentException("Şerit yok: " + id);

        private int[] Resolve(string[] ids)
        {
            var result = new int[ids != null ? ids.Length : 0];
            for (var i = 0; i < result.Length; i++)
            {
                result[i] = IndexOf(ids[i]);
            }

            return result;
        }

        private LaneCrossing[] FindCrossings(StreetPath path)
        {
            var found = new List<LaneCrossing>();
            for (var c = 0; c < Crossings.Count; c++)
            {
                var enter = -1f;
                var exit = -1f;
                for (var s = 0f; s <= path.Length; s += 0.1f)
                {
                    if (Crossings[c].Contains(path.Point(s)))
                    {
                        enter = enter < 0f ? s : enter;
                        exit = s;
                    }
                }

                if (enter >= 0f)
                {
                    found.Add(new LaneCrossing(c, enter, exit));
                }
            }

            found.Sort((a, b) => a.Enter.CompareTo(b.Enter));
            return found.ToArray();
        }

        private int[] FindConflicts(Lane lane)
        {
            var found = new List<int>();
            foreach (var other in Lanes)
            {
                var sameStart = (other.Path.Point(0f) - lane.Path.Point(0f)).sqrMagnitude < 0.01f;
                if (other != lane && other.IsConnector && !sameStart && Touches(lane.Path, other.Path))
                {
                    found.Add(other.Index);
                }
            }

            return found.ToArray();
        }

        private static bool Touches(StreetPath a, StreetPath b)
        {
            for (var s = 0f; s <= a.Length; s += Step)
            {
                var p = a.Point(s);
                for (var t = 0f; t <= b.Length; t += Step)
                {
                    if ((b.Point(t) - p).sqrMagnitude < ConflictDistance * ConflictDistance)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
