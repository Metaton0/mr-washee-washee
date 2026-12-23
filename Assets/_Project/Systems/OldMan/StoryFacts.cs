namespace MrWashee.OldMan
{
    /// <summary>
    /// Yaşlı adamın sözlerini dallandıran hikaye bilgileri. Değerleri başka sistemler bilir (ör. çetenin kayıtlı sonucu);
    /// <c>Session</c> sorar, burada yalnızca adları durur. Ziyaret tanımında yazılır, kayda girmez.
    /// </summary>
    public static class StoryFacts
    {
        /// <summary>Haraç ödendi.</summary>
        public const string GangPaid = "gang.paid";

        /// <summary>Çeteyle kavga kazanıldı.</summary>
        public const string GangFightWon = "gang.fight_won";

        /// <summary>Çeteyle kavga kaybedildi.</summary>
        public const string GangFightLost = "gang.fight_lost";

        /// <summary>Çeteyle hesap görülmedi (ör. gün onlar gelmeden kapandı).</summary>
        public const string GangNone = "gang.none";
    }
}
