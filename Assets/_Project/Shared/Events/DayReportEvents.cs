namespace MrWashee.Shared
{
    /// <summary>
    /// Gün sonu hesap ekranı onaylandı (host "Devam"a bastı, docs/21). Gün sonu kaydı bu olayla alınır
    /// (docs/16 "Kayıt zamanı"), ardından geliştirmeler ve yeni gün gelir. Yayıncı: <c>UI</c> (yalnızca host).
    /// </summary>
    public readonly struct DayReportConfirmed : IGameEvent
    {
        /// <summary>Hesabı gösterilen (biten) gün.</summary>
        public int DayNumber { get; }

        /// <exception cref="System.ArgumentOutOfRangeException"><paramref name="dayNumber"/> 1'den küçükse.</exception>
        public DayReportConfirmed(int dayNumber)
        {
            DayNumber = DayRules.RequireDayNumber(dayNumber);
        }
    }
}
