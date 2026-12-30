namespace MrWashee.Shared
{
    /// <summary>
    /// Depodaki sarf malzemesi (docs/26 "Sarf malzemeleri", öneri). <c>Orders</c> uygular; <c>Bar</c>, <c>Machines</c> ve
    /// <c>Tables</c> kullanır. Malzeme ek kazançtır: yokken iş eskisi gibi yürür. Yalnızca host kullanır.
    /// </summary>
    public interface ISupplies
    {
        /// <summary>En fazla <paramref name="amount"/> kullanım harcar; gerçekten harcanan kullanımı döner (stok yoksa 0).</summary>
        int Use(string supplyId, int amount);
    }

    /// <summary>Sarf malzemelerinin sabit id'leri (sipariş kataloğu ve kayıt bunları kullanır, docs/19).</summary>
    public static class SupplyIds
    {
        /// <summary>İçki kasası: bir kullanım = bir içki.</summary>
        public const string DrinksCrate = "drinks_crate";

        /// <summary>Deterjan: bir kullanım = bir müşteri yıkaması.</summary>
        public const string Detergent = "detergent";

        /// <summary>Çip takımı: bir kullanım = bir müşterinin masada oynadığı bir el (ödeme aralığı).</summary>
        public const string ChipSet = "chip_set";
    }
}
