namespace MrWashee.Shared
{
    /// <summary>
    /// Aklama yükü alabilen çamaşır makineleri. <c>Machines</c> uygular (yalnızca host değiştirir); <c>Laundering</c> (#20)
    /// kirli parayı boş ve çalışan bir makineye yük olarak koyar. Aklama yapan makine o sırada çamaşır müşterisine
    /// verilemez ([docs/10](../../../../docs/10-denge.md#çamaşır-makineleri-ve-aklama-machineconfig-launderingconfig)).
    /// </summary>
    public interface ILaunderingMachines : ILaundryMachines
    {
        /// <summary>Makinede şu an aklama yükü dönüyor mu?</summary>
        bool IsLaundering(int machineIndex);

        /// <summary>Şu an dönen aklama yükü sayısı (eşik bunun üzerinden sayılır).</summary>
        int LaunderLoadCount { get; }

        /// <summary>
        /// Host: boş ve çalışan makinede aklama yükü başlatır (süre çamaşır yıkaması × <paramref name="durationScale"/>).
        /// Bitince makine <see cref="LaunderLoadFinished"/> yayınlar. Makine boş değilse <c>false</c>.
        /// </summary>
        bool TryStartLaunderLoad(int machineIndex, int loadId, float durationScale);

        /// <summary>Host: dönen yükü hemen bitirir (ör. gün sonu); yük yoksa <c>false</c>. Olay yayınlanmaz.</summary>
        bool EndLaunderLoad(int machineIndex);
    }

    /// <summary>
    /// Makinede (kasiyer ya da onun yerine geçen) aklama başlatma eylemi. <c>Laundering</c> uygular, <c>Machines</c>'in
    /// etkileşim noktası sorar; böylece Machines, Laundering'i tanımaz.
    /// </summary>
    public interface ILaunderAction
    {
        /// <summary>
        /// Bu oyuncu şu an aklama yapabilir mi (rolü uygun ve kasada kirli para var)? Makinenin boş olup olmadığına
        /// etkileşim noktası kendisi bakar. İstemcide ipucu, host'ta karar için çağrılır.
        /// </summary>
        bool CanLaunder(PlayerId actor);

        /// <summary>Host: makine boşsa aklama yükünü başlatır.</summary>
        bool TryLaunder(PlayerId actor, int machineIndex);
    }
}
