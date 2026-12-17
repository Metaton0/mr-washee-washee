namespace MrWashee.Economy
{
    /// <summary>
    /// Gelir/gider kalem kimlikleri (gün sonu hesabı için). Kayıtta ve olaylarda bu sabit metin id'ler durur;
    /// ekranda gösterilen ad yerelleştirme tablosundan gelir (docs/20). Var olan kimlik değiştirilmez.
    /// </summary>
    public static class MoneyCategories
    {
        public const string LaundryFee = "laundry_fee";
        public const string TableIncome = "table_income";
        public const string Drink = "drink";
        public const string Tip = "tip";
        public const string BasketMoney = "basket_money";
        public const string CaughtCheaterBounty = "caught_cheater_bounty";
        public const string UncaughtCheaterPenalty = "uncaught_cheater_penalty";
        public const string GangProtection = "gang_protection";
        public const string PoliceBribe = "police_bribe";
        public const string Upgrade = "upgrade";

        /// <summary>Gün sonu tamir bedeli: o gün kırılan eşyalar (Props, <c>RepairBillReady</c>).</summary>
        public const string Repair = "repair";

        /// <summary>Aklama: kirli para makineye konur (gider), yük bitince temiz olarak döner (gelir). Laundering, #20.</summary>
        public const string Laundering = "laundering";

        /// <summary>Kasiyerin gazinodan çıkan müşterinin fişini nakite çevirmesi (komisyon, kirli). Laundering, #20.</summary>
        public const string CashOut = "cash_out";

        /// <summary>İstemcide host'tan gelen bakiye farkı (gerçek bir kalem değil, yalnızca senkron).</summary>
        public const string Sync = "sync";

        /// <summary>Host'ta kayıttan yükleme: bakiyeler kayıttaki değere getirildi (gerçek bir kalem değil).</summary>
        public const string SaveLoad = "save_load";

        public static readonly string[] All =
        {
            LaundryFee, TableIncome, Drink, Tip, BasketMoney, CaughtCheaterBounty,
            UncaughtCheaterPenalty, GangProtection, PoliceBribe, Upgrade, Repair, Laundering, CashOut, Sync, SaveLoad
        };
    }
}
