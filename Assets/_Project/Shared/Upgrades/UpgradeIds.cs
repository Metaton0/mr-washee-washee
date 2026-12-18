namespace MrWashee.Shared
{
    /// <summary>
    /// Geliştirmelerin sabit metin id'leri (kayıtta bunlar durur, docs/19). Bir kez yayına çıkan id değişmez.
    /// </summary>
    public static class UpgradeIds
    {
        /// <summary>3. masa (docs/10).</summary>
        public const string CasinoTable3 = "table_3";

        /// <summary>CCTV: 3 kamera + monitör (docs/10, docs/11).</summary>
        public const string Cctv = "cctv";

        /// <summary>Dekor: lamba (docs/10 "Dekor parçası").</summary>
        public const string DecorLamp = "decor_lamp";

        /// <summary>Dekor: halı.</summary>
        public const string DecorRug = "decor_rug";

        /// <summary>Dekor: tablo.</summary>
        public const string DecorPainting = "decor_painting";
    }
}
