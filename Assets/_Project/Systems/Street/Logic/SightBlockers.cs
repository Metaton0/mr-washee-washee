using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>Yerdeki eksene paralel dikdörtgen (bina tabanı, sınır).</summary>
    [Serializable]
    public struct StreetRect
    {
        public string name;
        public float x;
        public float z;
        public float sizeX;
        public float sizeZ;
        public float bottom;
        public float top;

        public Vector2 Min => new Vector2(x - sizeX * 0.5f, z - sizeZ * 0.5f);
        public Vector2 Max => new Vector2(x + sizeX * 0.5f, z + sizeZ * 0.5f);

        public bool Contains(Vector2 p, float margin = 0f)
        {
            var min = Min;
            var max = Max;
            return p.x >= min.x - margin && p.x <= max.x + margin && p.y >= min.y - margin && p.y <= max.y + margin;
        }

        /// <summary>Doğru parçası dikdörtgenden geçiyor mu.</summary>
        public bool Cuts(Vector2 a, Vector2 b)
        {
            var d = b - a;
            var enter = 0f;
            var exit = 1f;
            return Clip(-d.x, a.x - Min.x, ref enter, ref exit) && Clip(d.x, Max.x - a.x, ref enter, ref exit) &&
                   Clip(-d.y, a.y - Min.y, ref enter, ref exit) && Clip(d.y, Max.y - a.y, ref enter, ref exit) && enter < exit;
        }

        private static bool Clip(float p, float q, ref float enter, ref float exit)
        {
            if (Mathf.Abs(p) < 1e-6f)
            {
                return q >= 0f;
            }

            var t = q / p;
            if (p < 0f)
            {
                enter = Mathf.Max(enter, t);
            }
            else
            {
                exit = Mathf.Min(exit, t);
            }

            return enter <= exit;
        }
    }

    /// <summary>Binaların arkası görünmez: araçlar yalnızca oyuncunun göremediği yerde doğar ve biter.</summary>
    public sealed class SightBlockers
    {
        private readonly IReadOnlyList<StreetRect> _blockers;

        public SightBlockers(IReadOnlyList<StreetRect> blockers)
        {
            _blockers = blockers;
        }

        /// <summary><paramref name="eye"/> hedefin (daire) hiçbir yerini göremiyor mu.</summary>
        public bool IsHidden(Vector2 eye, Vector2 target, float radius)
        {
            var side = target - eye;
            side = side.sqrMagnitude < 1e-6f ? Vector2.zero : new Vector2(-side.y, side.x).normalized * radius;
            return Blocked(eye, target) && Blocked(eye, target + side) && Blocked(eye, target - side);
        }

        private bool Blocked(Vector2 a, Vector2 b)
        {
            for (var i = 0; i < _blockers.Count; i++)
            {
                if (_blockers[i].Cuts(a, b))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
