namespace MrWashee.Shared
{
    /// <summary>
    /// Sivil polis, makineye girmemiş bir para çuvalını gördü (docs/04 "Para çuvalı"). Yayıncı: <c>Laundering</c> (yalnızca
    /// host), polis başına çuval başına bir kez.
    /// </summary>
    public readonly struct MoneySackSeen : IGameEvent
    {
        /// <summary>Çuvalın numarası; makineye girince <see cref="LaunderLoadStarted.SackId"/> aynı numarayı taşır.</summary>
        public int SackId { get; }

        /// <summary>Gören polisin müşteri numarası.</summary>
        public int CopId { get; }

        public MoneySackSeen(int sackId, int copId)
        {
            SackId = sackId;
            CopId = copId;
        }
    }
}
