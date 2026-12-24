using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>Araç tipi: ölçüler modelden, sıklık ayardan.</summary>
    [Serializable]
    public sealed class CarKind
    {
        public string id = string.Empty;
        [Min(1f)] public float length = 4.2f;
        [Min(0.5f)] public float width = 1.7f;

        [Tooltip("Dingillerin gövde ortasına uzaklığı (m); arka eksi.")]
        public float rearAxle = -1.25f;
        public float frontAxle = 1.25f;
        [Min(0.1f)] public float wheelRadius = 0.33f;

        [Tooltip("Dar sokağa ve dar dönüşe girmez.")]
        public bool large;

        [Min(0f)] public float weight = 1f;
    }

    /// <summary>Yol trafiğinin sayıları.</summary>
    [Serializable]
    public sealed class TrafficTuning
    {
        [Tooltip("Aynı anda hareketli araç.")]
        [Range(0, 8)] public int maxCars = 6;

        [Tooltip("İki doğuş arası (sn): en az, en çok.")]
        public Vector2 spawnSeconds = new Vector2(3f, 8f);

        public DrivingTuning driving = new DrivingTuning();
        public SignalTuning signals = new SignalTuning();

        [Tooltip("İnsanın önünde bırakılan boşluk (m).")]
        [Min(0.3f)] public float personGap = 1.6f;

        [Tooltip("Aracın yanından geçen insana bırakılan pay (m).")]
        [Min(0f)] public float personSideGap = 0.35f;

        [Tooltip("Yürüyen insanın kaç sn sonraki yerine de bakılır.")]
        [Min(0f)] public float personLookahead = 0.7f;

        [Tooltip("Yaya geçidinin ne kadar gerisinde durulur (m).")]
        [Min(0f)] public float crossingGap = 0.9f;

        [Tooltip("Bekleyen biri bu süre geçit başında kalıp geçmezse artık yol verilmez (sn).")]
        [Min(1f)] public float loiterSeconds = 9f;

        [Tooltip("Karşıdan gelene yol verirken aranan boşluk (sn).")]
        [Min(0.5f)] public float yieldSeconds = 4.5f;

        [Tooltip("Önü boş olduğu halde bu kadar bekleyen araç, yol verme kurallarını kısa süre atlar (sn).")]
        [Min(2f)] public float stuckSeconds = 14f;
    }

    /// <summary>Yoldaki ya da kaldırımdaki insan: oyuncu, NPC, yaya.</summary>
    public readonly struct RoadPerson
    {
        public readonly Vector2 Position;
        public readonly Vector2 Velocity;
        public readonly float Radius;

        public RoadPerson(Vector2 position, Vector2 velocity, float radius)
        {
            Position = position;
            Velocity = velocity;
            Radius = radius;
        }
    }

    /// <summary>Hareketli araç. <see cref="S"/> gövde ortasının şeritteki yeridir.</summary>
    public sealed class Car
    {
        public int Id;
        public int KindIndex;
        public CarKind Kind;
        public Lane Lane;
        public Lane Previous;
        public Lane Next;
        public float S;
        public float Speed;
        public float Acceleration;
        public float Pace = 1f;

        /// <summary>Gidilen toplam yol (m): teker dönüşü.</summary>
        public float Travelled;

        /// <summary>Durduğu süre (sn).</summary>
        public float Stopped;

        /// <summary>Yol verme kurallarını atladığı kalan süre (sn).</summary>
        public float Bold;

        public bool Braking => Acceleration < -0.35f || Speed < 0.12f;

        internal float Room;

        /// <summary>Gövde ortasından ileri/geri noktası; şerit sınırlarını aşar.</summary>
        public Vector2 PointAt(float offset)
        {
            var s = S + offset;
            if (s < 0f && Previous != null)
            {
                return Previous.Path.Point(Previous.Length + s);
            }

            if (s > Lane.Length && Next != null)
            {
                s -= Lane.Length;
                return s > Next.Length && Next.Next.Length > 0 ? Next.Path.Point(Next.Length) + Next.Path.Direction(Next.Length) * (s - Next.Length) : Next.Path.Point(s);
            }

            return Lane.Path.Point(s);
        }

        public Vector2 DirectionAt(float offset)
        {
            var s = S + offset;
            if (s < 0f && Previous != null)
            {
                return Previous.Path.Direction(Previous.Length + s);
            }

            return s > Lane.Length && Next != null ? Next.Path.Direction(s - Lane.Length) : Lane.Path.Direction(s);
        }

        /// <summary>Gövdenin yönü: iki dingil de çizginin üstünde.</summary>
        public Vector2 Heading => (PointAt(Kind.frontAxle) - PointAt(Kind.rearAxle)).normalized;

        public Vector2 Position
        {
            get
            {
                var rear = PointAt(Kind.rearAxle);
                return rear + (PointAt(Kind.frontAxle) - rear).normalized * -Kind.rearAxle;
            }
        }
    }

    /// <summary>
    /// Trafik (#191): şeritte gider, öndekine ve insana göre yavaşlar, ışıkta ve yaya geçidinde durur, kavşakta sıra verir.
    /// Görünüş sistemi: her makinede yerel, oyun durumuna karışmaz.
    /// </summary>
    public sealed class TrafficSim
    {
        private const float LeaderRange = 45f;
        private const float SampleStep = 0.6f;

        private readonly LaneNetwork _network;
        private readonly TrafficTuning _tuning;
        private readonly IReadOnlyList<CarKind> _kinds;
        private readonly System.Random _random;
        private readonly List<Car> _cars = new List<Car>();
        private readonly float[][] _cornerSpeed;
        private readonly float[] _waiting;
        private readonly bool[] _asked;
        private readonly bool[] _occupied;
        private float _nextSpawn;
        private int _lastEntry = -1;
        private int _lastKind = -1;
        private int _ids;

        public TrafficSim(LaneNetwork network, TrafficTuning tuning, IReadOnlyList<CarKind> kinds, int seed)
        {
            _network = network;
            _tuning = tuning;
            _kinds = kinds;
            _random = new System.Random(seed);
            Signals = new SignalPlan(tuning.signals);
            _waiting = new float[network.Crossings.Count];
            _asked = new bool[network.Crossings.Count];
            _occupied = new bool[network.Crossings.Count];
            _cornerSpeed = new float[network.Lanes.Length][];
            foreach (var lane in network.Lanes)
            {
                var speeds = new float[Mathf.CeilToInt(lane.Length) + 1];
                for (var i = 0; i < speeds.Length; i++)
                {
                    speeds[i] = Mathf.Sqrt(tuning.driving.corneringGrip * Mathf.Min(1e4f, lane.Path.Radius(Mathf.Min(i, lane.Length))));
                }

                _cornerSpeed[lane.Index] = speeds;
            }
        }

        public IReadOnlyList<Car> Cars => _cars;

        public SignalPlan Signals { get; }

        public IReadOnlyList<CrossingSpec> Crossings => _network.Crossings;

        /// <summary>Yaya geçide adım atmak istiyor; her adımda yeniden söylenir.</summary>
        public void AskToCross(int crossing) => _asked[crossing] = true;

        /// <summary>Geçide şimdi adım atılırsa hiçbir araç üstüne gelmez mi.</summary>
        public bool IsCrossingClear(int crossing)
        {
            foreach (var car in _cars)
            {
                if (!TryGetCrossing(car, crossing, out var enter, out var exit))
                {
                    continue;
                }

                var front = car.Kind.length * 0.5f;
                if (exit + front < 0f)
                {
                    continue; // Geçti.
                }

                var distance = enter - front;
                if (distance < 0.1f || (car.Speed > 0.4f && distance < CarFollowing.StoppingDistance(_tuning.driving, car.Speed) + 1f))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Araçları elle koyar (test ve ön ısıtma).</summary>
        public Car Add(int kind, int lane, float s, float speed, int next = -1)
        {
            var car = new Car
            {
                Id = _ids++,
                KindIndex = kind,
                Kind = _kinds[kind],
                S = s,
                Speed = speed,
                Pace = 1f + ((float)_random.NextDouble() * 2f - 1f) * _tuning.driving.speedSpread
            };
            Enter(car, _network.Lanes[lane]);
            if (next >= 0)
            {
                car.Next = _network.Lanes[next];
            }

            _cars.Add(car);
            return car;
        }

        /// <param name="hidden">Bu noktada (yarıçap) doğan araç oyuncudan gizli mi.</param>
        public void Step(float dt, IReadOnlyList<RoadPerson> people, Func<Vector2, float, bool> hidden)
        {
            Signals.Tick(dt);
            TickCrossings(dt, people);
            TickSpawn(dt, hidden);
            foreach (var car in _cars)
            {
                Decide(car, people);
            }

            for (var i = _cars.Count - 1; i >= 0; i--)
            {
                if (!Move(_cars[i], dt))
                {
                    _cars.RemoveAt(i);
                }
            }
        }

        private void TickCrossings(float dt, IReadOnlyList<RoadPerson> people)
        {
            for (var c = 0; c < _waiting.Length; c++)
            {
                _occupied[c] = false;
                foreach (var person in people)
                {
                    _occupied[c] |= _network.Crossings[c].Contains(person.Position, 0.05f);
                }

                _waiting[c] = _asked[c] ? _waiting[c] + dt : 0f;
                _asked[c] = false;
            }
        }

        private bool MustYieldTo(int crossing) => _occupied[crossing] || (_waiting[crossing] > 0f && _waiting[crossing] < _tuning.loiterSeconds);

        private void TickSpawn(float dt, Func<Vector2, float, bool> hidden)
        {
            _nextSpawn -= dt;
            if (_nextSpawn > 0f || _cars.Count >= _tuning.maxCars || _kinds.Count == 0)
            {
                return;
            }

            _nextSpawn = 0.5f; // Yer yoksa az sonra yeniden dener.
            var entry = PickEntry();
            if (entry == null)
            {
                return;
            }

            var kind = PickKind(entry.Spec.narrow);
            if (kind < 0)
            {
                return;
            }

            var length = _kinds[kind].length;
            var s = length * 0.5f;
            foreach (var car in _cars)
            {
                if (car.Lane == entry && car.S - car.Kind.length * 0.5f < length + _tuning.driving.standGap * 4f)
                {
                    return;
                }
            }

            if (hidden != null && !hidden(entry.Path.Point(s), length * 0.5f))
            {
                return;
            }

            _nextSpawn = Mathf.Lerp(_tuning.spawnSeconds.x, _tuning.spawnSeconds.y, (float)_random.NextDouble());
            _lastEntry = entry.Index;
            _lastKind = kind;
            Add(kind, entry.Index, s, _tuning.driving.cruiseSpeed * 0.8f);
        }

        private Lane PickEntry()
        {
            var total = 0f;
            foreach (var lane in _network.Lanes)
            {
                total += lane.IsEntry && lane.Index != _lastEntry ? lane.Spec.weight : 0f;
            }

            var roll = (float)_random.NextDouble() * total;
            foreach (var lane in _network.Lanes)
            {
                if (!lane.IsEntry || lane.Index == _lastEntry)
                {
                    continue;
                }

                roll -= lane.Spec.weight;
                if (roll <= 0f)
                {
                    return lane;
                }
            }

            return _lastEntry >= 0 ? _network.Lanes[_lastEntry] : null;
        }

        private int PickKind(bool narrow)
        {
            var total = 0f;
            for (var i = 0; i < _kinds.Count; i++)
            {
                total += Fits(i, narrow) ? _kinds[i].weight : 0f;
            }

            var roll = (float)_random.NextDouble() * total;
            for (var i = 0; i < _kinds.Count; i++)
            {
                if (!Fits(i, narrow))
                {
                    continue;
                }

                roll -= _kinds[i].weight;
                if (roll <= 0f)
                {
                    return i;
                }
            }

            return -1;
        }

        private bool Fits(int kind, bool narrow) => (kind != _lastKind || _kinds.Count == 1) && !(narrow && _kinds[kind].large) && _kinds[kind].weight > 0f;

        private void Enter(Car car, Lane lane)
        {
            car.Previous = car.Lane;
            car.Lane = lane;
            car.Next = null;
            var total = 0f;
            foreach (var next in lane.Next)
            {
                total += Allowed(car, next) ? _network.Lanes[next].Spec.weight : 0f;
            }

            var roll = (float)_random.NextDouble() * total;
            foreach (var next in lane.Next)
            {
                if (!Allowed(car, next))
                {
                    continue;
                }

                roll -= _network.Lanes[next].Spec.weight;
                car.Next = _network.Lanes[next];
                if (roll <= 0f)
                {
                    break;
                }
            }
        }

        private bool Allowed(Car car, int lane) => !(car.Kind.large && _network.Lanes[lane].Spec.narrow);

        // ---- Karar ----

        private void Decide(Car car, IReadOnlyList<RoadPerson> people)
        {
            var driving = _tuning.driving;
            var front = car.Kind.length * 0.5f;
            var wanted = Mathf.Min(driving.cruiseSpeed * car.Pace, CornerLimit(car));
            var gap = LeaderGap(car, out var leaderSpeed);
            car.Room = Mathf.Max(0f, gap - 0.4f);
            var a = CarFollowing.Acceleration(driving, car.Speed, wanted, gap, leaderSpeed);
            var free = a;

            // Işık ve kavşak
            var line = car.Lane.Length - 0.35f - car.S - front;
            if (car.Next != null && car.Next.IsConnector && line > -0.4f)
            {
                var color = Signals.Color(car.Lane.Spec.signal);
                var tooLate = color == SignalColor.Amber && line < CarFollowing.StoppingDistance(driving, car.Speed) * 0.85f;
                if ((color != SignalColor.Green && !tooLate) || !MayEnter(car, car.Next))
                {
                    a = Mathf.Min(a, CarFollowing.StopAt(driving, car.Speed, line));
                    car.Room = Mathf.Min(car.Room, Mathf.Max(0f, line + 0.3f));
                }
            }

            // Yaya geçitleri: bu şeritteki ve sıradaki
            a = Mathf.Min(a, CrossingStop(car, car.Lane, 0f, gap, leaderSpeed));
            if (car.Next != null)
            {
                a = Mathf.Min(a, CrossingStop(car, car.Next, car.Lane.Length, gap, leaderSpeed));
            }

            var person = PersonGap(car, people);
            var blocked = person < float.PositiveInfinity || gap < driving.standGap * 1.6f;
            if (person < float.PositiveInfinity)
            {
                a = Mathf.Min(a, CarFollowing.StopAt(driving, car.Speed, person - _tuning.personGap));
                car.Room = Mathf.Min(car.Room, Mathf.Max(0f, person - 0.5f));
            }

            car.Acceleration = a;
            // Önü boş, ışık yeşil, ama yine de duruyor: kural kilidi. Işık beklemek sayılmaz.
            var green = car.Next == null || !car.Next.IsConnector || Signals.Color(car.Lane.Spec.signal) == SignalColor.Green;
            car.Stopped = car.Speed < 0.1f && !blocked && green && free > 0f ? car.Stopped : 0f;
        }

        private float CornerLimit(Car car)
        {
            var limit = float.PositiveInfinity;
            for (var d = 0f; d <= 14f; d += 1f)
            {
                var s = car.S + car.Kind.frontAxle + d;
                var lane = car.Lane;
                if (s > lane.Length)
                {
                    if (car.Next == null)
                    {
                        break;
                    }

                    s -= lane.Length;
                    lane = car.Next;
                }

                var speeds = _cornerSpeed[lane.Index];
                var corner = speeds[Mathf.Clamp(Mathf.RoundToInt(s), 0, speeds.Length - 1)];
                limit = Mathf.Min(limit, Mathf.Sqrt(corner * corner + 1.6f * _tuning.driving.comfortBrake * d));
            }

            return limit;
        }

        private float LeaderGap(Car car, out float leaderSpeed)
        {
            var best = float.PositiveInfinity;
            leaderSpeed = 0f;
            foreach (var other in _cars)
            {
                if (other == car || !TryGetDistance(car, other, out var distance) || distance > LeaderRange)
                {
                    continue;
                }

                var gap = distance - (car.Kind.length + other.Kind.length) * 0.5f;
                if (gap < best)
                {
                    best = gap;
                    leaderSpeed = other.Speed;
                }
            }

            return best;
        }

        /// <summary>Öteki araç bu aracın yolunda önünde mi, ne kadar.</summary>
        private static bool TryGetDistance(Car car, Car other, out float distance)
        {
            distance = 0f;
            if (other.Lane == car.Lane)
            {
                distance = other.S - car.S;
                return distance > 0f || (distance == 0f && other.Id < car.Id);
            }

            var offset = car.Lane.Length - car.S;
            for (var lane = car.Next; lane != null; lane = lane.IsConnector ? lane.Following : null)
            {
                if (other.Lane == lane)
                {
                    distance = offset + other.S;
                    return true;
                }

                offset += lane.Length;
            }

            // Aynı yerden başka kola dönenin kuyruğu hâlâ önümde.
            if (car.Next != null && other.Previous == car.Lane && other.S - other.Kind.length * 0.5f < 2.5f)
            {
                distance = car.Lane.Length - car.S + other.S;
                return true;
            }

            return false;
        }

        private bool MayEnter(Car car, Lane connector)
        {
            foreach (var other in _cars)
            {
                if (other == car)
                {
                    continue;
                }

                foreach (var conflict in connector.Conflicts)
                {
                    if (other.Lane.Index == conflict ||
                        (other.Previous != null && other.Previous.Index == conflict && other.S - other.Kind.length * 0.5f < 0.5f))
                    {
                        return false;
                    }

                    // Burnu çizgiyi geçmiş, ortası henüz önceki şeritte: kavşakta sayılır.
                    if (other.Next != null && other.Next.Index == conflict && other.S + other.Kind.length * 0.5f > other.Lane.Length + 0.1f)
                    {
                        return false;
                    }
                }

                if (car.Bold > 0f)
                {
                    continue;
                }

                foreach (var priority in connector.Yields)
                {
                    if (other.Next == null || other.Next.Index != priority || Signals.Color(other.Lane.Spec.signal) == SignalColor.Red)
                    {
                        continue;
                    }

                    var distance = other.Lane.Length - other.S - other.Kind.length * 0.5f;
                    if (distance < Mathf.Max(8f, other.Speed * _tuning.yieldSeconds))
                    {
                        return false;
                    }
                }

                // Çıkış doluysa kavşağı kapatma.
                if (other.Lane == connector.Following && other.Speed < 1.5f &&
                    other.S - other.Kind.length * 0.5f < car.Kind.length + 1f)
                {
                    return false;
                }
            }

            return true;
        }

        private float CrossingStop(Car car, Lane lane, float offset, float gap, float leaderSpeed)
        {
            var result = float.PositiveInfinity;
            var front = car.S + car.Kind.length * 0.5f;
            foreach (var crossing in lane.Crossings)
            {
                var distance = offset + crossing.Enter - _tuning.crossingGap - front;
                if (distance < -0.35f)
                {
                    continue; // Zaten üstünde: durmaz, geçer.
                }

                var claimed = _occupied[crossing.Crossing] || (MustYieldTo(crossing.Crossing) && car.Bold <= 0f);
                var after = offset + crossing.Exit - front;
                var blocks = car.Bold <= 0f && leaderSpeed < 1f && gap < after + car.Kind.length + 0.6f && gap > distance;
                if (!claimed && !blocks)
                {
                    continue;
                }

                if (distance < car.Speed * car.Speed / (2f * _tuning.driving.hardBrake * 0.6f))
                {
                    continue; // Artık duramaz; yaya da boşluğu beklediği için çıkmamıştır.
                }

                result = Mathf.Min(result, CarFollowing.StopAt(_tuning.driving, car.Speed, distance));
                car.Room = Mathf.Min(car.Room, Mathf.Max(0f, distance + 0.3f));
            }

            return result;
        }

        private bool TryGetCrossing(Car car, int crossing, out float enter, out float exit)
        {
            foreach (var c in car.Lane.Crossings)
            {
                if (c.Crossing == crossing)
                {
                    enter = c.Enter - car.S;
                    exit = c.Exit - car.S;
                    return true;
                }
            }

            if (car.Next != null)
            {
                foreach (var c in car.Next.Crossings)
                {
                    if (c.Crossing == crossing)
                    {
                        enter = car.Lane.Length + c.Enter - car.S;
                        exit = car.Lane.Length + c.Exit - car.S;
                        return true;
                    }
                }
            }

            if (car.Previous != null)
            {
                foreach (var c in car.Previous.Crossings)
                {
                    if (c.Crossing == crossing)
                    {
                        enter = c.Enter - car.Previous.Length - car.S;
                        exit = c.Exit - car.Previous.Length - car.S;
                        return true;
                    }
                }
            }

            enter = exit = 0f;
            return false;
        }

        /// <summary>Aracın burnundan yolundaki en yakın insana (m); yoksa sonsuz. Gövdenin içindeki için 0.</summary>
        private float PersonGap(Car car, IReadOnlyList<RoadPerson> people)
        {
            var front = car.Kind.length * 0.5f;
            var range = front + CarFollowing.StoppingDistance(_tuning.driving, car.Speed) + _tuning.personGap + 2f;
            var center = car.PointAt(0f);
            var best = float.PositiveInfinity;
            foreach (var person in people)
            {
                var reach = range + 1.5f;
                if ((person.Position - center).sqrMagnitude > reach * reach)
                {
                    continue;
                }

                var ahead = person.Position + person.Velocity * _tuning.personLookahead;
                for (var d = -front; d <= range; d += SampleStep)
                {
                    var p = car.PointAt(d);
                    var inside = d <= front;
                    var side = car.Kind.width * 0.5f + person.Radius + (inside ? -0.1f : _tuning.personSideGap);
                    var along = car.DirectionAt(d);
                    if (InStrip(person.Position - p, along, side) || (!inside && InStrip(ahead - p, along, side)))
                    {
                        best = Mathf.Min(best, inside ? 0f : d - front - person.Radius);
                        break;
                    }
                }
            }

            return Mathf.Max(0f, best);
        }

        private static bool InStrip(Vector2 offset, Vector2 along, float side) =>
            Mathf.Abs(Vector2.Dot(offset, along)) <= SampleStep * 0.5f + 0.01f &&
            Mathf.Abs(offset.x * along.y - offset.y * along.x) <= side;

        // ---- Hareket ----

        private bool Move(Car car, float dt)
        {
            var speed = Mathf.Max(0f, car.Speed + car.Acceleration * dt);
            var step = Mathf.Min(speed * dt, car.Room);
            car.Speed = dt > 0f ? step / dt : speed;
            car.S += step;
            car.Travelled += step;
            car.Bold = Mathf.Max(0f, car.Bold - dt);
            if (car.Speed < 0.1f)
            {
                car.Stopped += dt;
                if (car.Stopped > _tuning.stuckSeconds)
                {
                    car.Stopped = 0f;
                    car.Bold = 3f;
                }
            }

            if (car.S <= car.Lane.Length)
            {
                return car.Lane.IsExit ? car.S + car.Kind.length * 0.5f < car.Lane.Length : true;
            }

            if (car.Next == null)
            {
                return false;
            }

            var next = car.Next;
            car.S -= car.Lane.Length;
            Enter(car, next);
            return true;
        }
    }
}
