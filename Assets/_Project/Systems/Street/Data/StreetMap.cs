using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>
    /// Sokağın yolları: şeritler, geçitler, kaldırım ağı, banklar, görüşü kesen binalar. Kaynağı
    /// <c>street_layout.json</c>; elle değil "Canlı Sokak" kurulumuyla güncellenir.
    /// </summary>
    public sealed class StreetMap : ScriptableObject
    {
        [SerializeField] private LaneSpec[] _lanes = new LaneSpec[0];
        [SerializeField] private CrossingSpec[] _crossings = new CrossingSpec[0];
        [SerializeField] private WalkNode[] _nodes = new WalkNode[0];
        [SerializeField] private WalkEdge[] _edges = new WalkEdge[0];
        [SerializeField] private WalkSeat[] _seats = new WalkSeat[0];
        [SerializeField] private WalkSpot[] _spots = new WalkSpot[0];
        [SerializeField] private StreetRect[] _blockers = new StreetRect[0];
        [SerializeField] private StreetRect[] _floors = new StreetRect[0];
        [SerializeField] private float _roadHeight = -0.12f;

        /// <summary>Asfaltın yüksekliği (m); kaldırım 0'dadır.</summary>
        public float RoadHeight => _roadHeight;

        public StreetRect[] Blockers => _blockers;

        /// <summary>Basılan zeminler; yayanın ayağı buradan bulunur (<see cref="StreetGround"/>).</summary>
        public StreetRect[] Floors => _floors;

        public void Set(StreetLayout layout)
        {
            _lanes = layout.lanes;
            _crossings = layout.crossings;
            _nodes = layout.nodes;
            _edges = layout.edges;
            _seats = layout.seats;
            _spots = layout.spots;
            _blockers = layout.blockers;
            _floors = layout.floors;
        }

        public StreetSim Build(StreetLifeConfig config, int seed) => new StreetSim(
            new TrafficSim(new LaneNetwork(_lanes, _crossings), config.Traffic, config.Cars, seed),
            new PedestrianSim(new WalkGraph(_nodes, _edges, _crossings), config.Pedestrians, _seats, _spots, seed + 1),
            new SightBlockers(_blockers));
    }
}
