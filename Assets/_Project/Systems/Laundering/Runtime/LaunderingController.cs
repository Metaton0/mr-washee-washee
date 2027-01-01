using System.Collections.Generic;
using FishNet;
using FishNet.Managing;
using MrWashee.Customers;
using MrWashee.Economy;
using MrWashee.Machines;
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

        /// <summary>Ortadaki para çuvalları; yalnızca host'ta.</summary>
        public MoneySacks Sacks { get; private set; }

        public LaunderingConfig Config => _config;

        public IRoleService Roles { get; private set; }

        public bool IsHost { get; private set; }

        private readonly List<MoneySack> _spawned = new List<MoneySack>();
        private LaundryMachineInteractable[] _machines = new LaundryMachineInteractable[0];
        private NetworkManager _manager;
        private float _lookIn;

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
                Sacks = new MoneySacks(rules, bus, treasury, Laundering, roles);
                Sacks.Cleared += DespawnAll;
            }

            _machines = FindObjectsByType<LaundryMachineInteractable>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var machine in _machines)
            {
                MoneySpin.Attach(machine, _config);
            }

            setLaunderAction?.Invoke(Laundering);
        }

        private void Update()
        {
            if (IsHost && Register != null)
            {
                Register.Tick(Time.deltaTime);
                LookForCops();
            }
        }

        // ---- Para çuvalı (docs/04) ----

        /// <summary>Host: oyuncuya kasadan bir çuval doldurur; kirli para yoksa bir şey olmaz.</summary>
        public void GiveSack(PlayerId actor, Transform register)
        {
            if (Sacks == null || _config.SackPrefab == null || !Sacks.TryFill(out var id))
            {
                return;
            }

            var spot = register.position + register.forward * SackSpot.z + Vector3.up * SackSpot.y;
            var sack = Instantiate(_config.SackPrefab, spot, register.rotation);
            sack.Prepare(this, id, actor, Sacks.FillSeconds(actor));
            _spawned.Add(sack);
            _manager = _manager != null ? _manager : InstanceFinder.NetworkManager;
            if (_manager != null && _manager.IsServerStarted)
            {
                _manager.ServerManager.Spawn(sack.gameObject);
            }
        }

        /// <summary>Çuvalın dolduğu yer: kasanın önü, tezgah hizası (kasaya göre, m).</summary>
        private static readonly Vector3 SackSpot = new Vector3(0f, 1.05f, 0.45f);

        /// <summary>Bu noktadaki çuvalı alacak boş makine; yakında yoksa <c>null</c>. Her makinede sorulabilir (ipucu).</summary>
        public LaundryMachineInteractable FreeMachineNear(Vector3 point)
        {
            LaundryMachineInteractable found = null;
            var best = _config.SackIntakeDistance;
            foreach (var machine in _machines)
            {
                if (machine == null || !machine.isActiveAndEnabled || !machine.IsFree || !machine.TryGetComponent<Collider>(out var body))
                {
                    continue;
                }

                var distance = Vector3.Distance(body.ClosestPoint(point), point);
                if (distance <= best)
                {
                    best = distance;
                    found = machine;
                }
            }

            return found;
        }

        public LaundryMachineInteractable MachineAt(int index)
        {
            foreach (var machine in _machines)
            {
                if (machine != null && machine.MachineIndex == index)
                {
                    return machine;
                }
            }

            return null;
        }

        /// <summary>Host: çuvalı kaldırır.</summary>
        public void Despawn(MoneySack sack)
        {
            _spawned.Remove(sack);
            if (sack == null)
            {
                return;
            }

            if (_manager != null && _manager.IsServerStarted && sack.IsSpawned)
            {
                _manager.ServerManager.Despawn(sack.gameObject);
            }
            else
            {
                Destroy(sack.gameObject);
            }
        }

        private void DespawnAll()
        {
            foreach (var sack in _spawned.ToArray())
            {
                Despawn(sack);
            }

            _spawned.Clear();
        }

        private const float LookEverySeconds = 0.25f;
        private const float CopEyeHeight = 1.5f;

        private void LookForCops()
        {
            _lookIn -= Time.deltaTime;
            if (_lookIn > 0f || _spawned.Count == 0)
            {
                return;
            }

            _lookIn = LookEverySeconds;
            foreach (var customer in FindObjectsByType<CustomerAgent>(FindObjectsSortMode.None))
            {
                if (customer.TypeId != CustomerTypeIds.Cop)
                {
                    continue;
                }

                var eye = customer.transform.position + Vector3.up * CopEyeHeight;
                foreach (var sack in _spawned)
                {
                    if (sack != null && !sack.IsGoingIn && Vector3.Distance(eye, sack.transform.position) <= _config.CopSeeDistance && IsInSight(eye, customer, sack))
                    {
                        Sacks.SeenBy(sack.SackId, customer.CustomerId);
                    }
                }
            }
        }

        /// <summary>Arada duvar ya da tezgah yok. Kişiler (oyuncu, müşteri) görüşü kesmez.</summary>
        private static bool IsInSight(Vector3 eye, CustomerAgent cop, MoneySack sack)
        {
            var way = sack.transform.position - eye;
            foreach (var hit in Physics.RaycastAll(eye, way.normalized, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                var other = hit.transform;
                if (other.IsChildOf(cop.transform) || other.IsChildOf(sack.transform) || other.GetComponentInParent<CharacterController>() != null
                    || other.GetComponentInParent<CustomerAgent>() != null)
                {
                    continue;
                }

                return false;
            }

            return true;
        }

        private void Unbind()
        {
            if (Sacks != null)
            {
                Sacks.Cleared -= DespawnAll;
                Sacks.Dispose();
                Sacks = null;
            }

            Laundering?.Dispose();
            Register?.Dispose();
            Laundering = null;
            Register = null;
            Roles = null;
        }

        private void OnDestroy() => Unbind();
    }
}
