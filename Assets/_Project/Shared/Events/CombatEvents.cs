namespace MrWashee.Shared
{
    /// <summary>Kavganın olduğu taraf (docs/13 "Şüpheye etkisi": çamaşırhane sokaktan görünür, gazino gizli).</summary>
    public enum BrawlArea
    {
        /// <summary>Çamaşırhane (ön taraf, sokaktan görünür).</summary>
        Laundromat = 0,
        /// <summary>Perdenin arkası: gazino.</summary>
        Casino = 1,
        /// <summary>Kapının dışı, sokak.</summary>
        Street = 2,
    }

    /// <summary><see cref="BrawlArea"/> ile olaylardaki metin yer id'si (<see cref="BrawlHappened.LocationId"/>) arasında çeviri.</summary>
    public static class BrawlAreas
    {
        public const string LaundromatId = "laundromat";
        public const string CasinoId = "casino";
        public const string StreetId = "street";

        public static string ToLocationId(BrawlArea area)
        {
            switch (area)
            {
                case BrawlArea.Casino:
                    return CasinoId;
                case BrawlArea.Street:
                    return StreetId;
                default:
                    return LaundromatId;
            }
        }

        /// <summary><see cref="ThrownOut.NpcId"/> için kimlik: tip ve id birlikte (ör. <c>gang_5</c>, <c>persistent_12</c>).</summary>
        public static string NpcKey(string typeId, int id) => (string.IsNullOrEmpty(typeId) ? "npc" : typeId) + "_" + id;
    }
}
