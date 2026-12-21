using System;

namespace MrWashee.Upgrades
{
    /// <summary>Grid hücrelerinden dikdörtgen (build modu, docs/26 §3). <c>Max</c> değerleri dahil değildir.</summary>
    public readonly struct CellRect : IEquatable<CellRect>
    {
        public int MinX { get; }
        public int MinZ { get; }
        public int MaxX { get; }
        public int MaxZ { get; }

        public CellRect(int minX, int minZ, int maxX, int maxZ)
        {
            MinX = Math.Min(minX, maxX);
            MinZ = Math.Min(minZ, maxZ);
            MaxX = Math.Max(minX, maxX);
            MaxZ = Math.Max(minZ, maxZ);
        }

        public int Width => MaxX - MinX;
        public int Depth => MaxZ - MinZ;
        public bool IsEmpty => Width <= 0 || Depth <= 0;

        /// <summary>Metre cinsinden dikdörtgenin İÇİNDE kalan hücreler (yerleşim alanı; duvara taşmaz).</summary>
        public static CellRect Inside(float minX, float minZ, float maxX, float maxZ, float cellSize) =>
            new CellRect(Ceil(minX / cellSize), Ceil(minZ / cellSize), Floor(maxX / cellSize), Floor(maxZ / cellSize));

        /// <summary>Metre cinsinden dikdörtgene DOKUNAN tüm hücreler (boş kalacak yol/kapı önü).</summary>
        public static CellRect Touching(float minX, float minZ, float maxX, float maxZ, float cellSize) =>
            new CellRect(Floor(minX / cellSize), Floor(minZ / cellSize), Ceil(maxX / cellSize), Ceil(maxZ / cellSize));

        public bool Contains(CellRect other) =>
            !other.IsEmpty && other.MinX >= MinX && other.MinZ >= MinZ && other.MaxX <= MaxX && other.MaxZ <= MaxZ;

        public bool Overlaps(CellRect other) =>
            !IsEmpty && !other.IsEmpty && other.MinX < MaxX && other.MaxX > MinX && other.MinZ < MaxZ && other.MaxZ > MinZ;

        public bool Equals(CellRect other) =>
            MinX == other.MinX && MinZ == other.MinZ && MaxX == other.MaxX && MaxZ == other.MaxZ;

        public override bool Equals(object obj) => obj is CellRect other && Equals(other);

        public override int GetHashCode() => ((MinX * 397 ^ MinZ) * 397 ^ MaxX) * 397 ^ MaxZ;

        public override string ToString() => $"[{MinX},{MinZ} → {MaxX},{MaxZ})";

        // Kayan nokta hatası: 6/0.5 = 11.999999 → 12 sayılsın.
        private const float Epsilon = 0.001f;

        private static int Ceil(float value) => (int)Math.Ceiling(value - Epsilon);

        private static int Floor(float value) => (int)Math.Floor(value + Epsilon);
    }
}
