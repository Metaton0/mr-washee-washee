using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>Kumaşın ayarları (<see cref="CurtainConfig"/> içinde düzenlenir).</summary>
    [Serializable]
    public sealed class CurtainSettings
    {
        [Min(2)] [Tooltip("Bir kanattaki sütun aralığı sayısı.")] public int Columns = 8;
        [Min(2)] [Tooltip("Bir kanattaki satır aralığı sayısı.")] public int Rows = 14;
        [Min(1)] [Tooltip("Adım başına gergi çözüm turu.")] public int Iterations = 6;
        [Min(10f)] [Tooltip("Saniyedeki kumaş adımı.")] public float StepsPerSecond = 60f;
        [Range(0f, 1f)] [Tooltip("Bir saniye sonra kalan hız payı; küçükse kumaş ağır, sallanması kısa.")] public float VelocityKept = 0.2f;
        [Min(1f)] [Tooltip("Kumaşın enine açılabildiği oran (kıvrımlar düzleşir).")] public float MaxStretch = 1.15f;
        [Range(0.01f, 1f)] [Tooltip("Kumaşın enine toplanabildiği oran (kıvrımlar sıkışır).")] public float MinWidth = 0.08f;
        [Min(0f)] [Tooltip("Gövdenin çevresinde bırakılan boşluk (m).")] public float Padding = 0.05f;
        [Min(0.02f)] [Tooltip("Gövdenin önden arkaya yarı kalınlığı (m); kumaşa tam burası değer.")] public float ContactDepth = 0.18f;
        [Min(0.01f)] [Tooltip("Değen gövde kumaşı bu kadar öne iter, sonra kanatlar tam yana kaymış olur (m).")] public float SlipDistance = 0.12f;
        [Range(0f, 1f)] [Tooltip("Geçen gövdenin kumaşı kendi yönünde sürükleme payı.")] public float Drag = 0.65f;
        [Min(0f)] [Tooltip("Koşan biri kumaşa en çok bu hızı verir (m/sn).")] public float MaxDragSpeed = 2.2f;
        [Min(0.05f)] [Tooltip("Kumaş geçiş yönünde en çok bu kadar sürüklenir (m).")] public float MaxSwing = 0.45f;
        [Min(0.05f)] [Tooltip("Tek bir gövde için en büyük yarıçap (m).")] public float MaxBodyRadius = 0.45f;
        [Min(0f)] [Tooltip("Bundan yavaşsa (m/sn) kumaş durur ve hesap kapanır.")] public float SleepSpeed = 0.02f;
    }

    /// <summary>Perdenin uzayında dik duran bir gövde (oyuncu, müşteri, atılan eşya).</summary>
    public struct CurtainBody
    {
        public Vector3 Center;
        public float Radius;
        public float HalfHeight;
        public Vector3 Velocity;
    }

    /// <summary>
    /// İki kanatlı perdenin kumaşı: Verlet noktaları ve uzaklık kısıtları (Jakobsen, "Advanced Character Physics"). Kanatlar
    /// üstten borudaki halkalara bağlıdır. Geçen gövde kumaşı yana iter; kanat hiçbir zaman gövdenin öbür yanına takılmaz, bu
    /// yüzden aynı anda birkaç kişi geçebilir. x geçidin eni, y yukarı, z geçiş yönü; z = 0 perdenin durduğu yer.
    /// </summary>
    public sealed class CurtainSim
    {
        /// <summary>Kanat: 0 sol (-x), 1 sağ (+x).</summary>
        public const int Panels = 2;

        private const float FloorGap = 0.01f;
        private const int MaxStepsPerTick = 4;

        private readonly CurtainSettings _settings;
        private readonly float _outer;
        private readonly float _inner;
        private readonly float _top;
        private readonly float _cellWidth;
        private readonly float _cellHeight;
        private readonly int _stride;
        private readonly Vector3[][] _points = new Vector3[Panels][];
        private readonly Vector3[][] _previous = new Vector3[Panels][];
        private readonly List<CurtainBody> _moving = new();
        private float _time;
        private int _calmSteps;

        /// <param name="outer">Kanadın dış kenarının ortaya uzaklığı (m).</param>
        /// <param name="inner">İç kenarın ortaya uzaklığı; eksi ise kanatlar ortada üst üste biner.</param>
        public CurtainSim(CurtainSettings settings, float outer, float inner, float top, float bottom)
        {
            if (outer <= inner || top <= bottom)
            {
                throw new ArgumentException("Perde ölçüsü ters");
            }

            _settings = settings;
            _outer = outer;
            _inner = inner;
            _top = top;
            _stride = settings.Columns + 1;
            _cellWidth = (outer - inner) / settings.Columns;
            _cellHeight = (top - bottom) / settings.Rows;
            for (var p = 0; p < Panels; p++)
            {
                _points[p] = new Vector3[_stride * (settings.Rows + 1)];
                _previous[p] = new Vector3[_points[p].Length];
            }

            Reset();
        }

        public int Columns => _settings.Columns;
        public int Rows => _settings.Rows;

        /// <summary>Kumaş duruyor ve yakınında kimse yok; adım atılmaz.</summary>
        public bool Asleep { get; private set; }

        /// <param name="column">0 dış kenar, <see cref="Columns"/> iç kenar.</param>
        /// <param name="row">0 boru, <see cref="Rows"/> etek.</param>
        public Vector3 Point(int panel, int column, int row) => _points[panel][row * _stride + column];

        /// <summary>Perdeyi kapalı ve hareketsiz haline getirir.</summary>
        public void Reset()
        {
            for (var p = 0; p < Panels; p++)
            {
                for (var i = 0; i < _points[p].Length; i++)
                {
                    _points[p][i] = _previous[p][i] = Rest(p, i % _stride, i / _stride);
                }
            }

            _time = 0f;
            Asleep = true;
        }

        public Vector3 Rest(int panel, int column, int row) =>
            new(Side(panel) * (_outer - _cellWidth * column), _top - _cellHeight * row, 0f);

        /// <summary>Geçen süre kadar sabit adım atar. Dönen: kumaş kıpırdadı mı.</summary>
        public bool Tick(float dt, IReadOnlyList<CurtainBody> bodies)
        {
            if (Asleep && bodies.Count == 0)
            {
                return false;
            }

            Asleep = false;
            var step = 1f / _settings.StepsPerSecond;
            _time = Mathf.Min(_time + Mathf.Max(0f, dt), step * MaxStepsPerTick);
            var moved = false;
            while (_time >= step)
            {
                _time -= step;
                Step(step, _time, bodies);
                moved = true;
            }

            return moved;
        }

        /// <summary>Gövde kumaşı aralayacak ya da sallanan kumaşa değecek kadar yakın mı.</summary>
        public bool Touches(Vector3 center, float radius)
        {
            radius = Mathf.Min(radius, _settings.MaxBodyRadius) + _settings.Padding;
            return Mathf.Abs(center.x) < _outer + radius && Mathf.Abs(center.z) < radius + _settings.MaxSwing;
        }

        private static float Side(int panel) => panel == 0 ? -1f : 1f;

        private void Step(float dt, float remaining, IReadOnlyList<CurtainBody> bodies)
        {
            // Kare uzunsa gövde ara adımlarda yol üstündedir; yoksa koşan biri kumaşın içinden atlar.
            _moving.Clear();
            for (var b = 0; b < bodies.Count; b++)
            {
                var body = bodies[b];
                body.Center -= body.Velocity * remaining;
                _moving.Add(body);
            }

            var kept = Mathf.Pow(_settings.VelocityKept, dt);
            var fall = new Vector3(0f, -9.81f * dt * dt, 0f);
            var fastest = 0f;
            for (var p = 0; p < Panels; p++)
            {
                var points = _points[p];
                var previous = _previous[p];
                for (var i = _stride; i < points.Length; i++)
                {
                    var now = points[i];
                    points[i] = now + (now - previous[i]) * kept + fall;
                    previous[i] = now;
                }

                for (var b = 0; b < _moving.Count; b++)
                {
                    DragAlong(p, _moving[b], dt);
                }

                for (var n = 0; n < _settings.Iterations; n++)
                {
                    Constrain(points);
                    for (var b = 0; b < _moving.Count; b++)
                    {
                        PushAside(p, _moving[b]);
                    }

                    KeepInDoorway(p);
                }

                for (var i = _stride; i < points.Length; i++)
                {
                    fastest = Mathf.Max(fastest, (points[i] - previous[i]).sqrMagnitude);
                }
            }

            _calmSteps = bodies.Count == 0 && Mathf.Sqrt(fastest) < _settings.SleepSpeed * dt ? _calmSteps + 1 : 0;
            if (_calmSteps > 10)
            {
                _calmSteps = 0;
                Asleep = true;
            }
        }

        private void Constrain(Vector3[] points)
        {
            for (var i = 0; i < points.Length; i++)
            {
                if (i % _stride > 0 && i >= _stride)
                {
                    // Enine kumaş kıvrımlıdır: toplanıp açılabilir, yalnızca sınırı aşınca çeker.
                    Hold(points, i - 1, i, _cellWidth * _settings.MinWidth, _cellWidth * _settings.MaxStretch, 0.5f);
                }

                if (i >= _stride)
                {
                    Hold(points, i - _stride, i, _cellHeight, _cellHeight, i < _stride * 2 ? 1f : 0.5f);
                    // Az turda ağırlık kumaşı uzatmasın: her nokta kendi halkasına en çok ip boyu uzaklaşır.
                    Hold(points, i % _stride, i, 0f, _cellHeight * (i / _stride), 1f);
                }
            }
        }

        private static void Hold(Vector3[] points, int a, int b, float min, float max, float share)
        {
            var delta = points[b] - points[a];
            var length = delta.magnitude;
            if (length < 1e-6f || (length >= min && length <= max))
            {
                return;
            }

            var fix = delta * ((Mathf.Clamp(length, min, max) - length) / length);
            points[a] -= fix * (1f - share);
            points[b] += fix * share;
        }

        /// <summary>Gövdenin bu yükseklikteki yarıçapı (tepesi yuvarlak, altı düz); yanından geçmiyorsa 0.</summary>
        private float RadiusAt(in CurtainBody body, float y)
        {
            var radius = Mathf.Min(body.Radius, _settings.MaxBodyRadius);
            var overEnd = y - body.Center.y - Mathf.Max(0f, body.HalfHeight - radius);
            if (overEnd >= radius || y < body.Center.y - body.HalfHeight - _settings.Padding)
            {
                return 0f;
            }

            return overEnd <= 0f ? radius + _settings.Padding : Mathf.Sqrt(radius * radius - overEnd * overEnd) + _settings.Padding;
        }

        /// <summary>Gövdenin aynı yükseklikteki yarı kalınlığı: insan yandan daha incedir.</summary>
        private float DepthAt(in CurtainBody body, float radius) =>
            radius * Mathf.Min(1f, _settings.ContactDepth / (Mathf.Min(body.Radius, _settings.MaxBodyRadius) + _settings.Padding));

        /// <summary>
        /// Gövde değmeden kumaş kıpırdamaz. Değince kumaş önünde itilir; gövde geçidi aştıkça kanatlar yana kayıp yol verir.
        /// Gövde ilerledikten sonra arkada kalan kumaş aynı yoldan serbest kalır.
        /// </summary>
        private void PushAside(int panel, in CurtainBody body)
        {
            var side = Side(panel);
            var points = _points[panel];
            for (var i = _stride; i < points.Length; i++)
            {
                var p = points[i];
                var radius = RadiusAt(body, p.y);
                if (radius <= 0f)
                {
                    continue;
                }

                var depth = DepthAt(body, radius);
                var ahead = p.z >= body.Center.z ? 1f : -1f;
                var carried = ahead * body.Center.z + depth;
                var needed = Mathf.Min(side * body.Center.x + radius, _outer - _cellWidth * 0.5f);
                var t = 0f;
                if (carried > 0f && needed > _inner)
                {
                    t = Mathf.Clamp01(carried / (depth + _settings.SlipDistance));
                    // Kanat akordeon gibi dışa toplanır: her sütunun payı korunur.
                    var edge = Mathf.Lerp(_inner, needed, t * t * (3f - 2f * t));
                    var least = Mathf.Lerp(_outer, edge, i % _stride / (float)_settings.Columns);
                    p.x = side * Mathf.Max(side * p.x, least);
                }

                var across = (p.x - body.Center.x) / radius;
                var through = (p.z - body.Center.z) / depth;
                // Tam kaymış kanat (direğe sıkışmış olsa da) artık sürüklenmez.
                if (t < 1f && across * across + through * through < 1f)
                {
                    p.z = body.Center.z + ahead * depth * Mathf.Sqrt(1f - across * across);
                }

                points[i] = p;
            }
        }

        private void DragAlong(int panel, in CurtainBody body, float dt)
        {
            var side = Side(panel);
            var points = _points[panel];
            var previous = _previous[panel];
            var travel = Mathf.Clamp(body.Velocity.z, -_settings.MaxDragSpeed, _settings.MaxDragSpeed) * dt;
            for (var i = _stride; i < points.Length; i++)
            {
                var p = points[i];
                var radius = RadiusAt(body, p.y);
                if (radius <= 0f || Mathf.Abs(p.z - body.Center.z) >= DepthAt(body, radius) + _settings.Padding)
                {
                    continue;
                }

                // İç kenar gövdeye değer, dış kenar direkte kalır.
                var gap = Mathf.Abs(side * p.x - (side * body.Center.x + radius));
                var grip = Mathf.Clamp01(1f - gap / radius) * (i % _stride / (float)_settings.Columns)
                    * Mathf.Clamp01(1f - p.z * Mathf.Sign(travel) / _settings.MaxSwing);
                p.z += (travel - (p.z - previous[i].z)) * _settings.Drag * grip;
                points[i] = p;
            }
        }

        private void KeepInDoorway(int panel)
        {
            var side = Side(panel);
            var points = _points[panel];
            for (var i = _stride; i < points.Length; i++)
            {
                var p = points[i];
                p.x = side * Mathf.Min(side * p.x, _outer);
                p.y = Mathf.Max(p.y, FloorGap);
                points[i] = p;
            }
        }
    }
}
