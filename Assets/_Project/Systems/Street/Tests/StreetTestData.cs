using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MrWashee.Street.Tests
{
    /// <summary>Testlerin ortak verisi: küçük elle kurulmuş yol ve gerçek yerleşim dosyası.</summary>
    internal static class StreetTestData
    {
        public const string LayoutPath = "Assets/_Project/Systems/Street/Data/street_layout.json";

        public static readonly List<RoadPerson> Nobody = new List<RoadPerson>();
        public static readonly List<Vector2> NoPlayers = new List<Vector2>();

        public static StreetLayout Layout() => JsonUtility.FromJson<StreetLayout>(File.ReadAllText(LayoutPath));

        public static CarKind[] Kinds() => new[]
        {
            new CarKind { id = "A", length = 4.2f, width = 1.7f },
            new CarKind { id = "B", length = 3.6f, width = 1.6f, rearAxle = -1.05f, frontAxle = 1.1f },
            new CarKind { id = "Bus", length = 5.3f, width = 1.94f, rearAxle = -1.55f, frontAxle = 1.62f, large = true }
        };

        public static LaneSpec Lane(string id, string[] next, params PathCorner[] corners) => new LaneSpec { id = id, next = next, corners = corners };

        /// <summary>100 m düz yol; istenirse ortasında yaya geçidi.</summary>
        public static TrafficSim Straight(TrafficTuning tuning, bool crossing = false) => new TrafficSim(
            new LaneNetwork(new[] { Lane("road", new string[0], new PathCorner(0f, 0f), new PathCorner(100f, 0f)) },
                crossing ? new[] { new CrossingSpec { id = "zebra", x0 = 49f, x1 = 52f, z0 = -3f, z1 = 3f } } : new CrossingSpec[0]),
            tuning, Kinds(), 1);

        /// <summary>Araç doğurmayan ayar: test araçları elle koyar.</summary>
        public static TrafficTuning Manual() => new TrafficTuning { maxCars = 0 };

        public static TrafficSim Traffic(StreetLayout layout, TrafficTuning tuning, int seed) =>
            new TrafficSim(new LaneNetwork(layout.lanes, layout.crossings), tuning, Kinds(), seed);

        public static StreetSim Street(StreetLayout layout, TrafficTuning traffic, PedestrianTuning people, int seed) => new StreetSim(
            Traffic(layout, traffic, seed),
            new PedestrianSim(new WalkGraph(layout.nodes, layout.edges, layout.crossings), people, layout.seats, layout.spots, seed + 1),
            new SightBlockers(layout.blockers));
    }
}
