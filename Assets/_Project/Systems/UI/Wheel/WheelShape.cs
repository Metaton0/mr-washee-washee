using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>
    /// Çarkın parçalarını kuran şekil: bir kesiti (yarıçap, bakana doğru yükseklik) yay boyunca döndürür. Çark oyuncuya -Z
    /// yönünden bakılır. Yalnızca sayı üretir; örgüyü <see cref="ChoiceWheelView"/> yapar.
    /// </summary>
    public sealed class WheelShape
    {
        public List<Vector3> Vertices { get; } = new List<Vector3>();

        public List<Vector3> Normals { get; } = new List<Vector3>();

        /// <summary>Malzeme sırasına göre üçgenler.</summary>
        public List<List<int>> Triangles { get; } = new List<List<int>>();

        /// <param name="profile">Kapalı kesit: x = yarıçap, y = yükseklik (m); sıranın yönü fark etmez.</param>
        public WheelShape Sweep(Vector2[] profile, float from, float to, int segments, int material)
        {
            while (Triangles.Count <= material)
            {
                Triangles.Add(new List<int>());
            }

            var triangles = Triangles[material];
            var area = 0f;
            for (var p = 0; p < profile.Length; p++)
            {
                var a = profile[p];
                var b = profile[(p + 1) % profile.Length];
                area += (a.x * b.y) - (b.x * a.y);
            }

            var side = area >= 0f ? 1f : -1f;
            for (var s = 0; s < segments; s++)
            {
                var a0 = from + ((to - from) * s / segments);
                var a1 = from + ((to - from) * (s + 1) / segments);
                for (var p = 0; p < profile.Length; p++)
                {
                    var a = profile[p];
                    var b = profile[(p + 1) % profile.Length];
                    var nr = (b.y - a.y) * side;
                    var nz = (a.x - b.x) * side;
                    var length = (float)Math.Sqrt((nr * nr) + (nz * nz));
                    if (length <= 0f)
                    {
                        continue;
                    }

                    nr /= length;
                    nz /= length;
                    Quad(triangles, Point(a, a0), Point(b, a0), Point(b, a1), Point(a, a1), Point(new Vector2(nr, nz), a0), Point(new Vector2(nr, nz), a1));
                }
            }

            if (Math.Abs(to - from) < 359.9f)
            {
                Cap(triangles, profile, from, -1f);
                Cap(triangles, profile, to, 1f);
            }

            return this;
        }

        private static Vector3 Point(Vector2 p, float degrees)
        {
            var a = degrees * (float)Math.PI / 180f;
            return new Vector3(p.x * (float)Math.Cos(a), p.x * (float)Math.Sin(a), -p.y);
        }

        private void Quad(List<int> triangles, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 first, Vector3 last)
        {
            var i = Vertices.Count;
            Vertices.AddRange(new[] { a, b, c, d });
            Normals.AddRange(new[] { first, first, last, last });
            Triangle(triangles, i, i + 1, i + 2, first);
            Triangle(triangles, i, i + 2, i + 3, first);
        }

        private void Cap(List<int> triangles, Vector2[] profile, float degrees, float direction)
        {
            var a = degrees * (float)Math.PI / 180f;
            var normal = new Vector3(-(float)Math.Sin(a) * direction, (float)Math.Cos(a) * direction, 0f);
            var i = Vertices.Count;
            foreach (var p in profile)
            {
                Vertices.Add(Point(p, degrees));
                Normals.Add(normal);
            }

            for (var p = 1; p + 1 < profile.Length; p++)
            {
                Triangle(triangles, i, i + p, i + p + 1, normal);
            }
        }

        /// <summary>Üçgeni normalin baktığı yönden görünecek sırayla ekler (Unity: saat yönü ön yüz).</summary>
        private void Triangle(List<int> triangles, int a, int b, int c, Vector3 normal)
        {
            var u = Vertices[b] - Vertices[a];
            var v = Vertices[c] - Vertices[a];
            var facing = (((u.y * v.z) - (u.z * v.y)) * normal.x) + (((u.z * v.x) - (u.x * v.z)) * normal.y) + (((u.x * v.y) - (u.y * v.x)) * normal.z);
            triangles.Add(a);
            triangles.Add(facing >= 0f ? b : c);
            triangles.Add(facing >= 0f ? c : b);
        }
    }
}
