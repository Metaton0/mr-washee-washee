using System;

namespace MrWashee.Upgrades
{
    /// <summary>Build modunda yerleşebilen eşya (düz C#). Fiyat: satışta geri ödemenin tabanı (alış fiyatı).</summary>
    public sealed class BuildItemSpec
    {
        public string Id { get; }
        public int Price { get; }

        /// <summary>Döndürülmemiş haliyle kapladığı hücre (x).</summary>
        public int Width { get; }

        /// <summary>Döndürülmemiş haliyle kapladığı hücre (z).</summary>
        public int Depth { get; }

        public BuildItemSpec(string id, int price, int width, int depth)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Eşya id'si boş olamaz.", nameof(id));
            }

            Id = id;
            Price = Math.Max(0, price);
            Width = Math.Max(1, width);
            Depth = Math.Max(1, depth);
        }

        /// <summary>90°'lik <paramref name="rotation"/> adımıyla, <paramref name="x"/>,<paramref name="z"/> köşesinden kapladığı hücreler.</summary>
        public CellRect Footprint(int x, int z, int rotation)
        {
            var turned = (rotation & 1) == 1;
            return new CellRect(x, z, x + (turned ? Depth : Width), z + (turned ? Width : Depth));
        }
    }

    /// <summary>Duvar yıkınca açılan oda (düz C#). Sırayla açılır: listede öncekiler açılmadan sonraki açılmaz.</summary>
    public sealed class RoomSpec
    {
        public string Id { get; }

        /// <summary>Temiz para (docs/10 Faz 2).</summary>
        public int Price { get; }

        /// <summary>Bu günün sonundan itibaren açılabilir.</summary>
        public int UnlockDay { get; }

        /// <summary>Oda açılınca yerleşime açılan hücreler.</summary>
        public CellRect Area { get; }

        public RoomSpec(string id, int price, int unlockDay, CellRect area)
        {
            if (string.IsNullOrEmpty(id))
            {
                throw new ArgumentException("Oda id'si boş olamaz.", nameof(id));
            }

            Id = id;
            Price = Math.Max(0, price);
            UnlockDay = Math.Max(1, unlockDay);
            Area = area;
        }
    }

    /// <summary>Yerleşmiş bir eşya. Kayıtta eşya id'si + hücre + dönüş durur (docs/26 §3).</summary>
    public readonly struct BuildPlacement
    {
        public int Id { get; }
        public string ItemId { get; }
        public int X { get; }
        public int Z { get; }

        /// <summary>0-3, 90°'lik adım.</summary>
        public int Rotation { get; }

        public BuildPlacement(int id, string itemId, int x, int z, int rotation)
        {
            Id = id;
            ItemId = itemId ?? string.Empty;
            X = x;
            Z = z;
            Rotation = ((rotation % 4) + 4) % 4;
        }
    }

    /// <summary>Build kuralları (sayılar <c>BuildConfig</c>'ten).</summary>
    public sealed class BuildRules
    {
        public float CellSize { get; }

        /// <summary>Satışta alış fiyatının geri gelen oranı (0,5 = %50, temiz).</summary>
        public float SellRefundRatio { get; }

        public BuildRules(float cellSize, float sellRefundRatio)
        {
            CellSize = cellSize > 0f ? cellSize : 0.5f;
            SellRefundRatio = Math.Max(0f, Math.Min(1f, sellRefundRatio));
        }

        public int RefundFor(int price) => (int)Math.Floor(Math.Max(0, price) * SellRefundRatio);
    }

    /// <summary>Hücrelerde gridin bilmediği engel var mı (masa, makine, tezgah…)? Runtime fizikle bakar; testte sahte.</summary>
    public interface IBuildObstacles
    {
        bool IsBlocked(CellRect cells, int ignorePlacementId);
    }

    public enum BuildResult
    {
        Ok,
        Closed,
        UnknownItem,
        NotInInventory,
        UnknownPlacement,
        OutOfArea,
        KeepClear,
        Occupied,
        Obstructed
    }

    public enum RoomResult
    {
        Ok,
        Closed,
        UnknownRoom,
        AlreadyOpen,
        Locked,
        PreviousRoomFirst,
        NotEnoughMoney
    }
}
