using System;

namespace MrWashee.Shared
{
    /// <summary>
    /// Oyundaki 5 rol (docs/02). Sayılar sabittir, ağda bu sayı gider; değerlerin yerini değiştirme.
    /// Kayıtta ya da veri dosyasında sayı değil <see cref="RoleIds"/> metin id'si durur (docs/19).
    /// </summary>
    public enum RoleId
    {
        None = 0,
        /// <summary>Çamaşırhaneci (kapı).</summary>
        Laundromat = 1,
        /// <summary>Kavgacı (güvenlik).</summary>
        Brawler = 2,
        /// <summary>Hile tespitçisi + dekorcu.</summary>
        CheatSpotter = 3,
        /// <summary>Kasiyer (aklayıcı).</summary>
        Cashier = 4,
        /// <summary>Barmen / garson.</summary>
        Bartender = 5,
    }

    /// <summary>Rollerin sabit metin id'leri ve liste yardımcıları.</summary>
    public static class RoleIds
    {
        public const string Laundromat = "laundromat";
        public const string Brawler = "brawler";
        public const string CheatSpotter = "cheat_spotter";
        public const string Cashier = "cashier";
        public const string Bartender = "bartender";

        /// <summary>Seçilebilir 5 rol, docs/02 sırasıyla.</summary>
        public static readonly RoleId[] All =
        {
            RoleId.Laundromat, RoleId.Brawler, RoleId.CheatSpotter, RoleId.Cashier, RoleId.Bartender,
        };

        public static string ToKey(RoleId role)
        {
            switch (role)
            {
                case RoleId.Laundromat: return Laundromat;
                case RoleId.Brawler: return Brawler;
                case RoleId.CheatSpotter: return CheatSpotter;
                case RoleId.Cashier: return Cashier;
                case RoleId.Bartender: return Bartender;
                case RoleId.None: return null;
                default: throw new ArgumentOutOfRangeException(nameof(role), role, null);
            }
        }

        /// <summary>Metin id'den rol. Bilinmeyen ya da boş id <see cref="RoleId.None"/> döner.</summary>
        public static RoleId FromKey(string key)
        {
            switch (key)
            {
                case Laundromat: return RoleId.Laundromat;
                case Brawler: return RoleId.Brawler;
                case CheatSpotter: return RoleId.CheatSpotter;
                case Cashier: return RoleId.Cashier;
                case Bartender: return RoleId.Bartender;
                default: return RoleId.None;
            }
        }

        public static bool IsPlayable(RoleId role) => role >= RoleId.Laundromat && role <= RoleId.Bartender;
    }
}
