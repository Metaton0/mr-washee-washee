using MrWashee.Economy;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Laundering
{
    /// <summary>
    /// Aklamayı ve yazar kasayı oturuma bağlar, host'ta kasanın fiş süresini ilerletir. Oyun oturumu (<c>Session</c>)
    /// makineler bağlandıktan sonra <see cref="Bind"/> çağırır; aklama eylemi makinelerin etkileşim noktasına buradan verilir.
    /// </summary>
    public sealed class LaunderingController : MonoBehaviour
    {
        [SerializeField] private LaunderingConfig _config;

        public MoneyLaundering Laundering { get; private set; }

        /// <summary>Yalnızca host'ta; istemcide fiş sayısı <see cref="CashOutQueueChanged"/> ile kasa nesnesine gelir.</summary>
        public CashRegister Register { get; private set; }

        public IRoleService Roles { get; private set; }

        public bool IsHost { get; private set; }

        /// <param name="machines">Venue'deki makineler (<c>MachinesController.Machines</c>).</param>
        /// <param name="setLaunderAction">Aklama eylemini makinelerin etkileşim noktasına veren geri çağırma
        /// (<c>MachinesController.LaunderAction</c>); Laundering, Machines'in bileşenini tanımaz.</param>
        public void Bind(EventBus bus, Treasury treasury, bool isHost, IRoleService roles, ILaunderingMachines machines,
            System.Action<ILaunderAction> setLaunderAction)
        {
            Unbind();
            if (_config == null || bus == null || treasury == null || machines == null)
            {
                return;
            }

            IsHost = isHost;
            Roles = roles;
            var rules = _config.CreateRules();
            Laundering = new MoneyLaundering(rules, bus, treasury, machines, roles, isHost);
            if (isHost)
            {
                Register = new CashRegister(rules, bus, treasury, roles);
            }

            setLaunderAction?.Invoke(Laundering);
        }

        private void Update()
        {
            if (IsHost && Register != null)
            {
                Register.Tick(Time.deltaTime);
            }
        }

        private void Unbind()
        {
            Laundering?.Dispose();
            Register?.Dispose();
            Laundering = null;
            Register = null;
            Roles = null;
        }

        private void OnDestroy() => Unbind();
    }
}
