using System;

namespace MrWashee.Machines
{
    /// <summary>
    /// Makine sayıları, düz C# (testte Unity'siz kurulur). Değerler <see cref="MachineConfig"/>'ten gelir
    /// ([docs/10](../../../../docs/10-denge.md#çamaşır-makineleri-ve-aklama-machineconfig-launderingconfig)).
    /// </summary>
    public sealed class MachineRules
    {
        /// <param name="maxMachines">Geliştirmeyle ulaşılabilecek en fazla makine; 0 = <paramref name="machineCount"/> (ekleme yok).</param>
        /// <param name="selfServiceFeeScale">Self serviste normal ücretin alınacak payı (0-1).</param>
        public MachineRules(int machineCount, int brokenOnFirstDay, float washCycleSeconds, float breakChancePerCycle, float repairSeconds, int laundryFee,
            int maxMachines = 0, float selfServiceFeeScale = MachineConfig.DefaultSelfServiceFeeScale, int detergentBonus = 0)
        {
            if (machineCount < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(machineCount), "En az bir makine olmalı.");
            }

            if (brokenOnFirstDay < 0 || brokenOnFirstDay > machineCount)
            {
                throw new ArgumentOutOfRangeException(nameof(brokenOnFirstDay), "Bozuk makine sayısı 0 ile makine sayısı arasında olmalı.");
            }

            if (!(washCycleSeconds > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(washCycleSeconds), "Yıkama süresi pozitif olmalı.");
            }

            if (!(breakChancePerCycle >= 0f && breakChancePerCycle <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(breakChancePerCycle), "Bozulma şansı 0-1 arasında olmalı.");
            }

            if (!(repairSeconds >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(repairSeconds), "Tamir süresi negatif olamaz.");
            }

            if (laundryFee < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(laundryFee), "Ücret negatif olamaz.");
            }

            if (maxMachines < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxMachines), "En fazla makine negatif olamaz.");
            }

            if (!(selfServiceFeeScale >= 0f && selfServiceFeeScale <= 1f))
            {
                throw new ArgumentOutOfRangeException(nameof(selfServiceFeeScale));
            }

            MachineCount = machineCount;
            MaxMachines = Math.Max(machineCount, maxMachines);
            BrokenOnFirstDay = brokenOnFirstDay;
            WashCycleSeconds = washCycleSeconds;
            BreakChancePerCycle = breakChancePerCycle;
            RepairSeconds = repairSeconds;
            LaundryFee = laundryFee;
            DetergentBonus = Math.Max(0, detergentBonus);
            SelfServiceFee = (int)Math.Round(laundryFee * (double)selfServiceFeeScale, MidpointRounding.AwayFromZero);
        }

        /// <summary>Başlangıçta kurulu makine sayısı.</summary>
        public int MachineCount { get; }

        /// <summary>Geliştirmeyle ulaşılabilecek en fazla makine (docs/10 "Yeni çamaşır makinesi"); en az <see cref="MachineCount"/>.</summary>
        public int MaxMachines { get; }

        /// <summary>1. gün bozuk başlayan makine sayısı (docs/10: 3 makineden 2'si).</summary>
        public int BrokenOnFirstDay { get; }

        public float WashCycleSeconds { get; }

        public float BreakChancePerCycle { get; }

        public float RepairSeconds { get; }

        /// <summary>Yıkama başına temiz ücret (₺). <c>EconomyConfig.LaundryFee</c>'den gelir.</summary>
        public int LaundryFee { get; }

        /// <summary>Siparişle gelen deterjanla yapılan yıkamanın ek temiz ücreti (₺; öneri).</summary>
        public int DetergentBonus { get; }

        /// <summary>Self servis yıkama başına temiz ücret.</summary>
        public int SelfServiceFee { get; }
    }
}
