namespace MrWashee.Shared
{
    /// <summary>
    /// Müşteri türlerinin sabit metin id'leri (<c>CustomerTypeDefinition._id</c>, docs/11). Olaylardaki
    /// <c>TypeId</c> bunlardan biridir. Kayıtta ve ağda bu metin durur; değiştirme.
    /// </summary>
    public static class CustomerTypeIds
    {
        /// <summary>Çamaşır müşterisi.</summary>
        public const string Laundry = "laundry";

        /// <summary>Eski müşteri (şifreyi bilir, gazinoya gelir).</summary>
        public const string Regular = "regular";

        /// <summary>Şifresiz ısrarcı.</summary>
        public const string Persistent = "persistent";

        /// <summary>Obur misafir (şifreyi bilir; az oynar, sürekli yer içer). Öneri, #159.</summary>
        public const string Glutton = "glutton";

        /// <summary>Düğünden gelen (şifreyi bilir). Rastgele olay, docs/30, öneri.</summary>
        public const string Wedding = "wedding";

        /// <summary>Ünlü konuk (şifreyi bilir; masası çok kazandırır). Rastgele olay, docs/30, öneri.</summary>
        public const string Celebrity = "celebrity";

        /// <summary>Sivil polis.</summary>
        public const string Cop = "cop";
    }
}
