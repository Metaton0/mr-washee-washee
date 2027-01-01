using MrWashee.Economy;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Machines
{
    /// <summary>
    /// Makineleri oturuma bağlar ve host'ta zamanı ilerletir. Oyun oturumu kurulunca <see cref="Bind"/> çağrılır
    /// (Economy/DayReport ile aynı desen). Ağ senkronu (<see cref="LaundromatMachines.SnapshotReady"/>) ayrı görevde.
    /// </summary>
    public sealed class MachinesController : MonoBehaviour
    {
        [SerializeField] private MachineConfig _config;
        [SerializeField] private EconomyConfig _economy;

        public MachineConfig Config => _config;

        public LaundromatMachines Machines { get; private set; }

        /// <summary>Çamaşırhaneci kontrolü için; boşsa herkes tamir edebilir.</summary>
        public IRoleService Roles { get; private set; }

        /// <summary>Bu oyuncunun tamir süresi çarpanı: çamaşırhaneci ×1, onun yerine geçen barmen <see cref="MachineConfig.StandInRepairScale"/>.</summary>
        public float RepairScaleFor(PlayerId actor) =>
            MachineRoles.RepairScale(Roles, actor, _config != null ? _config.StandInRepairScale : 1f);

        public bool IsHost { get; private set; }

        /// <summary>
        /// Kasiyerin makinede aklama eylemi (<c>Laundering</c> bağlar, #20). Boşsa makine yalnızca tamir için etkileşir.
        /// </summary>
        public ILaunderAction LaunderAction { get; set; }

        public void Bind(EventBus bus, Treasury treasury, bool isHost, RunSeed seed, IRoleService roles)
        {
            Unbind();
            IsHost = isHost;
            Roles = roles;
            Machines = _config.CreateMachines(_economy, bus, treasury, isHost, seed);
        }

        private void Update()
        {
            if (IsHost && Machines != null)
            {
                Machines.Tick(Time.deltaTime);
            }
        }

        private void Unbind()
        {
            Machines?.Dispose();
            Machines = null;
            LaunderAction = null;
        }

        private void OnDestroy() => Unbind();
    }
}
