using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>Trafik ile yayaları birlikte yürütür: yaya geçidinde birbirlerini görürler.</summary>
    public sealed class StreetSim
    {
        private const float PedestrianRadius = 0.28f;

        private readonly List<RoadPerson> _onRoad = new List<RoadPerson>();
        private readonly SightBlockers _sight;

        public StreetSim(TrafficSim traffic, PedestrianSim pedestrians, SightBlockers sight)
        {
            Traffic = traffic;
            Pedestrians = pedestrians;
            _sight = sight;
        }

        public TrafficSim Traffic { get; }

        public PedestrianSim Pedestrians { get; }

        /// <param name="others">Oyuncular ve NPC'ler.</param>
        /// <param name="players">Yayaların dönüp baktığı oyuncular; araç doğarken bunların hepsi gözetilir.</param>
        public void Step(float dt, IReadOnlyList<RoadPerson> others, IReadOnlyList<Vector2> players, Vector2? viewer)
        {
            Pedestrians.Step(dt, others, players, MayCross, viewer);
            _onRoad.Clear();
            foreach (var person in others)
            {
                _onRoad.Add(person);
            }

            foreach (var p in Pedestrians.People)
            {
                if (p.IsVisible && IsOnRoad(p))
                {
                    _onRoad.Add(new RoadPerson(p.Position, p.Velocity, PedestrianRadius));
                }
            }

            Traffic.Step(dt, _onRoad, (at, radius) => IsHidden(at, radius, players, viewer));
        }

        /// <summary>Kimse bakmadan önce sokağı doldurur.</summary>
        public void Warm(float seconds)
        {
            var nobody = new List<RoadPerson>();
            var players = new List<Vector2>();
            for (var t = 0f; t < seconds; t += 0.1f)
            {
                Step(0.1f, nobody, players, null);
            }
        }

        private bool IsOnRoad(Pedestrian p)
        {
            if (p.OnCrossing)
            {
                return true;
            }

            foreach (var crossing in Traffic.Crossings)
            {
                if (crossing.Contains(p.Position))
                {
                    return true;
                }
            }

            return false;
        }

        private bool MayCross(int crossing)
        {
            Traffic.AskToCross(crossing);
            return Traffic.IsCrossingClear(crossing);
        }

        private bool IsHidden(Vector2 at, float radius, IReadOnlyList<Vector2> players, Vector2? viewer)
        {
            if (viewer.HasValue && !_sight.IsHidden(viewer.Value, at, radius))
            {
                return false;
            }

            foreach (var player in players)
            {
                if (!_sight.IsHidden(player, at, radius))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
