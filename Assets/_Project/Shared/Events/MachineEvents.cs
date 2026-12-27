namespace MrWashee.Shared
{
    /// <summary>Bir çamaşır makinesi bozuldu. Yayıncı: <c>Machines</c> (yalnızca host).</summary>
    public readonly struct MachineBroke : IGameEvent
    {
        /// <summary>Makine sırası, 0'dan (Venue'daki <c>MachineSlot_N</c> için N-1).</summary>
        public int MachineIndex { get; }

        public MachineBroke(int machineIndex)
        {
            MachineIndex = machineIndex;
        }
    }

    /// <summary>Bir çamaşır makinesi tamir edildi. Yayıncı: <c>Machines</c> (yalnızca host).</summary>
    public readonly struct MachineRepaired : IGameEvent
    {
        public int MachineIndex { get; }

        /// <summary>Tamir eden oyuncu.</summary>
        public PlayerId RepairedBy { get; }

        public MachineRepaired(int machineIndex, PlayerId repairedBy)
        {
            MachineIndex = machineIndex;
            RepairedBy = repairedBy;
        }
    }

    /// <summary>
    /// Bir çamaşır müşterisinin yıkaması bitti (hizmet aldı; ücretini makineye gönderilirken ödemişti). Yayıncı: <c>Machines</c> (yalnızca host).
    /// </summary>
    public readonly struct LaundryWashed : IGameEvent
    {
        public int MachineIndex { get; }

        /// <summary>Müşterinin oturum içi numarası (<see cref="CustomerRouted.CustomerId"/>).</summary>
        public int CustomerId { get; }

        public LaundryWashed(int machineIndex, int customerId)
        {
            MachineIndex = machineIndex;
            CustomerId = customerId;
        }
    }

    /// <summary>
    /// Bir aklama yükü makinede bitti. Yayıncı: <c>Machines</c> (yalnızca host); <c>Laundering</c> temiz parayı kasaya koyar.
    /// </summary>
    public readonly struct LaunderLoadFinished : IGameEvent
    {
        public int MachineIndex { get; }

        /// <summary>Yükü başlatanın verdiği numara (<see cref="ILaunderingMachines.TryStartLaunderLoad"/>).</summary>
        public int LoadId { get; }

        public LaunderLoadFinished(int machineIndex, int loadId)
        {
            MachineIndex = machineIndex;
            LoadId = loadId;
        }
    }
}
