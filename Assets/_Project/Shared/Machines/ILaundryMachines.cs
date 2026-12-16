namespace MrWashee.Shared
{
    /// <summary>
    /// Çamaşır makineleri. <c>Machines</c> uygular (yalnızca host değiştirir). Müşteri akışı (<c>Customers</c>) boş ve
    /// çalışan makine sorar; aklama (<c>Laundering</c>, #20) makineyi aklamaya ayırırken kullanır.
    /// </summary>
    public interface ILaundryMachines
    {
        /// <summary>Mekandaki makine sayısı.</summary>
        int Count { get; }

        /// <summary>Makine bozuk değil mi (çalışıyor, yıkıyor ya da boşta)?</summary>
        bool IsWorking(int machineIndex);

        /// <summary>Makine çalışıyor ve şu an boş mu (müşteri ya da aklama yükü yok)?</summary>
        bool IsFree(int machineIndex);

        /// <summary>Şu an boş ve çalışan makine sayısı.</summary>
        int FreeWorkingCount { get; }
    }
}
