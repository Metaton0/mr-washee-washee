using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>Şeridin köşesi: x/z dünya konumu, r dönüş yarıçapı (0 = keskin).</summary>
    [Serializable]
    public struct PathCorner
    {
        public float x;
        public float z;
        public float r;

        public PathCorner(float x, float z, float r = 0f)
        {
            this.x = x;
            this.z = z;
            this.r = r;
        }

        public Vector2 Point => new Vector2(x, z);
    }

    /// <summary>Yerdeki çizgi (x, z), uzunluğa göre gezilir. Köşeler yayla yuvarlanır.</summary>
    public sealed class StreetPath
    {
        private const float ArcStep = 0.35f;

        private readonly Vector2[] _points;
        private readonly float[] _at;

        public StreetPath(IReadOnlyList<Vector2> points)
        {
            if (points == null || points.Count < 2)
            {
                throw new ArgumentException("Yol en az iki nokta ister.", nameof(points));
            }

            var clean = new List<Vector2> { points[0] };
            for (var i = 1; i < points.Count; i++)
            {
                if ((points[i] - clean[clean.Count - 1]).sqrMagnitude > 1e-6f)
                {
                    clean.Add(points[i]);
                }
            }

            if (clean.Count < 2)
            {
                throw new ArgumentException("Yolun uzunluğu yok.", nameof(points));
            }

            _points = clean.ToArray();
            _at = new float[_points.Length];
            for (var i = 1; i < _points.Length; i++)
            {
                _at[i] = _at[i - 1] + Vector2.Distance(_points[i - 1], _points[i]);
            }
        }

        public float Length => _at[_at.Length - 1];

        /// <summary>Köşeleri yarıçaplarıyla yuvarlayıp yol kurar.</summary>
        public static StreetPath FromCorners(IReadOnlyList<PathCorner> corners)
        {
            var points = new List<Vector2>();
            for (var i = 0; i < corners.Count; i++)
            {
                var p = corners[i].Point;
                if (i == 0 || i == corners.Count - 1 || corners[i].r <= 0f)
                {
                    points.Add(p);
                    continue;
                }

                AddArc(points, corners[i - 1].Point, p, corners[i + 1].Point, corners[i].r);
            }

            return new StreetPath(points);
        }

        private static void AddArc(List<Vector2> points, Vector2 from, Vector2 corner, Vector2 to, float radius)
        {
            var a = (from - corner).normalized;
            var b = (to - corner).normalized;
            var half = Mathf.Acos(Mathf.Clamp(Vector2.Dot(a, b), -1f, 1f)) * 0.5f;
            if (half < 0.01f || half > Mathf.PI * 0.5f - 0.01f)
            {
                points.Add(corner);
                return;
            }

            var tangent = radius / Mathf.Tan(half);
            var center = corner + (a + b).normalized * (radius / Mathf.Sin(half));
            var start = corner + a * tangent - center;
            var end = corner + b * tangent - center;
            var sweep = Mathf.PI - half * 2f;
            var turn = start.x * end.y - start.y * end.x > 0f ? sweep : -sweep;
            var steps = Mathf.Max(3, Mathf.CeilToInt(sweep * radius / ArcStep));
            for (var i = 0; i <= steps; i++)
            {
                var t = turn * i / steps;
                var c = Mathf.Cos(t);
                var s = Mathf.Sin(t);
                points.Add(center + new Vector2(start.x * c - start.y * s, start.x * s + start.y * c));
            }
        }

        /// <summary>Uzunluktaki nokta; uçların dışı uzatılır (aracın burnu yoldan taşınca).</summary>
        public Vector2 Point(float s)
        {
            var i = Segment(s);
            return _points[i] + Heading(i) * (s - _at[i]);
        }

        /// <summary>Uzunluktaki yön (birim).</summary>
        public Vector2 Direction(float s) => Heading(Segment(s));

        /// <summary>Çevredeki dönüş yarıçapı (m); düz yolda sonsuz.</summary>
        public float Radius(float s, float window = 1f)
        {
            // Üç noktadan geçen çember
            var p = Point(s);
            var a = Point(Mathf.Clamp(s - window, 0f, Length)) - p;
            var b = Point(Mathf.Clamp(s + window, 0f, Length)) - p;
            var cross = Mathf.Abs(a.x * b.y - a.y * b.x);
            return cross < 0.002f ? float.PositiveInfinity : a.magnitude * b.magnitude * (a - b).magnitude / (2f * cross);
        }

        private int Segment(float s)
        {
            var lo = 0;
            var hi = _points.Length - 2;
            while (lo < hi)
            {
                var mid = (lo + hi + 1) / 2;
                if (_at[mid] <= s)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid - 1;
                }
            }

            return lo;
        }

        private Vector2 Heading(int i) => (_points[i + 1] - _points[i]) / (_at[i + 1] - _at[i]);
    }
}
