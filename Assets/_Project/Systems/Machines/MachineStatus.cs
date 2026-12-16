namespace MrWashee.Machines
{
    /// <summary>Bir çamaşır makinesinin durumu. Sayılar sabittir (ağda bu sayı gider).</summary>
    public enum MachineStatus
    {
        /// <summary>Çalışıyor, boşta.</summary>
        Idle = 0,

        /// <summary>Müşterinin çamaşırını yıkıyor.</summary>
        Washing = 1,

        /// <summary>Bozuk: gelir üretmez, çamaşırhaneci tamir eder.</summary>
        Broken = 2,

        /// <summary>Tamir ediliyor.</summary>
        Repairing = 3,
    }
}
