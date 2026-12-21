namespace MrWashee.Shared
{
    /// <summary>Mafya yaptırımı (docs/28): bir odanın masaları ya da bir çamaşır makinesi bir süre kullanılamaz.</summary>
    public enum MafiaPenaltyKind : byte
    {
        None = 0,
        RoomLocked = 1,
        MachineSeized = 2
    }

    /// <summary>
    /// Büyük mafyanın vadesi (docs/28, Economy). Host'ta her değişimde, istemcide host'un anlık görüntüsü gelince yayınlanır.
    /// Hesap defteri "Vadeye N gün" satırını buradan yazar.
    /// </summary>
    public readonly struct DebtStatusChanged : IGameEvent
    {
        /// <summary>Vade haber verildi mi (5. gün sonundan itibaren)? Verilmediyse defterde satır yok.</summary>
        public bool Announced { get; }

        /// <summary>Sıradaki vadenin günü (o günün sonunda ödenir).</summary>
        public int DueDay { get; }

        /// <summary>Sıradaki vadede istenecek temiz para (₺), önceki vadeden kalan dahil.</summary>
        public int Amount { get; }

        /// <summary>Ödenemeyen vade sayısı.</summary>
        public int Strikes { get; }

        public DebtStatusChanged(bool announced, int dueDay, int amount, int strikes)
        {
            Announced = announced;
            DueDay = dueDay < 0 ? 0 : dueDay;
            Amount = amount < 0 ? 0 : amount;
            Strikes = strikes < 0 ? 0 : strikes;
        }
    }

    /// <summary>Mafyanın adamları ilk kez geldi, vadeyi haber verdi (demo 5. gün sonu "haber sahnesi"). Ödeme istenmez.</summary>
    public readonly struct DebtAnnounced : IGameEvent
    {
        public int DueDay { get; }
        public int Amount { get; }

        public DebtAnnounced(int dueDay, int amount)
        {
            DueDay = dueDay;
            Amount = amount < 0 ? 0 : amount;
        }
    }

    /// <summary>Vade günü geldi, ödeme alındı (tamamı ya da kasada olan kadarı).</summary>
    public readonly struct DebtSettled : IGameEvent
    {
        public int DayNumber { get; }
        public int Due { get; }
        public int Paid { get; }
        public int Remaining => Due - Paid;

        public DebtSettled(int dayNumber, int due, int paid)
        {
            DayNumber = dayNumber;
            Due = due < 0 ? 0 : due;
            Paid = paid < 0 ? 0 : (paid > Due ? Due : paid);
        }
    }

    /// <summary>İlk ödenemeyen vadenin yaptırımı başladı; <see cref="UntilDay"/> gününün sonunda biter.</summary>
    public readonly struct MafiaPenaltyStarted : IGameEvent
    {
        public MafiaPenaltyKind Kind { get; }
        public int UntilDay { get; }

        public MafiaPenaltyStarted(MafiaPenaltyKind kind, int untilDay)
        {
            Kind = kind;
            UntilDay = untilDay;
        }
    }

    public readonly struct MafiaPenaltyEnded : IGameEvent
    {
        public MafiaPenaltyKind Kind { get; }

        public MafiaPenaltyEnded(MafiaPenaltyKind kind)
        {
            Kind = kind;
        }
    }

    /// <summary>İkinci ödenemeyen vade: oyun biter ("Mekan mafyaya geçti", baskınla aynı akış).</summary>
    public readonly struct MafiaTookOver : IGameEvent
    {
        public int DayNumber { get; }
        public int Due { get; }
        public int Paid { get; }

        public MafiaTookOver(int dayNumber, int due, int paid)
        {
            DayNumber = dayNumber;
            Due = due;
            Paid = paid;
        }
    }
}
