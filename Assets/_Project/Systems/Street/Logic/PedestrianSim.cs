using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>
    /// Mahalleli (#191): kaldırım ağında gezer, vitrine bakar, banka oturur, sohbet eder, dükkana girip başka biri olarak çıkar.
    /// Görünüş sistemi: her makinede yerel. Koridordan taşmaz, takılırsa kendini kurtarır.
    /// </summary>
    public sealed class PedestrianSim
    {
        private const float Reach = 0.4f;
        private const float LookAhead = 0.9f;
        private const float PushRadius = 0.5f;
        private const float SeatStep = 0.55f;
        private const float TrailStep = 0.2f;

        private readonly WalkGraph _graph;
        private readonly PedestrianTuning _tuning;
        private readonly IReadOnlyList<WalkSeat> _seats;
        private readonly IReadOnlyList<WalkSpot> _spots;
        private readonly System.Random _random;
        private readonly List<Pedestrian> _people = new List<Pedestrian>();
        private readonly List<PedestrianGoal> _goals = new List<PedestrianGoal>();
        private readonly List<int> _doors = new List<int>();
        private readonly List<float> _weights = new List<float>();
        private float _time;

        public PedestrianSim(WalkGraph graph, PedestrianTuning tuning, IReadOnlyList<WalkSeat> seats, IReadOnlyList<WalkSpot> spots, int seed)
        {
            _graph = graph;
            _tuning = tuning;
            _seats = seats;
            _spots = spots;
            _random = new System.Random(seed);
            for (var i = 0; i < graph.Nodes.Count; i++)
            {
                if (graph.Nodes[i].IsHidden)
                {
                    _doors.Add(i);
                    _goals.Add(new PedestrianGoal(PedestrianGoalKind.Door, i, i));
                }
            }

            for (var i = 0; i < spots.Count; i++)
            {
                _goals.Add(new PedestrianGoal(PedestrianGoalKind.Spot, i, graph.IndexOf(spots[i].node)));
            }

            for (var i = 0; i < seats.Count; i++)
            {
                _goals.Add(new PedestrianGoal(PedestrianGoalKind.Seat, i, graph.IndexOf(seats[i].node)));
            }

            if (_doors.Count == 0)
            {
                throw new ArgumentException("En az bir kapı (hide) gerekir.");
            }

            for (var i = 0; i < tuning.count; i++)
            {
                var p = new Pedestrian { Id = i };
                _people.Add(p);
                PutInside(p, _doors[i % _doors.Count]);
                p.Timer = Range(0f, 6f);
            }

            for (var i = 0; i < tuning.couples && i * 2 + 1 < _people.Count; i++)
            {
                var lead = _people[i * 2];
                var follow = _people[i * 2 + 1];
                lead.Partner = follow;
                follow.Partner = lead;
                follow.Follows = true;
                PutInside(follow, _graph.Nearest(lead.Position), lead.Position, lead.Height);
            }
        }

        public IReadOnlyList<Pedestrian> People => _people;

        /// <param name="others">Oyuncular ve NPC'ler.</param>
        /// <param name="watchers">Bakılacak oyuncular.</param>
        /// <param name="mayCross">Bu geçitten şimdi geçilir mi (çağrılması "geçmek istiyorum" demektir).</param>
        /// <param name="viewer">Kamera; uzak yaya seyrek düşünür. <c>null</c> = herkes uzak.</param>
        public void Step(float dt, IReadOnlyList<RoadPerson> others, IReadOnlyList<Vector2> watchers, Func<int, bool> mayCross, Vector2? viewer)
        {
            _time += dt;
            foreach (var p in _people)
            {
                p.Think -= dt;
                var thinks = p.Think <= 0f;
                if (thinks)
                {
                    var far = !viewer.HasValue || (viewer.Value - p.Position).sqrMagnitude > _tuning.farDistance * _tuning.farDistance;
                    p.Think = far ? _tuning.thinkSeconds.y : _tuning.thinkSeconds.x;
                }

                p.Ghost = Mathf.Max(0f, p.Ghost - dt);
                p.GazeTimer -= dt;
                if (p.Follows && p.State != PedestrianState.Startled)
                {
                    Follow(p, dt);
                }
                else
                {
                    Act(p, dt, thinks, others, mayCross);
                }

                if (!p.IsVisible)
                {
                    continue;
                }

                if (p.State != PedestrianState.Sit)
                {
                    MakeRoom(p, others);
                }

                Glance(p, watchers);
                LeaveTrail(p);
            }
        }

        /// <summary>Kavga, bağırış: yakındakiler kapılara kaçar, uzaktakiler durup bakar.</summary>
        public void Alarm(Vector2 at, bool panic)
        {
            foreach (var p in _people)
            {
                if (!p.IsVisible || p.Follows || p.Fleeing)
                {
                    continue;
                }

                var distance = Vector2.Distance(p.Position, at);
                if (distance > _tuning.startleDistance)
                {
                    continue;
                }

                if (panic && distance < _tuning.fleeDistance && p.State != PedestrianState.Sit)
                {
                    Flee(p, at);
                }
                else if (p.State == PedestrianState.Sit || p.State == PedestrianState.WaitToCross || p.OnCrossing)
                {
                    p.Gaze = at;
                    p.GazeTimer = Range(_tuning.startleSeconds);
                }
                else if (p.State != PedestrianState.Startled)
                {
                    Startle(p, at);
                    if (p.Partner != null && p.Partner.IsVisible)
                    {
                        Startle(p.Partner, at);
                    }
                }
            }
        }

        /// <summary>Oyuncu selam verdi: yürüyen durup ona döner, oturan ve karşıya geçen yalnızca bakar.</summary>
        public void Greet(Pedestrian p, Vector2 at, float seconds)
        {
            if (!p.IsVisible || p.Fleeing)
            {
                return;
            }

            if (p.State == PedestrianState.Sit || p.State == PedestrianState.WaitToCross || p.OnCrossing)
            {
                p.Gaze = at;
                p.GazeTimer = seconds;
                return;
            }

            Startle(p, at);
            p.Fright = seconds;
        }

        private void Startle(Pedestrian p, Vector2 at)
        {
            p.After = p.State == PedestrianState.Startled ? p.After : p.State;
            p.State = PedestrianState.Startled;
            p.FrightAt = at;
            p.Gaze = at;
            p.Fright = Range(_tuning.startleSeconds);
        }

        private void Flee(Pedestrian p, Vector2 at)
        {
            var best = -1;
            var score = float.NegativeInfinity;
            var from = StartNode(p, at);
            foreach (var door in _doors)
            {
                var s = Vector2.Distance(_graph.Nodes[door].Point, at) - 0.6f * Vector2.Distance(_graph.Nodes[door].Point, p.Position);
                if (s > score)
                {
                    score = s;
                    best = door;
                }
            }

            p.Goal = new PedestrianGoal(PedestrianGoalKind.Door, best, best);
            SetRoute(p, from);
            p.Fleeing = true;
            p.Gaze = null;
        }

        // ---- Hâller ----

        private void Act(Pedestrian p, float dt, bool thinks, IReadOnlyList<RoadPerson> others, Func<int, bool> mayCross)
        {
            switch (p.State)
            {
                case PedestrianState.Inside:
                    p.Timer -= dt;
                    if (p.Timer <= 0f && (p.Partner == null || !p.Partner.IsVisible))
                    {
                        Emerge(p);
                    }

                    break;
                case PedestrianState.Walk:
                    Walk(p, dt, thinks, others);
                    break;
                case PedestrianState.WaitToCross:
                    WaitToCross(p, dt, mayCross);
                    break;
                case PedestrianState.Approach:
                    Approach(p, dt, thinks, others);
                    break;
                case PedestrianState.Startled:
                    Stand(p, dt, Bearing(p.FrightAt - p.Position, p.Yaw));
                    p.Fright -= dt;
                    if (p.Fright <= 0f)
                    {
                        p.Gaze = null;
                        p.State = p.After;
                    }

                    break;
                case PedestrianState.Sit:
                    Sit(p, dt);
                    break;
                default:
                    Idle(p, dt);
                    break;
            }
        }

        private void Emerge(Pedestrian p)
        {
            p.Generation++;
            p.Pace = Range(_tuning.walkSpeed);
            p.Side = Range(0.25f, 0.6f);
            p.Yaw = Bearing(_graph.Nodes[_graph.LinksOf(p.Goal.Node)[0].To].Point - p.Position, p.Yaw);
            if (p.Partner != null)
            {
                p.Partner.Generation++;
                p.Partner.Position = p.Position;
                p.Partner.Height = p.Height;
                p.Partner.Yaw = p.Yaw;
                p.Partner.Velocity = Vector2.zero;
                p.Partner.State = PedestrianState.Walk;
                p.Trail.Clear();
            }

            ChooseGoal(p, p.Goal.Node);
        }

        private void PutInside(Pedestrian p, int door) => PutInside(p, door, _graph.Nodes[door].Point, _graph.Nodes[door].y);

        private void PutInside(Pedestrian p, int node, Vector2 at, float height)
        {
            p.State = PedestrianState.Inside;
            p.Goal = new PedestrianGoal(PedestrianGoalKind.Door, node, node);
            p.Position = at;
            p.Height = height;
            p.Velocity = Vector2.zero;
            p.Seated = 0f;
            p.Fleeing = false;
            p.Talking = false;
            p.Gaze = null;
            p.OnCrossing = false;
            p.Stuck = 0f;
            p.Timer = Range(_tuning.insideSeconds);
        }

        private void Walk(Pedestrian p, float dt, bool thinks, IReadOnlyList<RoadPerson> others)
        {
            if (p.Leg >= p.Route.Count)
            {
                Arrive(p);
                return;
            }

            var from = _graph.Nodes[p.Route[Mathf.Max(0, p.Leg - 1)]];
            var to = _graph.Nodes[p.Route[p.Leg]];
            var link = p.Leg > 0 ? _graph.LinkBetween(p.Route[p.Leg - 1], p.Route[p.Leg]) : new WalkGraph.Link(p.Route[p.Leg], 0.2f, -1, 0f);
            var start = p.Leg > 0 ? from.Point : p.Position;
            var length = Vector2.Distance(start, to.Point);
            var along = length > 0.01f ? (to.Point - start) / length : p.Forward;
            var right = new Vector2(along.y, -along.x);
            var t = Mathf.Clamp(Vector2.Dot(p.Position - start, along), 0f, length);
            p.OnCrossing = link.Crossing >= 0;
            p.Height = Mathf.MoveTowards(p.Height, p.Leg > 0 && length > 0.01f ? Mathf.Lerp(from.y, to.y, t / length) : to.y, dt * 1.2f);

            var next = p.Leg + 1 < p.Route.Count ? _graph.LinkBetween(p.Route[p.Leg], p.Route[p.Leg + 1]) : default;
            var last = p.Leg + 1 >= p.Route.Count;
            var beforeCrossing = !last && next.Crossing >= 0;
            if (beforeCrossing ? Vector2.Distance(p.Position, WaitingPlace(p, p.Leg)) < 0.2f : t >= length - (last ? 0.12f : Reach))
            {
                if (beforeCrossing)
                {
                    p.State = PedestrianState.WaitToCross;
                    p.Timer = 0f;
                    return;
                }

                p.Leg++;
                return;
            }

            if (thinks)
            {
                Avoid(p, along, right, start, link.Half, others);
            }

            Vector2 target;
            if (beforeCrossing && t + LookAhead > length)
            {
                target = WaitingPlace(p, p.Leg);
            }
            else if (t + LookAhead <= length || last)
            {
                target = start + along * Mathf.Min(t + LookAhead, length) + right * (last && length - t < LookAhead ? 0f : p.Lane);
            }
            else
            {
                // Köşeyi yumuşak döner.
                var turn = (_graph.Nodes[p.Route[p.Leg + 1]].Point - to.Point).normalized;
                target = to.Point + turn * Mathf.Min(t + LookAhead - length, next.Length);
            }

            var speed = (p.Fleeing ? _tuning.fleeSpeed : p.Pace * (p.OnCrossing ? 1.15f : 1f)) * p.Ease;
            var moved = MoveTo(p, target, speed, dt);
            KeepGoing(p, dt, moved);
        }

        private void WaitToCross(Pedestrian p, float dt, Func<int, bool> mayCross)
        {
            var link = _graph.LinkBetween(p.Route[p.Leg], p.Route[p.Leg + 1]);
            var ahead = _graph.Nodes[p.Route[p.Leg + 1]].Point - _graph.Nodes[p.Route[p.Leg]].Point;
            Stand(p, dt, Bearing(ahead, p.Yaw));
            p.Timer += dt;
            var clear = mayCross == null || mayCross(link.Crossing);
            if (clear && p.Timer >= _tuning.crossPause)
            {
                p.Leg++;
                p.State = PedestrianState.Walk;
                p.Stuck = 0f;
            }
            else if (p.Timer > _tuning.crossGiveUp)
            {
                ChooseGoal(p, p.Route[p.Leg]);
            }
        }

        /// <summary>Geçidin başında yan yana dizilirler, üst üste beklemezler.</summary>
        private Vector2 WaitingPlace(Pedestrian p, int leg)
        {
            var at = _graph.Nodes[p.Route[leg]].Point;
            var ahead = (_graph.Nodes[p.Route[leg + 1]].Point - at).normalized;
            var half = _graph.LinkBetween(p.Route[leg], p.Route[leg + 1]).Half;
            var slot = (p.Id % 4 / 3f * 2f - 1f) * half;
            return at + new Vector2(ahead.y, -ahead.x) * slot - ahead * (p.Id / 4 * 0.5f);
        }

        private void Arrive(Pedestrian p)
        {
            p.OnCrossing = false;
            switch (p.Goal.Kind)
            {
                case PedestrianGoalKind.Door:
                    PutInside(p, p.Goal.Node);
                    break;
                case PedestrianGoalKind.Spot:
                    p.Anchor = _spots[p.Goal.Index].Point;
                    p.State = PedestrianState.Approach;
                    break;
                case PedestrianGoalKind.Seat:
                    p.Anchor = SeatFront(_seats[p.Goal.Index]);
                    p.State = PedestrianState.Approach;
                    break;
                default:
                    ChooseGoal(p, p.Route.Count > 0 ? p.Route[p.Route.Count - 1] : _graph.Nearest(p.Position));
                    break;
            }

            p.Stuck = 0f;
        }

        private void Approach(Pedestrian p, float dt, bool thinks, IReadOnlyList<RoadPerson> others)
        {
            if (thinks)
            {
                p.Ease = Blocked(p, (p.Anchor - p.Position).normalized, others, out _) ? 0f : 1f;
            }

            var distance = Vector2.Distance(p.Position, p.Anchor);
            if (distance > 0.08f)
            {
                var moved = MoveTo(p, p.Anchor, Mathf.Min(p.Pace, 0.3f + distance * 2f) * p.Ease, dt);
                KeepGoing(p, dt, moved);
                return;
            }

            p.Velocity = Vector2.zero;
            p.Stuck = 0f;
            if (p.Goal.Kind == PedestrianGoalKind.Seat)
            {
                p.State = PedestrianState.Sit;
                p.Timer = Range(_tuning.sitSeconds);
                return;
            }

            var kind = _spots[p.Goal.Index].kind;
            p.State = p.Partner != null && kind != WalkSpot.Look ? PedestrianState.Chat
                : kind == WalkSpot.Phone || kind == WalkSpot.Chat ? PedestrianState.Phone : PedestrianState.Look;
            p.Timer = Range(_tuning.idleSeconds) * (p.State == PedestrianState.Chat ? 1.6f : 1f);
        }

        private void Idle(Pedestrian p, float dt)
        {
            var yaw = p.Goal.Kind == PedestrianGoalKind.Spot ? _spots[p.Goal.Index].yaw : p.Yaw;
            if (p.State == PedestrianState.Chat && p.Partner != null && p.Partner.IsVisible)
            {
                yaw = Bearing(p.Partner.Position - p.Position, yaw);
                p.Gaze = p.Partner.Position;
                // Söz sırası birkaç saniyede bir değişir.
                p.Talking = Mathf.Repeat(_time / 3.4f + p.Id * 0.37f, 2f) < 1f;
                p.Partner.Talking = !p.Talking;
                p.Partner.Gaze = p.Position;
            }

            Stand(p, dt, yaw);
            p.Timer -= dt;
            if (p.Timer <= 0f)
            {
                p.Gaze = null;
                p.Talking = false;
                if (p.Partner != null)
                {
                    p.Partner.Gaze = null;
                    p.Partner.Talking = false;
                }

                ChooseGoal(p, p.Goal.Node);
            }
        }

        private void Sit(Pedestrian p, float dt)
        {
            var seat = _seats[p.Goal.Index];
            var front = SeatFront(seat);
            var turned = Mathf.Abs(Mathf.DeltaAngle(p.Yaw, seat.yaw)) < 4f;
            p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, seat.yaw, _tuning.turnSpeed * dt);
            p.Timer -= dt;
            p.Seated = Mathf.MoveTowards(p.Seated, turned && p.Timer > 0f ? 1f : 0f, dt / 0.9f);
            p.Position = Vector2.Lerp(front, seat.Point, Mathf.SmoothStep(0f, 1f, p.Seated));
            p.Height = seat.y;
            p.Velocity = Vector2.zero;
            if (p.Timer <= 0f && p.Seated <= 0f)
            {
                p.Gaze = null;
                ChooseGoal(p, p.Goal.Node);
            }
        }

        private static Vector2 SeatFront(WalkSeat seat) =>
            seat.Point + new Vector2(Mathf.Sin(seat.yaw * Mathf.Deg2Rad), Mathf.Cos(seat.yaw * Mathf.Deg2Rad)) * SeatStep;

        // ---- Çift ----

        private void Follow(Pedestrian p, float dt)
        {
            var lead = p.Partner;
            if (!p.IsVisible)
            {
                return;
            }

            p.OnCrossing = lead.OnCrossing;
            p.Fleeing = lead.Fleeing;
            p.State = lead.State == PedestrianState.Chat ? PedestrianState.Chat : PedestrianState.Walk;
            var distance = Vector2.Distance(lead.Position, p.Position);
            if (!lead.IsVisible)
            {
                // Öndeki kapıdan girdi: aynı izden girer.
                if (distance < 0.5f)
                {
                    PutInside(p, lead.Goal.Node, lead.Position, lead.Height);
                    return;
                }

                MoveTo(p, TrailPoint(lead, Mathf.Max(0f, TrailDistance(lead, p.Position) - 0.6f)), _tuning.walkSpeed.y, dt);
                p.Height = Mathf.MoveTowards(p.Height, lead.Height, dt * 1.2f);
                return;
            }

            Vector2 target;
            if (lead.State == PedestrianState.Chat)
            {
                target = lead.Position + Direction(_spots[lead.Goal.Index].yaw) * 0.95f;
            }
            else
            {
                var half = HalfWidth(lead);
                var right = new Vector2(lead.Forward.y, -lead.Forward.x);
                target = half >= 0.6f && lead.State != PedestrianState.Approach
                    ? lead.Position - right * (0.72f * (lead.Lane >= 0f ? 1f : -1f)) - lead.Forward * 0.1f
                    : TrailPoint(lead, 0.95f);
            }

            var gap = Vector2.Distance(target, p.Position);
            p.Height = Mathf.MoveTowards(p.Height, lead.Height, dt * 1.2f);
            if (gap < 0.1f && lead.Velocity.sqrMagnitude < 0.04f)
            {
                Stand(p, dt, lead.State == PedestrianState.Chat ? Bearing(lead.Position - p.Position, p.Yaw) : lead.Yaw);
                return;
            }

            var speed = Mathf.Min(lead.Velocity.magnitude + gap * 1.6f, (lead.Fleeing ? _tuning.fleeSpeed : _tuning.walkSpeed.y) * 1.25f);
            MoveTo(p, target, Mathf.Max(0.25f, speed), dt);
        }

        private float HalfWidth(Pedestrian p) =>
            p.State == PedestrianState.Walk && p.Leg > 0 && p.Leg < p.Route.Count ? _graph.LinkBetween(p.Route[p.Leg - 1], p.Route[p.Leg]).Half
            : p.State == PedestrianState.WaitToCross ? 0.8f : 0f;

        private void LeaveTrail(Pedestrian p)
        {
            if (p.Partner == null || p.Follows)
            {
                return;
            }

            var here = new Vector3(p.Position.x, p.Height, p.Position.y);
            if (p.Trail.Count > 0 && (p.Trail[p.Trail.Count - 1] - here).sqrMagnitude < TrailStep * TrailStep)
            {
                return;
            }

            p.Trail.Add(here);
            if (p.Trail.Count > 24)
            {
                p.Trail.RemoveAt(0);
            }
        }

        private static Vector2 TrailPoint(Pedestrian lead, float back)
        {
            var from = lead.Position;
            for (var i = lead.Trail.Count - 1; i >= 0; i--)
            {
                var p = new Vector2(lead.Trail[i].x, lead.Trail[i].z);
                var d = Vector2.Distance(from, p);
                if (d >= back)
                {
                    return Vector2.Lerp(from, p, d > 0.001f ? back / d : 0f);
                }

                back -= d;
                from = p;
            }

            return from;
        }

        private static float TrailDistance(Pedestrian lead, Vector2 at)
        {
            var best = float.PositiveInfinity;
            var result = 0f;
            var walked = 0f;
            var from = lead.Position;
            for (var i = lead.Trail.Count - 1; i >= 0; i--)
            {
                var p = new Vector2(lead.Trail[i].x, lead.Trail[i].z);
                walked += Vector2.Distance(from, p);
                from = p;
                var d = (p - at).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    result = walked;
                }
            }

            return result;
        }

        // ---- Hedef ----

        private void ChooseGoal(Pedestrian p, int from)
        {
            p.State = PedestrianState.Walk;
            p.Fleeing = false;
            p.Replanned = false;
            _weights.Clear();
            var total = 0f;
            foreach (var goal in _goals)
            {
                var w = Weight(p, goal, from);
                _weights.Add(w);
                total += w;
            }

            if (total <= 0f)
            {
                // Hepsi yeni gezilmiş ya da dolu: en eskiyi unut, başka bir kapıya git.
                p.Recent.Clear();
                var door = _doors[_random.Next(_doors.Count)];
                p.Goal = new PedestrianGoal(PedestrianGoalKind.Door, door, door);
            }
            else
            {
                var roll = (float)_random.NextDouble() * total;
                for (var i = 0; i < _goals.Count; i++)
                {
                    roll -= _weights[i];
                    if (_weights[i] > 0f)
                    {
                        p.Goal = _goals[i];
                        if (roll <= 0f)
                        {
                            break;
                        }
                    }
                }
            }

            p.Recent.Add(p.Goal.Key);
            while (p.Recent.Count > _tuning.memory)
            {
                p.Recent.RemoveAt(0);
            }

            SetRoute(p, from);
        }

        private float Weight(Pedestrian p, PedestrianGoal goal, int from)
        {
            if (goal.Node == from || p.Recent.Contains(goal.Key) || IsTaken(p, goal))
            {
                return 0f;
            }

            if (p.Partner != null && goal.Kind == PedestrianGoalKind.Seat)
            {
                return 0f;
            }

            switch (goal.Kind)
            {
                case PedestrianGoalKind.Door:
                    return _tuning.doorWeight;
                case PedestrianGoalKind.Seat:
                    return _tuning.seatWeight;
                default:
                    var chat = _spots[goal.Index].kind == WalkSpot.Chat;
                    return _tuning.spotWeight * (chat == (p.Partner != null) ? 1.5f : 0.4f);
            }
        }

        private bool IsTaken(Pedestrian p, PedestrianGoal goal)
        {
            if (goal.Kind == PedestrianGoalKind.Door)
            {
                return false;
            }

            foreach (var other in _people)
            {
                if (other != p && !other.Follows && other.IsVisible && other.Goal.Key == goal.Key)
                {
                    return true;
                }
            }

            return false;
        }

        private void SetRoute(Pedestrian p, int from)
        {
            p.Route.Clear();
            p.Route.AddRange(_graph.FindPath(from, p.Goal.Node, _random, 0.5f));
            p.Leg = 0;
            p.State = PedestrianState.Walk;
            p.Lane = 0f;
            p.Ease = 1f;
            p.Stuck = 0f;
            p.Gaze = null;
            // Zaten ilk düğümün yakınındaysa ona dönmeden yola çıkar.
            if (p.Route.Count > 1 && Vector2.Distance(p.Position, _graph.Nodes[from].Point) < 0.7f &&
                _graph.LinkBetween(p.Route[0], p.Route[1]).Crossing < 0)
            {
                p.Leg = 1;
            }
        }

        /// <summary>Yarı yoldayken yeniden yol seçmek için düğüm: tehlikeden/engelden uzak olan uç.</summary>
        private int StartNode(Pedestrian p, Vector2 avoid)
        {
            if (p.State == PedestrianState.Approach || p.State == PedestrianState.Look || p.State == PedestrianState.Phone ||
                p.State == PedestrianState.Chat || p.Route.Count == 0)
            {
                return p.Goal.Node;
            }

            var ahead = p.Route[Mathf.Clamp(p.Leg, 0, p.Route.Count - 1)];
            var behind = p.Route[Mathf.Clamp(p.Leg - 1, 0, p.Route.Count - 1)];
            var a = (_graph.Nodes[ahead].Point - avoid).sqrMagnitude;
            var b = (_graph.Nodes[behind].Point - avoid).sqrMagnitude;
            return a >= b ? ahead : behind;
        }

        // ---- Kaçınma ve takılma ----

        /// <summary>Koridor içinde en rahat yan konumu seçer (<see cref="Pedestrian.Lane"/>) ve öndekine göre yavaşlar.</summary>
        private void Avoid(Pedestrian p, Vector2 along, Vector2 right, Vector2 start, float half, IReadOnlyList<RoadPerson> others)
        {
            var now = Vector2.Dot(p.Position - start, right);
            var prefer = half * (p.Partner != null ? 0.38f : p.Side);
            var best = prefer;
            var cost = float.PositiveInfinity;
            for (var k = -3; k <= 3; k++)
            {
                var side = half * k / 3f;
                var c = Mathf.Abs(side - prefer) * 0.35f + Mathf.Abs(side - now) * 0.25f;
                if (p.Ghost <= 0f)
                {
                    foreach (var other in _people)
                    {
                        c += other == p || other == p.Partner || !other.IsVisible ? 0f : Crowding(p, other.Position, other.Velocity, side, now, along, right);
                    }
                }

                foreach (var other in others)
                {
                    c += Crowding(p, other.Position, other.Velocity, side, now, along, right);
                }

                if (c < cost)
                {
                    cost = c;
                    best = side;
                }
            }

            p.Lane = best;
            p.Ease = Blocked(p, along, others, out var gap) ? Mathf.Clamp01((gap - 0.35f) / 0.45f) : 1f;
        }

        private float Crowding(Pedestrian p, Vector2 at, Vector2 velocity, float side, float now, Vector2 along, Vector2 right)
        {
            var offset = at - p.Position;
            var ahead = Vector2.Dot(offset, along);
            if (ahead < -0.2f || ahead > _tuning.avoidAhead)
            {
                return 0f;
            }

            // Aynı yöne giden uzaktaki kişi engel değildir.
            var same = Vector2.Dot(velocity, along) > p.Pace * 0.8f;
            if (same && ahead > 1.4f)
            {
                return 0f;
            }

            var apart = Mathf.Abs(now + Vector2.Dot(offset, right) - side);
            return apart >= _tuning.personalSpace ? 0f : (_tuning.personalSpace - apart) * 5f * (1.15f - ahead / _tuning.avoidAhead);
        }

        /// <summary>Tam önünde biri var mı ve ne kadar uzakta.</summary>
        private bool Blocked(Pedestrian p, Vector2 along, IReadOnlyList<RoadPerson> others, out float gap)
        {
            gap = float.PositiveInfinity;
            var right = new Vector2(along.y, -along.x);
            if (p.Ghost <= 0f)
            {
                foreach (var other in _people)
                {
                    if (other != p && other != p.Partner && other.IsVisible)
                    {
                        gap = Mathf.Min(gap, GapTo(other.Position - p.Position, along, right));
                    }
                }
            }

            foreach (var other in others)
            {
                gap = Mathf.Min(gap, GapTo(other.Position - p.Position, along, right));
            }

            return gap < 0.8f;
        }

        private static float GapTo(Vector2 offset, Vector2 along, Vector2 right)
        {
            var ahead = Vector2.Dot(offset, along);
            return ahead > 0.02f && Mathf.Abs(Vector2.Dot(offset, right)) < 0.42f ? ahead : float.PositiveInfinity;
        }

        /// <summary>İlerleyemeyen yaya: önce kenardan geçer, sonra başka yol seçer, en son kapıya alınır.</summary>
        private void KeepGoing(Pedestrian p, float dt, float moved)
        {
            if (moved > p.Pace * dt * 0.3f)
            {
                p.Stuck = Mathf.Max(0f, p.Stuck - dt * 2f);
                if (p.Stuck <= 0f)
                {
                    p.Replanned = false;
                }

                return;
            }

            var before = p.Stuck;
            p.Stuck += dt;
            var steps = _tuning.stuckSeconds;
            if (before < steps.x && p.Stuck >= steps.x)
            {
                p.Ghost = 1.8f;
            }
            else if (p.Stuck >= steps.y && !p.Replanned)
            {
                var waited = p.Stuck;
                ChooseGoal(p, StartNode(p, p.Position + p.Forward));
                p.Stuck = waited;
                p.Replanned = true;
            }
            else if (p.Stuck >= steps.z)
            {
                PutInside(p, _doors[_random.Next(_doors.Count)]);
                if (p.Partner != null)
                {
                    PutInside(p.Partner, p.Goal.Node, p.Position, p.Height);
                }
            }
        }

        /// <summary>Oyuncu yayanın içine girerse yaya kenara çekilir (oyuncuyu asla itmez).</summary>
        private void MakeRoom(Pedestrian p, IReadOnlyList<RoadPerson> others)
        {
            foreach (var other in others)
            {
                var away = p.Position - other.Position;
                var d = away.magnitude;
                if (d >= PushRadius)
                {
                    continue;
                }

                var dir = d > 0.01f ? away / d : new Vector2(p.Forward.y, -p.Forward.x);
                var pushed = p.Position + dir * Mathf.Min(PushRadius - d, 0.05f);
                if (IsWalkable(p, pushed))
                {
                    p.Position = pushed;
                }
            }
        }

        private bool IsWalkable(Pedestrian p, Vector2 at)
        {
            if (p.State != PedestrianState.Walk || p.Leg <= 0 || p.Leg >= p.Route.Count)
            {
                return (at - _graph.Nodes[p.Goal.Node].Point).sqrMagnitude < 2.2f;
            }

            var a = _graph.Nodes[p.Route[p.Leg - 1]].Point;
            var b = _graph.Nodes[p.Route[p.Leg]].Point;
            var along = (b - a).normalized;
            var offset = at - a;
            return Mathf.Abs(offset.x * along.y - offset.y * along.x) <= _graph.LinkBetween(p.Route[p.Leg - 1], p.Route[p.Leg]).Half + 0.2f;
        }

        private void Glance(Pedestrian p, IReadOnlyList<Vector2> watchers)
        {
            if (p.State == PedestrianState.Chat || p.State == PedestrianState.Startled || p.Fleeing)
            {
                return;
            }

            if (p.GazeTimer <= 0f && p.Gaze.HasValue)
            {
                p.Gaze = null;
                p.GazeTimer = _tuning.gazePause * Range(0.7f, 1.3f);
                return;
            }

            if (p.Gaze.HasValue && p.GazeTimer > 0f)
            {
                // Bakarken oyuncuyu izler.
                foreach (var watcher in watchers)
                {
                    if ((watcher - p.Gaze.Value).sqrMagnitude < 1f)
                    {
                        p.Gaze = watcher;
                    }
                }

                return;
            }

            if (p.GazeTimer > 0f)
            {
                return;
            }

            foreach (var watcher in watchers)
            {
                var offset = watcher - p.Position;
                if (offset.sqrMagnitude < _tuning.gazeDistance * _tuning.gazeDistance && Vector2.Dot(offset.normalized, p.Forward) > 0.1f)
                {
                    p.Gaze = watcher;
                    p.GazeTimer = _tuning.gazeSeconds * Range(0.7f, 1.3f);
                    return;
                }
            }
        }

        // ---- Hareket ----

        private float MoveTo(Pedestrian p, Vector2 target, float speed, float dt)
        {
            var offset = target - p.Position;
            var distance = offset.magnitude;
            var wanted = distance > 0.001f ? offset / distance * Mathf.Min(speed, distance / Mathf.Max(dt, 0.001f)) : Vector2.zero;
            p.Velocity = Vector2.MoveTowards(p.Velocity, wanted, _tuning.acceleration * (p.Fleeing ? 2f : 1f) * dt);
            var step = p.Velocity * dt;
            p.Position += step;
            if (p.Velocity.sqrMagnitude > 0.02f)
            {
                p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, Bearing(p.Velocity, p.Yaw), _tuning.turnSpeed * dt);
            }

            return step.magnitude;
        }

        private void Stand(Pedestrian p, float dt, float yaw)
        {
            p.Velocity = Vector2.MoveTowards(p.Velocity, Vector2.zero, _tuning.acceleration * 1.5f * dt);
            p.Position += p.Velocity * dt;
            p.Yaw = Mathf.MoveTowardsAngle(p.Yaw, yaw, _tuning.turnSpeed * 0.7f * dt);
        }

        private static float Bearing(Vector2 direction, float fallback) =>
            direction.sqrMagnitude < 1e-6f ? fallback : Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;

        private static Vector2 Direction(float yaw) => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad));

        private float Range(Vector2 range) => Range(range.x, range.y);

        private float Range(float min, float max) => min + (max - min) * (float)_random.NextDouble();
    }
}
