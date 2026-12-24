namespace MrWashee.Shared
{
    /// <summary>
    /// Rastgele gün olaylarının sabit metin id'leri (<see cref="DayEventTriggered.EventId"/>, docs/30, öneri). Hangi gün hangisinin
    /// geleceğini <c>DayCycle</c> oyunun tohumundan çeker; etkisini ilgili sistem kendi ayarından okur.
    /// </summary>
    public static class RandomEventIds
    {
        /// <summary>Elektrik gider: ışıklar, makineler ve CCTV durur (Venue).</summary>
        public const string PowerCut = "event.power_cut";

        /// <summary>Düğün kafilesi kapıya dayanır (Customers).</summary>
        public const string Wedding = "event.wedding";

        /// <summary>Ünlü konuk ve peşindeki hayranlar (Customers).</summary>
        public const string Celebrity = "event.celebrity";

        /// <summary>Arkaya da bakan bir denetçi habersiz gelir (Suspicion).</summary>
        public const string Inspector = "event.inspector";

        /// <summary>Bakkal ihbar eder: plan dışı bir sivil polis gelir (Suspicion).</summary>
        public const string GrocerTip = "event.grocer_tip";

        /// <summary>Çalışan bir makine su kaçırıp bozulur (Machines).</summary>
        public const string MachineLeak = "event.machine_leak";
    }
}
