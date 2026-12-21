namespace MrWashee.DayCycle
{
    /// <summary>
    /// Gün sonu ödüllerinin sabit metin id'leri (docs/27). Metinleri <c>Ledger</c> tablosunda: ad <c>award.&lt;ad&gt;.name</c>,
    /// damga <c>award.&lt;ad&gt;.stamp</c>. Id'ler bir kez yayına çıktıysa değiştirilmez.
    /// </summary>
    public static class AwardIds
    {
        public const string Mvp = "award.mvp";
        public const string Breaker = "award.breaker";
        public const string Brawler = "award.brawler";
        public const string CheatHunter = "award.cheat_hunter";
        public const string Bouncer = "award.bouncer";
        public const string BigLoser = "award.big_loser";
        public const string Fixer = "award.fixer";
        public const string Zen = "award.zen";
    }

    /// <summary>Manşet metinlerinin anahtarları (<c>Ledger</c> tablosu, docs/27).</summary>
    public static class HeadlineKeys
    {
        public const string Raided = "ledger.headline.raided";
        public const string GangWon = "ledger.headline.gang_won";
        public const string GangLost = "ledger.headline.gang_lost";
        public const string GangPaid = "ledger.headline.gang_paid";
        public const string PropsSmashed = "ledger.headline.props_smashed";
        public const string CheatersCaught = "ledger.headline.cheaters_caught";
        public const string Brawls = "ledger.headline.brawls";
        public const string Quiet = "ledger.headline.quiet";
    }
}
