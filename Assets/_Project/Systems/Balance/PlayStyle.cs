namespace MrWashee.Balance
{
    /// <summary>Simülasyondaki roller (docs/02 sırası). Oyuncular bu sırayla dolar; tek oyuncu seçilebilir.</summary>
    public enum SimRole
    {
        Laundromat = 0,
        Brawler = 1,
        CheatSpotter = 2,
        Cashier = 3,
        Bartender = 4,
    }

    public enum GangChoice
    {
        Pay,
        Fight,
    }

    /// <summary>
    /// Oyuncuların ne kadar iyi oynadığı. Bunlar oyun sayısı değil, "oyuncu davranışı" varsayımı;
    /// iyi / orta / kötü profilleri docs/10'daki denge tablosunda açıklanır.
    /// </summary>
    public sealed class PlayStyle
    {
        public string Name;

        /// <summary>Çamaşırhaneci bir müşteriyi tezgahta kaç saniyede yönlendirir.</summary>
        public float GateServeSeconds;

        /// <summary>Şifresiz ısrarcıyı doğru reddetme olasılığı (yanlışsa gazinoya girer).</summary>
        public float GateAccuracy;

        /// <summary>Sivil polisi işaretlerinden tanıma olasılığı.</summary>
        public float CopSpotRate;

        /// <summary>Tanınan polise kabalık edip dışarı atma olasılığı.</summary>
        public float RoughWithCopRate;

        /// <summary>Bozulan makineyi fark edip tamire başlama gecikmesi (sn).</summary>
        public float RepairDelaySeconds;

        /// <summary>Aklamada güvenli eşiği (aynı anda 2 yük) aşma olasılığı, her yeni yük denemesinde.</summary>
        public float OverLaunderRate;

        /// <summary>Tanınan polis makinelerdeyken aklamayı durdurur mu.</summary>
        public bool PauseLaunderingNearCop;

        /// <summary>Aklamaya başlamak için kirli kasada en az bu kadar birikmesi beklenir.</summary>
        public int LaunderMinDirty;

        /// <summary>Kasiyerin fişi süresi dolmadan nakite çevirme olasılığı.</summary>
        public float CashOutRate;

        /// <summary>Masa başında durabilecek oyuncu varken masaların gerçekten "bakılı" olma payı.</summary>
        public float AttendSkill;

        /// <summary>Barmenin oturan müşteriye ilk içkiyi götürme olasılığı (ikinci içki yarısı).</summary>
        public float DrinkRate;

        /// <summary>Barmenin bir içkiyi hazırlayıp götürme süresi (sn).</summary>
        public float DrinkServiceSeconds;

        /// <summary>Hile tespitçisinin bir hileciyi yakalama olasılığı.</summary>
        public float CatchRate;

        /// <summary>Hileci oturduktan sonra yakalanana kadar geçen süre (sn).</summary>
        public float CatchDelaySeconds;

        /// <summary>Günlük beklenen haksız suçlama sayısı.</summary>
        public float FalseAccusationsPerDay;

        /// <summary>Çete kavgasını kazanma olasılığı (kavgacı varken).</summary>
        public float FightWinChance;

        /// <summary>Çete kavgasında kırılan eşyaların ortalama tamir bedeli.</summary>
        public int GangBrawlRepairCost;

        /// <summary>Küçük bir dışarı atmada kırılan eşyanın ortalama bedeli.</summary>
        public int ThrowOutRepairCost;

        public static PlayStyle Good() => new PlayStyle
        {
            Name = "iyi",
            GateServeSeconds = 5f,
            GateAccuracy = 0.95f,
            CopSpotRate = 0.85f,
            RoughWithCopRate = 0f,
            RepairDelaySeconds = 10f,
            OverLaunderRate = 0f,
            PauseLaunderingNearCop = true,
            LaunderMinDirty = 100,
            CashOutRate = 0.9f,
            AttendSkill = 0.9f,
            DrinkRate = 0.85f,
            DrinkServiceSeconds = 10f,
            CatchRate = 0.9f,
            CatchDelaySeconds = 30f,
            FalseAccusationsPerDay = 0.2f,
            FightWinChance = 0.8f,
            GangBrawlRepairCost = 150,
            ThrowOutRepairCost = 10,
        };

        public static PlayStyle Average() => new PlayStyle
        {
            Name = "orta",
            GateServeSeconds = 8f,
            GateAccuracy = 0.8f,
            CopSpotRate = 0.6f,
            RoughWithCopRate = 0.1f,
            RepairDelaySeconds = 40f,
            OverLaunderRate = 0.25f,
            PauseLaunderingNearCop = true,
            LaunderMinDirty = 150,
            CashOutRate = 0.7f,
            AttendSkill = 0.6f,
            DrinkRate = 0.6f,
            DrinkServiceSeconds = 15f,
            CatchRate = 0.65f,
            CatchDelaySeconds = 60f,
            FalseAccusationsPerDay = 0.6f,
            FightWinChance = 0.5f,
            GangBrawlRepairCost = 250,
            ThrowOutRepairCost = 20,
        };

        public static PlayStyle Bad() => new PlayStyle
        {
            Name = "kötü",
            GateServeSeconds = 12f,
            GateAccuracy = 0.55f,
            CopSpotRate = 0.3f,
            RoughWithCopRate = 0.3f,
            RepairDelaySeconds = 90f,
            OverLaunderRate = 0.7f,
            PauseLaunderingNearCop = false,
            LaunderMinDirty = 150,
            CashOutRate = 0.35f,
            AttendSkill = 0.3f,
            DrinkRate = 0.3f,
            DrinkServiceSeconds = 25f,
            CatchRate = 0.35f,
            CatchDelaySeconds = 90f,
            FalseAccusationsPerDay = 1.2f,
            FightWinChance = 0.25f,
            GangBrawlRepairCost = 400,
            ThrowOutRepairCost = 30,
        };
    }

    /// <summary>Bir simülasyon koşusunun ayarı: kaç oyuncu, nasıl oynuyorlar, çeteye ne diyorlar.</summary>
    public sealed class SimScenario
    {
        public int Players = 5;
        public PlayStyle Style = PlayStyle.Good();
        public GangChoice Gang = GangChoice.Pay;

        /// <summary>Tek oyuncu hangi rolü seçer (yalnızca <see cref="Players"/> = 1 iken).</summary>
        public SimRole SoloRole = SimRole.Laundromat;

        /// <summary>3. masayı alır: açıldıktan sonra, o gün tüm koltuklar dolduysa ve temiz para yetiyorsa.</summary>
        public bool BuyTable3 = true;

        /// <summary>CCTV açıldığında temiz para yetiyorsa alır.</summary>
        public bool BuyCctv = true;

        public string Label => $"{Players}p {Style.Name} {(Gang == GangChoice.Pay ? "öde" : "dövüş")}"
            + (Players == 1 ? $" ({RoleLabel(SoloRole)})" : string.Empty);

        private static string RoleLabel(SimRole role)
        {
            switch (role)
            {
                case SimRole.Laundromat:
                    return "çamaşırhaneci";
                case SimRole.Brawler:
                    return "kavgacı";
                case SimRole.CheatSpotter:
                    return "hile tespitçisi";
                case SimRole.Cashier:
                    return "kasiyer";
                default:
                    return "barmen";
            }
        }

        public bool HasRole(SimRole role)
        {
            if (Players <= 1)
            {
                return role == SoloRole;
            }

            return (int)role < Players;
        }
    }
}
