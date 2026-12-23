using System.Globalization;
using MrWashee.Shared;

namespace MrWashee.UI
{
    /// <summary>
    /// Gazete metinleri (docs/27, docs/20). Ödül adı ve damgası <c>Ledger</c> tablosunda
    /// (<c>award.&lt;ad&gt;.name</c>, <c>award.&lt;ad&gt;.stamp</c>), ekran metinleri <c>UI</c> tablosunda. Düz C#.
    /// </summary>
    public static class DayAwardsText
    {
        public const string TitleKey = "awards.screen.title";
        public const string SkipKey = "awards.screen.skip";
        public const string PhotoKey = "awards.screen.photo";
        public const string PlayerKey = "awards.screen.player";
        public const string EmptyKey = "awards.screen.empty";
        public const string RowKey = "awards.screen.row";

        public static string NameKey(string awardId) => awardId + ".name";

        public static string StampKey(string awardId) => awardId + ".stamp";

        /// <summary>Oyuncu etiketi: "Oyuncu {0}" (kimlik + 1). Öneri: Steam adı geldiğinde onunla değişir.</summary>
        public static string Player(PlayerId player) =>
            string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, PlayerKey), player.Value + 1);

        /// <summary>Ödül satırı: <c>awards.screen.row</c> kalıbıyla ad, oyuncu ve damga. Görünen metin koddan büyütülmez (Türkçe ı/i bozulur); tablodaki haliyle yazılır.</summary>
        public static string Row(AwardResult award)
        {
            var name = Loc.Get(LocTables.Ledger, NameKey(award.AwardId));
            var stamp = string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.Ledger, StampKey(award.AwardId)), award.Value);
            return string.Format(CultureInfo.InvariantCulture, Loc.Get(LocTables.UI, RowKey), name, Player(award.Player), stamp);
        }
    }
}
