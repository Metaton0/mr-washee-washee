using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>
    /// Kedinin bedeni (#187, düz C#): yüksekteyse önce dibine atlar, zeminde yürür, öbür odaya kapıdan geçer, yüksekteki yere dibinden
    /// zıplar. Dönmeden yan yan ya da geri geri yürümez. Host'ta <see cref="CatBrain"/>'in içinde, istemcide tek başına çalışır:
    /// aynı başlangıç ve hedef her makinede aynı hareketi verir.
    /// </summary>
    public sealed class CatBody
    {
        /// <summary>Hesap payı (m): engelin tam kenarındaki kedi engellenmiş sayılmasın.</summary>
        private const float EdgeTolerance = 0.001f;

        /// <summary>Yönü bulurken en az bu kadar ileri bakar (m): çok kısa adımda da doğru yere döner.</summary>
        private const float LookAhead = 0.01f;

        /// <summary>Yay, yolun ortasında (eşyanın kenarında) çıkılan yerden bu kadar yukarıda (m).</summary>
        private const float EdgeClearance = 0.05f;

        /// <summary>Zıplamanın bu kadarında gövde eğilir, sonunda aynı sürede düzelir (0-1).</summary>
        private const float PitchEase = 0.2f;

        /// <summary>Host'la arası bundan az açılırsa düzeltilmez; geri kalan bu adımlarla yetişir (sn).</summary>
        private const float SyncTolerance = 0.2f;
        private const float CatchUpStep = 0.05f;

        private readonly CatRules _rules;
        private readonly IReadOnlyList<CatSpot> _spots;
        private readonly IReadOnlyList<CatObstacle> _obstacles;
        private readonly CatDoor _door;
        private readonly List<Leg> _legs = new List<Leg>();
        private int _leg;
        private Vector3 _legStart;
        private float _crouch;
        private float _air;
        private float _hold;
        private float? _restYaw;

        public CatBody(CatRules rules, IReadOnlyList<CatSpot> spots, IReadOnlyList<CatObstacle> obstacles = null, CatDoor door = default)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _spots = spots ?? throw new ArgumentNullException(nameof(spots));
            _obstacles = obstacles;
            _door = door;
        }

        public Vector3 Position { get; private set; }

        /// <summary>Baktığı yön (derece).</summary>
        public float Yaw { get; private set; }

        /// <summary>Zıplarken gövdenin eğimi (derece); artı: burnu yukarıda.</summary>
        public float Pitch { get; private set; }

        public bool Walking => _leg < _legs.Count;

        /// <summary>Zıplarken: çömelme 0-1 (<see cref="Crouch"/>), sonra havada 0-1 (<see cref="Air"/>).</summary>
        public bool Hopping => Walking && _legs[_leg].Hop && (_crouch > 0f || _air > 0f);

        public float Crouch => _rules.CrouchSeconds > 0f ? Mathf.Clamp01(_crouch / _rules.CrouchSeconds) : 1f;

        public float Air => _air;

        public bool InAir => Walking && _air > 0f;

        /// <summary>Yola çıkalı geçen süre (sn).</summary>
        public float Walked { get; private set; }

        /// <summary>Kediyi koyar, yolu varsa bırakır. <paramref name="spot"/> oradaysa bakacağı yönü verir (-1: yok).</summary>
        public void Place(Vector3 position, float yaw, int spot = -1)
        {
            Stop();
            Position = position;
            Yaw = yaw;
            if (spot >= 0 && spot < _spots.Count && _spots[spot].Position == position)
            {
                _restYaw = RestYaw(spot);
            }
        }

        /// <summary>Olduğu yerde kalır.</summary>
        public void Stop()
        {
            _legs.Clear();
            _leg = 0;
            _restYaw = null;
            _hold = 0f;
            BeginLeg();
        }

        /// <summary>Olduğu yerden noktaya yola çıkar; zaten oradaysa <see cref="Walking"/> <c>false</c> kalır.</summary>
        public void WalkTo(int spotIndex)
        {
            Stop();
            Walked = 0f;
            _restYaw = RestYaw(spotIndex);
            var spot = _spots[spotIndex];
            if (Position == spot.Position)
            {
                return;
            }

            var at = Position;
            if (TryFindPerch(at, out var perch))
            {
                at = perch.Foot;
                _legs.Add(new Leg(at, true));
            }

            var goal = spot.IsHigh ? spot.Foot : spot.Position;
            if (_door.IsBetween(at, goal, out var near, out var far))
            {
                _legs.Add(new Leg(near, false));
                _legs.Add(new Leg(far, false));
            }

            _legs.Add(new Leg(goal, false));
            if (spot.IsHigh)
            {
                _legs.Add(new Leg(spot.Position, true));
            }

            BeginLeg();
        }

        public void Tick(float deltaTime)
        {
            if (_hold > 0f)
            {
                _hold -= deltaTime;
                return;
            }

            if (!Walking)
            {
                if (_restYaw.HasValue)
                {
                    TurnTo(_restYaw.Value, deltaTime);
                }

                return;
            }

            Walked += deltaTime;
            var left = deltaTime;
            while (left > 0f && Walking)
            {
                left = _legs[_leg].Hop ? Hop(_legs[_leg].To, left) : Walk(_legs[_leg].To, left);
            }
        }

        /// <summary>İstemci: host'un yürüdüğü süreye yetişir; öndeyse durup bekler, geriye sıçramaz.</summary>
        public void Follow(float walked)
        {
            if (!Walking || Mathf.Abs(walked - Walked) <= SyncTolerance)
            {
                return;
            }

            _hold = Mathf.Max(0f, Walked - walked);
            while (Walking && Walked < walked)
            {
                Tick(CatchUpStep);
            }
        }

        private float? RestYaw(int spot) => _spots[spot].Kind == CatSpotKind.Floor ? (float?)null : _spots[spot].Yaw;

        /// <summary>Yüksekteyse (ya da havada yolu değiştiyse) en yakın yüksek nokta: onun dibine inilir.</summary>
        private bool TryFindPerch(Vector3 at, out CatSpot perch)
        {
            perch = default;
            var nearest = float.MaxValue;
            foreach (var spot in _spots)
            {
                var distance = Vector3.Distance(spot.Position, at);
                if (spot.IsHigh && distance < nearest && at.y > spot.Foot.y + EdgeTolerance)
                {
                    nearest = distance;
                    perch = spot;
                }
            }

            return nearest < float.MaxValue;
        }

        private void BeginLeg()
        {
            _legStart = Position;
            _crouch = 0f;
            _air = 0f;
            Pitch = 0f;
        }

        private float EndLeg(Vector3 at, float left)
        {
            Position = at;
            _leg++;
            BeginLeg();
            return left;
        }

        private float Walk(Vector3 to, float deltaTime)
        {
            var from = Flat(Position);
            var goal = Flat(to);
            if ((goal - from).magnitude <= EdgeTolerance)
            {
                return EndLeg(to, deltaTime);
            }

            var full = _rules.WalkSpeed * deltaTime;
            var heading = StepAround(from, goal, Mathf.Max(full, LookAhead), _obstacles) - from;

            // Önce döner: ters yöndeyse durur, döndükçe hızlanır.
            var yaw = YawOf(heading);
            TurnTo(yaw, deltaTime);
            var distance = full * Mathf.Clamp01(Mathf.Cos(Mathf.DeltaAngle(Yaw, yaw) * Mathf.Deg2Rad));
            var next = StepAround(from, goal, distance, _obstacles);
            if ((goal - next).magnitude <= EdgeTolerance)
            {
                return EndLeg(to, distance > 0f ? deltaTime * (1f - Mathf.Clamp01(Vector2.Distance(from, goal) / distance)) : 0f);
            }

            Position = new Vector3(next.x, to.y, next.y);
            return 0f;
        }

        private float Hop(Vector3 to, float deltaTime)
        {
            if (_air <= 0f)
            {
                var flat = Flat(to - _legStart);
                deltaTime = flat.sqrMagnitude > EdgeTolerance ? TurnTo(YawOf(flat), deltaTime) : deltaTime;
                var crouch = Mathf.Min(deltaTime, _rules.CrouchSeconds - _crouch);
                _crouch += crouch;
                deltaTime -= crouch;
                if (deltaTime <= 0f)
                {
                    return 0f;
                }
            }

            var seconds = Vector3.Distance(_legStart, to) / _rules.HopSpeed;
            _air += seconds > 0f ? deltaTime / seconds : 1f;
            if (_air >= 1f)
            {
                return EndLeg(to, (_air - 1f) * seconds);
            }

            var rise = to.y - _legStart.y;
            var height = Mathf.Abs(rise) * 0.5f + EdgeClearance;
            Position = Vector3.Lerp(_legStart, to, _air) + Vector3.up * (4f * height * _air * (1f - _air));

            // Gövde gittiği yöne uzanır; ayrılırken ve konarken düzdür.
            var climb = Mathf.Atan2(rise + 4f * height * (1f - 2f * _air), Flat(to - _legStart).magnitude) * Mathf.Rad2Deg;
            Pitch = Mathf.Clamp(climb, -_rules.HopPitch, _rules.HopPitch) * Mathf.Clamp01(Mathf.Min(_air, 1f - _air) / PitchEase);
            return 0f;
        }

        /// <summary>Döner; dönüş bittiyse artan süre (sn).</summary>
        private float TurnTo(float yaw, float deltaTime)
        {
            var seconds = Mathf.Abs(Mathf.DeltaAngle(Yaw, yaw)) / _rules.TurnSpeed;
            Yaw = Mathf.MoveTowardsAngle(Yaw, yaw, _rules.TurnSpeed * deltaTime);
            return Mathf.Max(0f, deltaTime - seconds);
        }

        private static Vector2 Flat(Vector3 v) => new Vector2(v.x, v.z);

        private static float YawOf(Vector2 heading) => Mathf.Atan2(heading.x, heading.y) * Mathf.Rad2Deg;

        /// <summary>Düz gider; hedefle arasındaki en yakın engelde teğete, engelin kenarında kenar boyunca yürür.</summary>
        private static Vector2 StepAround(Vector2 from, Vector2 to, float distance, IReadOnlyList<CatObstacle> obstacles)
        {
            var nearest = float.MaxValue;
            var center = Vector2.zero;
            var radius = 0f;
            for (var i = 0; obstacles != null && i < obstacles.Count; i++)
            {
                var c = Flat(obstacles[i].Position);
                var gap = Vector2.Distance(from, c);
                if (gap < nearest && Blocks(from, to, c, obstacles[i].Radius))
                {
                    nearest = gap;
                    center = c;
                    radius = obstacles[i].Radius;
                }
            }

            if (nearest >= float.MaxValue || nearest <= EdgeTolerance)
            {
                return Vector2.MoveTowards(from, to, distance);
            }

            var toCenter = (center - from) / nearest;
            var toTarget = to - from;
            var side = (toCenter.x * toTarget.y) - (toCenter.y * toTarget.x) >= 0f ? 1f : -1f;
            var angle = side * Mathf.Asin(Mathf.Min(1f, radius / nearest));
            var cos = Mathf.Cos(angle);
            var sin = Mathf.Sin(angle);
            var next = from + (new Vector2((toCenter.x * cos) - (toCenter.y * sin), (toCenter.x * sin) + (toCenter.y * cos)) * distance);
            var away = next - center;
            return away.magnitude < radius ? center + (away.normalized * radius) : next;
        }

        private static bool Blocks(Vector2 from, Vector2 to, Vector2 center, float radius)
        {
            if (Vector2.Distance(to, center) <= radius)
            {
                return false;
            }

            var path = to - from;
            var t = path.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(center - from, path) / path.sqrMagnitude) : 0f;
            return Vector2.Distance(from + (path * t), center) < radius - EdgeTolerance;
        }

        /// <summary>Yolun bir ayağı: yürünecek ya da zıplanacak yer.</summary>
        private readonly struct Leg
        {
            public Leg(Vector3 to, bool hop)
            {
                To = to;
                Hop = hop;
            }

            public Vector3 To { get; }

            public bool Hop { get; }
        }
    }
}
