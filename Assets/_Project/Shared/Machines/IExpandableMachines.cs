namespace MrWashee.Shared
{
    /// <summary>
    /// Sonradan makine eklenebilen çamaşırhane. <c>Machines</c> uygular (yalnızca host değiştirir); <c>Upgrades</c>
    /// "Yeni çamaşır makinesi" geliştirmesinde (docs/10) bir makine ekler. Eklenen makine boşta başlar, çamaşır da aklama
    /// yükü de alır; sırası <see cref="ILaundryMachines.Count"/>'un eski değeridir (<c>MachineSlot_N</c> için N-1).
    /// </summary>
    public interface IExpandableMachines : ILaundryMachines
    {
        /// <summary>Ulaşılabilecek en fazla makine (mekandaki kurulu makine yeri sayısı).</summary>
        int MaxMachines { get; }

        /// <summary>Host: bir makine daha kurar. Sınırdaysa <c>false</c>.</summary>
        bool TryAddMachine();
    }
}
