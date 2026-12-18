namespace MrWashee.Shared
{
    /// <summary>
    /// Devrilebilen çamaşır makineleri. <c>Machines</c> uygular (yalnızca host değiştirir); <c>Gang</c> çete kavgasında
    /// makine devirir (docs/11 "Çete": her devrilen makine bozuk olur, çamaşırhanecinin işi).
    /// </summary>
    public interface IKnockableMachines : ILaundryMachines
    {
        /// <summary>
        /// Host: çalışan makineyi devirir, makine bozulur (<c>MachineBroke</c>). Bozuk ya da tamirdeyse <c>false</c>.
        /// </summary>
        bool TryKnockOver(int machineIndex);
    }
}
