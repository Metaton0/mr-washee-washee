using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;

namespace MrWashee.Machines
{
    /// <summary>
    /// Paravan çamaşırhanenin makineleri, düz C# ([docs/02](../../../../docs/02-roller.md#1-çamaşırhaneci-kapı),
    /// [docs/10](../../../../docs/10-denge.md#çamaşır-makineleri-ve-aklama-machineconfig-launderingconfig)).
    /// Yalnızca host (<c>isAuthority</c>) değiştirir ve olay dinler; istemci <see cref="ApplySnapshot"/> uygular.
    /// </summary>
    /// <remarks>
    /// Akış (host): tezgahta makineye yönlendirilen müşteri (<see cref="CustomerRouted"/>) boş ve çalışan bir makineye
    /// alınır ve ücretini o anda öder (temiz; öneri, oyun testi). Yıkama süresi dolunca <see cref="LaundryWashed"/> yayınlanır,
    /// sonra bozulma zarı atılır. Bozuk makine yıkama almaz (gelir yok);
    /// çamaşırhaneci tamir edince tekrar çalışır.
    /// </remarks>
    public sealed class LaundromatMachines : ILaunderingMachines, IExpandableMachines, IKnockableMachines, IDisposable
    {
        private sealed class Machine
        {
            public MachineStatus Status;
            public float Remaining;
            public int CustomerId;

            /// <summary>Dönen aklama yükünün numarası; 0 = aklama yok (çamaşır ya da boş).</summary>
            public int LoadId;
            public PlayerId Repairer;
        }

        private readonly MachineRules _rules;
        private readonly EventBus _bus;
        private readonly Treasury _treasury;
        private readonly bool _isAuthority;
        private readonly Random _random;
        private readonly List<Machine> _machines;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        /// <param name="treasury">Host'ta ücretin gireceği kasa; istemcide <c>null</c> olabilir.</param>
        /// <param name="random">Bozulma zarı (<c>RunSeed.Derive("Machines")</c> ile kurulur; testte sabit tohum).</param>
        public LaundromatMachines(MachineRules rules, EventBus bus, Treasury treasury, bool isAuthority, Random random)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _isAuthority = isAuthority;

            if (_isAuthority)
            {
                _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
                _random = random ?? throw new ArgumentNullException(nameof(random));
            }

            _machines = new List<Machine>(rules.MaxMachines);
            for (var i = 0; i < rules.MachineCount; i++)
            {
                _machines.Add(new Machine { Status = MachineStatus.Idle });
            }

            if (_isAuthority)
            {
                _subscriptions.Add(_bus.Subscribe<DayStarted>(OnDayStarted));
                _subscriptions.Add(_bus.Subscribe<PowerChanged>(e => HasPower = e.IsOn));
                _subscriptions.Add(_bus.Subscribe<DayEventTriggered>(e =>
                {
                    if (string.Equals(e.EventId, RandomEventIds.MachineLeak, StringComparison.Ordinal))
                    {
                        Leak();
                    }
                }));
                _subscriptions.Add(_bus.Subscribe<CustomerRouted>(OnCustomerRouted));
            }
        }

        private ISupplies _supplies;

        /// <summary>Host: depodaki sarf malzemesi (Orders). Verilmezse ek kazanç yok.</summary>
        public void UseSupplies(ISupplies supplies) => _supplies = supplies;

        /// <summary>Her değişiklikten sonra (host'ta) ağ katmanının istemcilere yollaması için.</summary>
        public event Action<MachineStatus[]> SnapshotReady;

        public int Count => _machines.Count;

        public int MaxMachines => _rules.MaxMachines;

        /// <summary>
        /// Host: bir makine daha kurar ("Yeni çamaşır makinesi", docs/10). Yeni makine boşta başlar; sırası eski
        /// <see cref="Count"/>. <see cref="MaxMachines"/>'e ulaşıldıysa <c>false</c>.
        /// </summary>
        public bool TryAddMachine()
        {
            RequireAuthority();
            if (_machines.Count >= _rules.MaxMachines)
            {
                return false;
            }

            _machines.Add(new Machine { Status = MachineStatus.Idle });
            RaiseSnapshot();
            return true;
        }

        public int FreeWorkingCount
        {
            get
            {
                var count = 0;
                foreach (var machine in _machines)
                {
                    if (machine.Status == MachineStatus.Idle)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public MachineStatus GetStatus(int machineIndex) => Get(machineIndex).Status;

        public bool IsWorking(int machineIndex)
        {
            var status = Get(machineIndex).Status;
            return status == MachineStatus.Idle || status == MachineStatus.Washing;
        }

        /// <summary>Makineyi şu an tamir eden oyuncu; tamirde değilse <c>null</c>.</summary>
        public PlayerId? GetRepairer(int machineIndex)
        {
            var machine = Get(machineIndex);
            return machine.Status == MachineStatus.Repairing ? machine.Repairer : (PlayerId?)null;
        }

        /// <summary>Camda görünen çamaşır; aklama yükünde çamaşır yoktur.</summary>
        public LaundryLoad GetLaundry(int machineIndex)
        {
            var machine = Get(machineIndex);
            if (machine.Status != MachineStatus.Washing || machine.LoadId != 0)
            {
                return LaundryLoad.None;
            }

            return HasPower ? LaundryLoad.Turning : LaundryLoad.Stopped;
        }

        public bool IsFree(int machineIndex) => Get(machineIndex).Status == MachineStatus.Idle;

        public bool IsLaundering(int machineIndex)
        {
            var machine = Get(machineIndex);
            return machine.Status == MachineStatus.Washing && machine.LoadId != 0;
        }

        public int LaunderLoadCount
        {
            get
            {
                var count = 0;
                foreach (var machine in _machines)
                {
                    if (machine.Status == MachineStatus.Washing && machine.LoadId != 0)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        /// <summary>
        /// Host: boş ve çalışan makinede aklama yükü başlatır (süre <see cref="MachineRules.WashCycleSeconds"/> ×
        /// <paramref name="durationScale"/>; barmen kasiyerin yerine geçince daha yavaş, docs/10).
        /// Yük dönerken makine çamaşır müşterisi almaz; bitince ücret yerine <see cref="LaunderLoadFinished"/> yayınlanır.
        /// </summary>
        /// <exception cref="ArgumentOutOfRangeException"><paramref name="loadId"/> 0 ya da negatifse, süre çarpanı pozitif değilse.</exception>
        public bool TryStartLaunderLoad(int machineIndex, int loadId, float durationScale = 1f)
        {
            RequireAuthority();
            if (loadId <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(loadId), "Yük numarası pozitif olmalı.");
            }

            if (!(durationScale > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(durationScale), "Süre çarpanı pozitif olmalı.");
            }

            var machine = Get(machineIndex);
            if (machine.Status != MachineStatus.Idle)
            {
                return false;
            }

            machine.Status = MachineStatus.Washing;
            machine.Remaining = _rules.WashCycleSeconds * durationScale;
            machine.CustomerId = 0;
            machine.LoadId = loadId;
            RaiseSnapshot();
            return true;
        }

        public bool EndLaunderLoad(int machineIndex)
        {
            RequireAuthority();
            var machine = Get(machineIndex);
            if (machine.Status != MachineStatus.Washing || machine.LoadId == 0)
            {
                return false;
            }

            machine.Status = MachineStatus.Idle;
            machine.Remaining = 0f;
            machine.LoadId = 0;
            RaiseSnapshot();
            return true;
        }

        /// <summary>Kalan yıkama ya da tamir süresi (sn); diğer durumlarda 0.</summary>
        public float GetRemainingSeconds(int machineIndex) => Get(machineIndex).Remaining;

        /// <summary>
        /// Host: boş ve çalışan ilk makinede müşterinin yıkamasını başlatır. Yer yoksa <c>false</c> (gelir yok).
        /// </summary>
        public bool TryStartWash(int customerId, out int machineIndex) => TryStartWash(customerId, -1, out machineIndex);

        /// <summary>
        /// Yıkamayı başlatır; <paramref name="preferredIndex"/> (müşterinin yönlendirildiği makine) boş ve çalışıyorsa o makinede,
        /// değilse boş ve çalışan ilk makinede.
        /// </summary>
        public bool TryStartWash(int customerId, int preferredIndex, out int machineIndex)
        {
            RequireAuthority();
            if (preferredIndex >= 0 && preferredIndex < _machines.Count && _machines[preferredIndex].Status == MachineStatus.Idle)
            {
                StartWash(preferredIndex, customerId);
                machineIndex = preferredIndex;
                return true;
            }

            for (var i = 0; i < _machines.Count; i++)
            {
                if (_machines[i].Status != MachineStatus.Idle)
                {
                    continue;
                }

                StartWash(i, customerId);
                machineIndex = i;
                return true;
            }

            machineIndex = -1;
            return false;
        }

        /// <summary>Müşteri peşin öder: makine sonradan bozulsa da ücret kasada kalır.</summary>
        private void StartWash(int index, int customerId, bool selfService = false)
        {
            _machines[index].Status = MachineStatus.Washing;
            _machines[index].Remaining = _rules.WashCycleSeconds;
            _machines[index].CustomerId = customerId;
            _machines[index].LoadId = 0;
            var fee = selfService ? _rules.SelfServiceFee : _rules.LaundryFee;
            if (_supplies != null && _rules.DetergentBonus > 0)
            {
                fee += _supplies.Use(SupplyIds.Detergent, 1) * _rules.DetergentBonus;
            }

            if (fee > 0)
            {
                _treasury.Earn(MoneyKind.Clean, fee, MoneyCategories.LaundryFee);
            }

            RaiseSnapshot();
        }

        /// <summary>Bu makine şu an tamire başlanabilir mi (bozuk mu)?</summary>
        public bool CanRepair(int machineIndex) => Get(machineIndex).Status == MachineStatus.Broken;

        /// <summary>
        /// Host: bozuk makinenin tamirini başlatır; <see cref="MachineRules.RepairSeconds"/> sonra çalışır.
        /// Rol kontrolü (çamaşırhaneci) çağıran bağlayıcının işidir. <paramref name="durationScale"/>: süre çarpanı
        /// (çamaşırhanecinin yerine geçen barmen için <see cref="MachineConfig.StandInRepairScale"/>, docs/10).
        /// </summary>
        public bool TryStartRepair(int machineIndex, PlayerId actor, float durationScale = 1f)
        {
            RequireAuthority();
            var machine = Get(machineIndex);
            if (machine.Status != MachineStatus.Broken)
            {
                return false;
            }

            machine.Repairer = actor;
            var seconds = _rules.RepairSeconds * Math.Max(1f, durationScale);
            if (seconds <= 0f)
            {
                FinishRepair(machineIndex, machine);
                return true;
            }

            machine.Status = MachineStatus.Repairing;
            machine.Remaining = seconds;
            RaiseSnapshot();
            return true;
        }

        /// <summary>
        /// Host: çete kavgasında makine devrilir (docs/11), bozulur ve <see cref="MachineBroke"/> yayınlanır.
        /// Bozuk ya da tamirdeyse <c>false</c>.
        /// </summary>
        /// <remarks>
        /// Öneri: makine o sırada yıkıyorsa yıkama hemen biter (çamaşır ücreti ya da aklama yükü kaybolmaz), sonra bozulur.
        /// Böylece müşteri ve kasiyer tarafında yarım kalan iş olmaz; bedeli tamirdir.
        /// </remarks>
        public bool TryKnockOver(int machineIndex)
        {
            RequireAuthority();
            var machine = Get(machineIndex);
            if (machine.Status != MachineStatus.Idle && machine.Status != MachineStatus.Washing)
            {
                return false;
            }

            if (machine.Status == MachineStatus.Washing)
            {
                CompleteWash(machineIndex, machine);
            }

            machine.Status = MachineStatus.Broken;
            machine.Remaining = 0f;
            _bus.Publish(new MachineBroke(machineIndex));
            RaiseSnapshot();
            return true;
        }

        /// <summary>Elektrik var mı (docs/30, öneri). Yokken yıkama durur, kalan süresi korunur; tamir sürer.</summary>
        public bool HasPower { get; private set; } = true;

        /// <summary>
        /// Rastgele olay: çalışır makinelerden biri su kaçırıp bozulur, önce yıkayan. Dükkan kilitlenmesin diye tek çalışan makineye dokunmaz.
        /// </summary>
        private void Leak()
        {
            var working = new List<int>();
            for (var i = 0; i < _machines.Count; i++)
            {
                if (_machines[i].Status == MachineStatus.Idle || _machines[i].Status == MachineStatus.Washing)
                {
                    working.Add(i);
                }
            }

            if (working.Count < 2)
            {
                return;
            }

            var washing = working.FindAll(i => _machines[i].Status == MachineStatus.Washing);
            var pool = washing.Count > 0 ? washing : working;
            TryKnockOver(pool[_random.Next(pool.Count)]);
        }

        /// <summary>Host: zamanı ilerletir (yıkama ve tamir).</summary>
        public void Tick(float deltaSeconds)
        {
            RequireAuthority();
            if (!(deltaSeconds > 0f))
            {
                return;
            }

            for (var i = 0; i < _machines.Count; i++)
            {
                var machine = _machines[i];
                if (machine.Status != MachineStatus.Washing && machine.Status != MachineStatus.Repairing)
                {
                    continue;
                }

                if (!HasPower && machine.Status == MachineStatus.Washing)
                {
                    continue;
                }

                machine.Remaining -= deltaSeconds;
                if (machine.Remaining > 0f)
                {
                    continue;
                }

                machine.Remaining = 0f;
                if (machine.Status == MachineStatus.Washing)
                {
                    FinishWash(i, machine);
                }
                else
                {
                    FinishRepair(i, machine);
                }
            }
        }

        /// <summary>İstemci: host'tan gelen durumları uygular.</summary>
        public void ApplySnapshot(MachineStatus[] statuses)
        {
            if (_isAuthority)
            {
                throw new InvalidOperationException("Host kendi makinelerine anlık görüntü uygulamaz.");
            }

            if (statuses == null || statuses.Length < 1 || statuses.Length > _rules.MaxMachines)
            {
                throw new ArgumentException("Makine sayısı uyuşmuyor.", nameof(statuses));
            }

            // Host makine eklediyse (geliştirme) istemci de ekler.
            while (_machines.Count < statuses.Length)
            {
                _machines.Add(new Machine());
            }

            if (_machines.Count > statuses.Length)
            {
                _machines.RemoveRange(statuses.Length, _machines.Count - statuses.Length);
            }

            for (var i = 0; i < _machines.Count; i++)
            {
                _machines[i].Status = statuses[i];
            }
        }

        public MachineStatus[] CreateSnapshot()
        {
            var statuses = new MachineStatus[_machines.Count];
            for (var i = 0; i < _machines.Count; i++)
            {
                statuses[i] = _machines[i].Status;
            }

            return statuses;
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void OnDayStarted(DayStarted e)
        {
            if (e.DayNumber != 1)
            {
                return;
            }

            // 1. gün: ilk BrokenOnFirstDay makine bozuk, gerisi boşta başlar (docs/02, docs/10).
            for (var i = 0; i < _machines.Count; i++)
            {
                var machine = _machines[i];
                machine.Remaining = 0f;
                machine.CustomerId = 0;
                machine.LoadId = 0;
                machine.Status = i < _rules.BrokenOnFirstDay ? MachineStatus.Broken : MachineStatus.Idle;
            }

            RaiseSnapshot();
        }

        private void OnCustomerRouted(CustomerRouted e)
        {
            if (e.Destination == CustomerDestination.Machine && e.SlotIndex >= 0 &&
                e.SlotIndex < Count && IsFree(e.SlotIndex))
            {
                StartWash(e.SlotIndex, e.CustomerId, e.SelfService);
            }
        }

        private void FinishWash(int index, Machine machine)
        {
            CompleteWash(index, machine);
            if (_random.NextDouble() < _rules.BreakChancePerCycle)
            {
                machine.Status = MachineStatus.Broken;
                _bus.Publish(new MachineBroke(index));
            }

            RaiseSnapshot();
        }

        /// <summary>Yıkamayı bitirir: müşteri ya da aklama yükü olayı. Bozulma zarı ve anlık görüntü çağıranın işi.</summary>
        private void CompleteWash(int index, Machine machine)
        {
            var customerId = machine.CustomerId;
            var loadId = machine.LoadId;
            machine.CustomerId = 0;
            machine.LoadId = 0;
            machine.Status = MachineStatus.Idle;

            if (loadId != 0)
            {
                // Aklama yükü: ücret yok, parayı Laundering koyar.
                _bus.Publish(new LaunderLoadFinished(index, loadId));
            }
            else
            {
                _bus.Publish(new LaundryWashed(index, customerId));
            }
        }

        private void FinishRepair(int index, Machine machine)
        {
            machine.Status = MachineStatus.Idle;
            machine.Remaining = 0f;
            _bus.Publish(new MachineRepaired(index, machine.Repairer));
            RaiseSnapshot();
        }

        private Machine Get(int machineIndex)
        {
            if (machineIndex < 0 || machineIndex >= _machines.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(machineIndex));
            }

            return _machines[machineIndex];
        }

        private void RaiseSnapshot() => SnapshotReady?.Invoke(CreateSnapshot());

        private void RequireAuthority()
        {
            if (!_isAuthority)
            {
                throw new InvalidOperationException("Makineleri yalnızca host değiştirir.");
            }
        }
    }
}
