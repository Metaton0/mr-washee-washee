using System;

namespace MrWashee.Street
{
    /// <summary>Yerleştirilen model. Blender önizlemesi ile Unity kurulumu aynı dosyayı okur.</summary>
    [Serializable]
    public sealed class StreetPiece
    {
        public string model = string.Empty;
        public float x;
        public float y;
        public float z;
        public float yaw;
        public float scaleX = 1f;
        public bool shadow;

        /// <summary>0'dan büyükse bu boyda kutu collider'ı (modelin kendi yönünde).</summary>
        public float solidW;
        public float solidH;
        public float solidD;
    }

    [Serializable]
    public sealed class ParkedCar
    {
        public string vehicle = string.Empty;
        public string paint = string.Empty;
        public float x;
        public float z;
        public float yaw;
    }

    [Serializable]
    public sealed class SignalHead
    {
        public float x;
        public float z;
        public float yaw;
        public string signal = string.Empty;
    }

    /// <summary><c>Data/street_layout.json</c>: mahallenin tek yerleşim kaynağı.</summary>
    [Serializable]
    public sealed class StreetLayout
    {
        public StreetPiece[] pieces = new StreetPiece[0];
        public ParkedCar[] parked = new ParkedCar[0];
        public SignalHead[] lights = new SignalHead[0];
        public LaneSpec[] lanes = new LaneSpec[0];
        public CrossingSpec[] crossings = new CrossingSpec[0];
        public WalkNode[] nodes = new WalkNode[0];
        public WalkEdge[] edges = new WalkEdge[0];
        public WalkSeat[] seats = new WalkSeat[0];
        public WalkSpot[] spots = new WalkSpot[0];

        /// <summary>Yürünen zeminler (collider).</summary>
        public StreetRect[] floors = new StreetRect[0];

        /// <summary>Oyuncu sınırları: bina, bariyer, pano hizası (collider).</summary>
        public StreetRect[] walls = new StreetRect[0];

        /// <summary>Görüşü kesen binalar: araç bunların ardında doğar.</summary>
        public StreetRect[] blockers = new StreetRect[0];
    }
}
