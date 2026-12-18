namespace MrWashee.Shared
{
    /// <summary>Hileci suçlamasının sonucu ([docs/11](../../../../docs/11-npc.md#yakalama-kuralı)).</summary>
    public enum CheatAccusationResult
    {
        /// <summary>Hileciydi ve işareti görülmüştü: yakalandı.</summary>
        Caught = 0,

        /// <summary>Hileciydi ama işareti görülmeden suçlandı: inkar etti, dikkatlendi.</summary>
        Denied = 1,

        /// <summary>Masumdu: haksız suçlama.</summary>
        FalseAccusation = 2,

        /// <summary>Bu hileci zaten yakalanmıştı; bir şey olmaz.</summary>
        AlreadyCaught = 3,

        /// <summary>Müşteri bir masada oturmuyor; bir şey olmaz.</summary>
        NotAtTable = 4,

        /// <summary>Bu oyuncu suçlayamaz (hile tespitçisi değil, yerine geçemiyor); bir şey olmaz.</summary>
        NotAllowed = 5,
    }

    /// <summary>
    /// Masadaki hileci işaretini gösterdi ya da bitirdi (docs/11: aralıklarla 1,5 sn). Yayıncı: <c>Tables</c>
    /// (host); istemcilere ağ aktarıcısı yeniden yayınlar. Müşterinin görünüşü (animasyon) bunu dinler.
    /// </summary>
    public readonly struct CheaterSignChanged : IGameEvent
    {
        public int CustomerId { get; }

        /// <summary>Hile yönteminin sabit metin id'si (ör. <c>sleeve_card</c>).</summary>
        public string MethodId { get; }

        public int TableIndex { get; }

        /// <summary>İşaret şu an görünüyor mu.</summary>
        public bool Active { get; }

        public CheaterSignChanged(int customerId, string methodId, int tableIndex, bool active)
        {
            CustomerId = customerId;
            MethodId = methodId ?? string.Empty;
            TableIndex = tableIndex;
            Active = active;
        }
    }

    /// <summary>
    /// Bir oyuncu masadaki birini hileci diye suçladı (host karar verdi). <see cref="Result"/> ne olduğunu söyler;
    /// <see cref="CheatAccusationResult.FalseAccusation"/>'da müşteri kırılıp çıkar ve masadakilerin mutluluğu düşer
    /// (Customers), <see cref="CheatAccusationResult.Caught"/>'ta dışarı çıkarılır. Yayıncı: <c>Tables</c> (host).
    /// </summary>
    public readonly struct CheatAccused : IGameEvent
    {
        public int CustomerId { get; }

        public int TableIndex { get; }

        public PlayerId Accuser { get; }

        public CheatAccusationResult Result { get; }

        /// <summary>Hileciyse yöntem id'si, değilse boş.</summary>
        public string MethodId { get; }

        public CheatAccused(int customerId, int tableIndex, PlayerId accuser, CheatAccusationResult result, string methodId)
        {
            CustomerId = customerId;
            TableIndex = tableIndex;
            Accuser = accuser;
            Result = result;
            MethodId = methodId ?? string.Empty;
        }
    }

    /// <summary>
    /// Hileci yakalandı (docs/04, docs/11). El konan para kasaya yazılır; kavgacı (ya da yakalayan) dışarı çıkarır.
    /// Yayıncı: <c>Tables</c> (host). Aynı anda <see cref="CheatAccused"/> (<c>Caught</c>) da yayınlanır.
    /// </summary>
    public readonly struct CheaterCaught : IGameEvent
    {
        public int CustomerId { get; }

        public string MethodId { get; }

        public int TableIndex { get; }

        public PlayerId CaughtBy { get; }

        public CheaterCaught(int customerId, string methodId, int tableIndex, PlayerId caughtBy)
        {
            CustomerId = customerId;
            MethodId = methodId ?? string.Empty;
            TableIndex = tableIndex;
            CaughtBy = caughtBy;
        }
    }

    /// <summary>
    /// Gün sonunda yakalanmayan hileciler sayıldı ve cezası kasadan düştü (docs/10 <c>uncaughtCheaterPenalty</c>).
    /// Yayıncı: <c>Tables</c> (host). Hesap defterindeki satır Economy kaydından gelir; bu olay bilgi içindir.
    /// </summary>
    public readonly struct UncaughtCheatersCounted : IGameEvent
    {
        public int DayNumber { get; }

        public int Count { get; }

        /// <summary>Kasadan gerçekte düşen tutar (para yetmediyse az).</summary>
        public int Paid { get; }

        public UncaughtCheatersCounted(int dayNumber, int count, int paid)
        {
            DayNumber = dayNumber;
            Count = count < 0 ? 0 : count;
            Paid = paid < 0 ? 0 : paid;
        }
    }

    /// <summary>
    /// Hileci CCTV'den işaretlendi ya da işareti bitti (docs/11: işaretli kişi 20 sn herkese parlak görünür, o sürede
    /// masadaki herhangi bir oyuncu yakalayabilir). Yayıncı: <c>Tables</c> (host). Müşterinin parlaması bunu dinler.
    /// </summary>
    public readonly struct CheaterMarkChanged : IGameEvent
    {
        public int CustomerId { get; }

        public int TableIndex { get; }

        /// <summary>İşaret şu an sürüyor mu.</summary>
        public bool Marked { get; }

        public CheaterMarkChanged(int customerId, int tableIndex, bool marked)
        {
            CustomerId = customerId;
            TableIndex = tableIndex;
            Marked = marked;
        }
    }
}
