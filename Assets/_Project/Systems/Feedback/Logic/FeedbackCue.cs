namespace MrWashee.Feedback
{
    /// <summary>Oyundaki bir olayın duyulan/görülen karşılığı. Sayılar ağdan gider, değiştirilmez.</summary>
    public enum FeedbackCue : byte
    {
        None = 0,
        CustomerEntered = 1,
        CleanIncome = 2,
        DirtyIncome = 3,
        MoneyLost = 4,
        MachineStarted = 5,
        MachineDone = 6,
        MachineBroke = 7,
        MachineRepaired = 8,
        PropBroke = 9,
        GangArrived = 10,
        FightStarted = 11,
        PlayerDown = 12,
        DayOpened = 13,
        DayClosed = 14,
        CheaterCaught = 15,
        DrinkServed = 16,
        CatPurred = 17,

        /// <summary>Bir oyuncu günü bitirmek istiyor, host'un onayı bekleniyor (#176).</summary>
        DayEndAsked = 18,

        /// <summary>Düğün kafilesi kapıda: kornalar (docs/30).</summary>
        WeddingArrived = 19,

        /// <summary>Ünlü konuk kapıda: kalabalık bağırır (docs/30).</summary>
        CelebrityArrived = 20
    }

    /// <summary>Sinyalin nerede gösterileceği: numara neyin numarası.</summary>
    public enum FeedbackPlace : byte
    {
        /// <summary>Tezgahtaki kasa.</summary>
        Counter = 0,
        Door = 1,

        /// <summary>Gazinodaki kirli para yığını.</summary>
        CashPile = 2,
        Machine = 3,
        Customer = 4,
        Player = 5,
        Cat = 6,

        /// <summary>Olay yerini kendisi taşır (<see cref="FeedbackSignal.Point"/>).</summary>
        Point = 7
    }
}
