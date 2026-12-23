namespace MrWashee.Shared
{
    /// <summary>Bir oyuncu mekan kedisini sevdi (#145, docs/30). Gün sonu "Kedi sever" ödülü (docs/27) bunu sayabilir. Host yayınlar.</summary>
    public readonly struct CatPetted : IGameEvent
    {
        public PlayerId By { get; }

        public CatPetted(PlayerId by)
        {
            By = by;
        }
    }

    /// <summary>Kedi raftan eşya düşürmeye kalktı (#145). <see cref="Pushed"/>: itilen fizik nesnesi sayısı (0 olabilir). Host yayınlar.</summary>
    public readonly struct CatKnockedItem : IGameEvent
    {
        public int SpotIndex { get; }
        public int Pushed { get; }

        public CatKnockedItem(int spotIndex, int pushed)
        {
            SpotIndex = spotIndex;
            Pushed = pushed < 0 ? 0 : pushed;
        }
    }
}
