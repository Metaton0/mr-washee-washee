using MrWashee.Economy;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Machines
{
    /// <summary>
    /// Makine sayıları ([docs/10](../../../../../docs/10-denge.md#çamaşır-makineleri-ve-aklama-machineconfig-launderingconfig)).
    /// Başlangıç değerleri docs/10'dan (öneri); ayar burada yapılır, kodda sayı yoktur. Yıkama ücreti
    /// <see cref="EconomyConfig.LaundryFee"/>'den gelir.
    /// </summary>
    /// <remarks>
    /// Öneri: docs/10 makine sayısını ve 1. gün bozukları <c>DayDefinition</c>'a yazıyor; DayCycle'a dokunmamak için
    /// şimdilik burada. Günlere göre değişmesi gerekince DayDefinition'a taşınır.
    /// </remarks>
    [CreateAssetMenu(fileName = "MachineConfig", menuName = "MrWashee/Machines/Machine Config")]
    public sealed class MachineConfig : ScriptableObject
    {
        [Tooltip("Mekandaki makine sayısı (Venue'daki MachineSlot_1..N).")]
        [Min(1)] [SerializeField] private int _machineCount = 3;

        [Tooltip("Geliştirmeyle ulaşılabilecek en fazla makine (Venue'da LaundryMachine_N kurulu olan yer sayısı). Makine sayısından küçükse makine sayısı sayılır.")]
        [Min(1)] [SerializeField] private int _maxMachines = 4;

        [Tooltip("1. gün bozuk başlayan makine sayısı.")]
        [Min(0)] [SerializeField] private int _brokenOnFirstDay = 2;

        [Tooltip("Yıkama süresi (sn).")]
        [Min(1f)] [SerializeField] private float _washCycleSeconds = 60f;

        [Tooltip("Her yıkamadan sonra bozulma şansı (0-1).")]
        [Range(0f, 1f)] [SerializeField] private float _breakChancePerCycle = 0.08f;

        [Tooltip("Tamir süresi (sn).")]
        [Min(0f)] [SerializeField] private float _repairSeconds = 8f;

        [Tooltip("Çamaşırhanecinin yerine barmen tamir edince süre çarpanı (docs/10 boş rol: ×1,5).")]
        [Min(1f)] [SerializeField] private float _standInRepairScale = 1.5f;

        [Tooltip("Self serviste alınan çamaşır ücreti payı (docs/10).")]
        [Range(0f, 1f)] [SerializeField] private float _selfServiceFeeScale = DefaultSelfServiceFeeScale;
        internal const float DefaultSelfServiceFeeScale = 0.5f;

        [Tooltip("Siparişle gelen deterjanla yapılan yıkamanın ek temiz ücreti (₺; öneri). Kutuda kaç yıkama olduğu OrdersConfig'te.")]
        [Min(0)] [SerializeField] private int _detergentBonus = 8;

        [Header("Camda dönen çamaşır (yalnızca görünüş)")]
        [SerializeField] private TumbleSettings _tumble = new TumbleSettings
        {
            Center = new Vector3(-0.17f, -0.03f, 0f),
            ClothRadius = 0.09f,
            FoamRadius = 0.145f,
            Depth = 0.1f,
            Scale = 1.3f,
            TurnsPerSecond = 0.55f,
            Fall = 0.65f,
            SpinUpSeconds = 1.2f
        };

        /// <summary>Camda dönen çamaşır.</summary>
        public TumbleSettings Tumble => _tumble;

        public int MachineCount => _machineCount;
        public int MaxMachines => Mathf.Max(_machineCount, _maxMachines);
        public int BrokenOnFirstDay => _brokenOnFirstDay;
        public float WashCycleSeconds => _washCycleSeconds;
        public float BreakChancePerCycle => _breakChancePerCycle;
        public float RepairSeconds => _repairSeconds;
        public float StandInRepairScale => _standInRepairScale;

        public MachineRules CreateRules(EconomyConfig economy) => new MachineRules(
            _machineCount, Mathf.Min(_brokenOnFirstDay, _machineCount), _washCycleSeconds, _breakChancePerCycle, _repairSeconds,
            economy != null ? economy.LaundryFee : 0, MaxMachines, _selfServiceFeeScale, _detergentBonus);

        /// <summary>Makineleri kurar. Bozulma zarı oyunun tohumundan (<c>"Machines"</c> alt dizisi).</summary>
        public LaundromatMachines CreateMachines(EconomyConfig economy, EventBus bus, Treasury treasury, bool isAuthority, RunSeed seed) =>
            new LaundromatMachines(CreateRules(economy), bus, treasury, isAuthority, new System.Random(seed.Derive("Machines")));
    }
}
