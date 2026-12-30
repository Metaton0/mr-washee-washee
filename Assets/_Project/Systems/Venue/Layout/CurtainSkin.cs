using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>
    /// Kapalı perde modelini (<c>CurtainCloth</c>) kumaş ızgarasına bindirir. Modelde genişlik düzdür, kıvrım yalnızca derinliktedir:
    /// UV'nin eni kanattaki sütunu verir. Kumaş toplanınca kıvrımlar derinleşir, açılınca düzleşir.
    /// </summary>
    public sealed class CurtainSkin
    {
        private const float MinFold = 0.45f;
        private const float MaxFold = 1.6f;

        private readonly struct Bound
        {
            public readonly int Panel;
            public readonly int Column;
            public readonly int Row;
            public readonly float AcrossT;
            public readonly float DownT;
            public readonly float Depth;

            public Bound(int panel, float across, float down, int columns, int rows, float depth)
            {
                Panel = panel;
                var x = Mathf.Clamp01(across) * columns;
                var y = Mathf.Clamp01(down) * rows;
                Column = Mathf.Min((int)x, columns - 1);
                Row = Mathf.Min((int)y, rows - 1);
                AcrossT = x - Column;
                DownT = y - Row;
                Depth = depth;
            }
        }

        private struct Node
        {
            public Vector3 Point;
            public Vector3 Across;
            public Vector3 Down;
            public Vector3 Out;
            public float Width;
            public float Fold;
        }

        private readonly CurtainSim _sim;
        private readonly Vector3[] _restNormals;
        private readonly Vector4[] _restTangents;
        private readonly Bound[] _bounds;
        private readonly Node[][] _nodes = new Node[CurtainSim.Panels][];
        private readonly float _depth;
        private readonly float _restWidth;

        /// <param name="uv">x: dış kenardan iç kenara 0-1.</param>
        /// <param name="depth">Kumaşın ortasının modeldeki z'si.</param>
        public CurtainSkin(CurtainSim sim, Vector3[] vertices, Vector3[] normals, Vector4[] tangents, Vector2[] uv, float depth)
        {
            _sim = sim;
            _restNormals = normals;
            _restTangents = tangents;
            _depth = depth;
            Vertices = (Vector3[])vertices.Clone();
            Normals = (Vector3[])normals.Clone();
            Tangents = (Vector4[])tangents.Clone();
            _bounds = new Bound[vertices.Length];
            var outer = sim.Rest(1, 0, 0);
            var inner = sim.Rest(1, sim.Columns, 0);
            var hem = sim.Rest(1, 0, sim.Rows);
            _restWidth = (outer.x - inner.x) / sim.Columns;
            for (var i = 0; i < vertices.Length; i++)
            {
                var v = vertices[i];
                // Kanatlar ortada üst üste biner; hangi kanat olduğunu x'in işareti değil, UV'nin verdiği yer söyler.
                var expected = Mathf.Lerp(outer.x, inner.x, uv[i].x);
                var panel = Mathf.Abs(v.x - expected) <= Mathf.Abs(v.x + expected) ? 1 : 0;
                _bounds[i] = new Bound(panel, uv[i].x, (outer.y - v.y) / (outer.y - hem.y), sim.Columns, sim.Rows, v.z - depth);
            }

            for (var p = 0; p < CurtainSim.Panels; p++)
            {
                _nodes[p] = new Node[(sim.Columns + 1) * (sim.Rows + 1)];
            }
        }

        /// <summary>Kapalı modelden kumaşı ve bindirmeyi kurar; ölçüler köşelerden okunur.</summary>
        public static CurtainSkin Create(CurtainSettings settings, Vector3[] vertices, Vector3[] normals, Vector4[] tangents, Vector2[] uv,
            out CurtainSim sim)
        {
            var min = vertices[0];
            var max = vertices[0];
            var widest = 0;
            foreach (var v in vertices)
            {
                min = Vector3.Min(min, v);
                max = Vector3.Max(max, v);
            }

            // İç kenar ortayı geçer: |x| işaretini yitirir, bu yüzden kanadın dış yarısındaki eğimden bulunur.
            for (var i = 0; i < uv.Length; i++)
            {
                if (uv[i].x <= 0.5f && uv[i].x > uv[widest].x || uv[widest].x > 0.5f)
                {
                    widest = i;
                }
            }

            var outer = max.x;
            var inner = outer - (outer - Mathf.Abs(vertices[widest].x)) / uv[widest].x;
            sim = new CurtainSim(settings, outer, inner, max.y, min.y);
            return new CurtainSkin(sim, vertices, normals, tangents, uv, (min.z + max.z) * 0.5f);
        }

        /// <summary>Kumaşın ortasının modeldeki z'si.</summary>
        public float Depth => _depth;

        public Vector3[] Vertices { get; }
        public Vector3[] Normals { get; }
        public Vector4[] Tangents { get; }

        /// <summary>Kumaşın son haline göre köşe, normal ve teğetleri yazar.</summary>
        public void Update()
        {
            for (var p = 0; p < CurtainSim.Panels; p++)
            {
                UpdateNodes(p);
            }

            var stride = _sim.Columns + 1;
            for (var i = 0; i < _bounds.Length; i++)
            {
                var b = _bounds[i];
                var nodes = _nodes[b.Panel];
                var k = b.Row * stride + b.Column;
                var w11 = b.AcrossT * b.DownT;
                var w10 = b.AcrossT - w11;
                var w01 = b.DownT - w11;
                var w00 = 1f - b.AcrossT - w01;
                ref readonly var n00 = ref nodes[k];
                ref readonly var n10 = ref nodes[k + 1];
                ref readonly var n01 = ref nodes[k + stride];
                ref readonly var n11 = ref nodes[k + stride + 1];
                var outward = n00.Out * w00 + n10.Out * w10 + n01.Out * w01 + n11.Out * w11;
                var fold = n00.Fold * w00 + n10.Fold * w10 + n01.Fold * w01 + n11.Fold * w11;
                var width = n00.Width * w00 + n10.Width * w10 + n01.Width * w01 + n11.Width * w11;
                var across = n00.Across * w00 + n10.Across * w10 + n01.Across * w01 + n11.Across * w11;
                var down = n00.Down * w00 + n10.Down * w10 + n01.Down * w01 + n11.Down * w11;
                var point = n00.Point * w00 + n10.Point * w10 + n01.Point * w01 + n11.Point * w11 + outward * (b.Depth * fold);
                point.z += _depth;
                Vertices[i] = point;

                // Durgun halde enine yön kanadın dışından içine (sağda -x), aşağı -y, dışarı +z.
                var side = b.Panel == 0 ? -1f : 1f;
                var normal = _restNormals[i];
                Normals[i] = (across * (-side * normal.x / width) - down * normal.y + outward * (normal.z / fold)).normalized;
                var tangent = _restTangents[i];
                var turned = (across * (-side * tangent.x * width) - down * tangent.y + outward * (tangent.z * fold)).normalized;
                Tangents[i] = new Vector4(turned.x, turned.y, turned.z, tangent.w);
            }
        }

        private void UpdateNodes(int panel)
        {
            var side = panel == 0 ? -1f : 1f;
            var nodes = _nodes[panel];
            var stride = _sim.Columns + 1;
            for (var row = 0; row <= _sim.Rows; row++)
            {
                for (var column = 0; column <= _sim.Columns; column++)
                {
                    var left = Mathf.Max(0, column - 1);
                    var right = Mathf.Min(_sim.Columns, column + 1);
                    var above = Mathf.Max(0, row - 1);
                    var below = Mathf.Min(_sim.Rows, row + 1);
                    var across = _sim.Point(panel, right, row) - _sim.Point(panel, left, row);
                    var width = Mathf.Max(0.05f, across.magnitude / ((right - left) * _restWidth));
                    var acrossUnit = across.sqrMagnitude > 1e-10f ? across.normalized : new Vector3(-side, 0f, 0f);
                    var down = _sim.Point(panel, column, below) - _sim.Point(panel, column, above);
                    down -= acrossUnit * Vector3.Dot(down, acrossUnit);
                    var downUnit = down.sqrMagnitude > 1e-10f ? down.normalized : Vector3.down;
                    nodes[row * stride + column] = new Node
                    {
                        Point = _sim.Point(panel, column, row),
                        Across = acrossUnit,
                        Down = downUnit,
                        Out = Vector3.Cross(acrossUnit, downUnit) * side,
                        Width = width,
                        Fold = Mathf.Clamp(1f / Mathf.Sqrt(width), MinFold, MaxFold)
                    };
                }
            }
        }
    }
}
