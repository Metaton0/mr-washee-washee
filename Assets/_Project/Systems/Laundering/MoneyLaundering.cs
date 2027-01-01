using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;

namespace MrWashee.Laundering
{
    /// <summary>
    /// Para aklama, düz C# ([docs/02](../../../../docs/02-roller.md#4-kasiyer-aklayıcı),
    /// [docs/04](../../../../docs/04-sistemler.md#para-aklama-yıkama),
    /// [docs/10](../../../../docs/10-denge.md#çamaşır-makineleri-ve-aklama-machineconfig-launderingconfig)).
    /// Para makineye çuvalla gelir (<see cref="MoneySacks"/>): boş bir makine en fazla <see cref="LaunderingRules.MaxLoadAmount"/> kirli para alır; yük bitince aynı
    /// tutar temiz olarak kasaya döner. Aynı anda <see cref="LaunderingRules.SafeConcurrentLoads"/>'tan fazla yük dönerken
    /// başlayan her yeni yük şüphe getirir. Yalnızca host değiştirir; istemci yalnızca <see cref="CanLaunder"/> sorar.
    /// </summary>
    /// <remarks>
    /// Kasiyer (ve yerine geçecek barmen) yoksa gün sonunda kalan kirli paranın <see cref="LaunderingRules.AutoLaunderShare"/>'ı
    /// kendiliğinden temize geçer, gerisi kaybolur; şüphe yok (docs/10).
    /// Öneri: gün bittiğinde hâlâ dönen yükler o an biter ve temiz para kasaya girer (gece makineler çalışmaya devam eder).
    /// Öneri: sepetten çıkan işaretli para kirli paranın üstünde durur; bir yük önce onu alır ve içinde işaretli para varsa
    /// şüphe artar (docs/11: +10). Kasiyerin işaretli parayı ayırması 5. gün sepet işinde (#30).
    /// </remarks>
    public sealed class MoneyLaundering : ILaunderAction, IDisposable
    {
        private readonly LaunderingRules _rules;
        private readonly EventBus _bus;
        private readonly Treasury _treasury;
        private readonly ILaunderingMachines _machines;
        private readonly IRoleService _roles;
        private readonly bool _isAuthority;
        private readonly Dictionary<int, Load> _loads = new Dictionary<int, Load>();
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private int _nextLoadId;

        private struct Load
        {
            public int MachineIndex;
            public int Amount;
        }

        /// <param name="treasury">Ortak kasa. İstemcide yetkisiz kasa (bakiye görüntüsü) verilir.</param>
        /// <param name="roles">Rol servisi; <c>null</c> ise (test sahnesi) herkes aklayabilir ve kendiliğinden aklama olmaz.</param>
        public MoneyLaundering(LaunderingRules rules, EventBus bus, Treasury treasury, ILaunderingMachines machines,
            IRoleService roles, bool isAuthority)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            _machines = machines ?? throw new ArgumentNullException(nameof(machines));
            _roles = roles;
            _isAuthority = isAuthority;

            if (_isAuthority)
            {
                _subscriptions.Add(_bus.Subscribe<LaunderLoadFinished>(OnLoadFinished));
                _subscriptions.Add(_bus.Subscribe<DayEnded>(_ => OnDayEnded()));
                _subscriptions.Add(_bus.Subscribe<BasketOpened>(OnBasketOpened));
                _subscriptions.Add(_bus.Subscribe<DayStarted>(_ => MarkedMoney = 0));
            }
        }

        /// <summary>Dönen yük sayısı.</summary>
        public int ActiveLoads => _loads.Count;

        /// <summary>Kirli paranın içinde duran işaretli para (₺, host).</summary>
        public int MarkedMoney { get; private set; }

        public bool CanLaunder(PlayerId actor) => _treasury.DirtyBalance > 0 && LaunderingRoles.CanAct(_roles, actor);

        /// <summary>Elde çuval yokken makineye E: hiçbir şey olmaz, ipucu kasayı söyler (docs/04 "Para çuvalı").</summary>
        bool ILaunderAction.TryLaunder(PlayerId actor, int machineIndex) => false;

        public bool TryLaunder(PlayerId actor, int machineIndex) => TryLaunder(actor, machineIndex, _rules.MaxLoadAmount, sackId: 0);

        /// <summary>Host: çuvaldaki parayı makineye koyar. Kasada o kadar kirli para kalmadıysa kalanı yıkanır.</summary>
        public bool TryLaunder(PlayerId actor, int machineIndex, int sackAmount, int sackId)
        {
            RequireAuthority();
            if (machineIndex < 0 || machineIndex >= _machines.Count || !_machines.IsFree(machineIndex) || !CanLaunder(actor))
            {
                return false;
            }

            var amount = Math.Min(Math.Min(_rules.MaxLoadAmount, sackAmount), _treasury.DirtyBalance);
            if (amount <= 0)
            {
                return false;
            }

            var overThreshold = _machines.LaunderLoadCount >= _rules.SafeConcurrentLoads;
            var scale = LaunderingRoles.IsStandIn(_roles, actor) ? _rules.StandInSlowdown : 1f;
            var loadId = ++_nextLoadId;
            if (!_machines.TryStartLaunderLoad(machineIndex, loadId, scale))
            {
                return false;
            }

            _treasury.Extract(amount, MoneyCategories.Laundering);
            _loads[loadId] = new Load { MachineIndex = machineIndex, Amount = amount };

            var marked = Math.Min(MarkedMoney, amount);
            MarkedMoney -= marked;

            _bus.Publish(new LaunderLoadStarted(machineIndex, amount, overThreshold, sackId));
            if (overThreshold)
            {
                _bus.Publish(new SuspicionIncident(SuspicionIncidentKind.LaunderingOverThreshold));
            }

            if (marked > 0)
            {
                _bus.Publish(new SuspicionIncident(SuspicionIncidentKind.MarkedMoneyLaundered));
            }

            return true;
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void OnLoadFinished(LaunderLoadFinished e)
        {
            if (!_loads.TryGetValue(e.LoadId, out var load))
            {
                return;
            }

            _loads.Remove(e.LoadId);
            Credit(load.MachineIndex, load.Amount);
        }

        private void OnDayEnded()
        {
            if (_loads.Count > 0)
            {
                var pending = new List<Load>(_loads.Values);
                _loads.Clear();
                foreach (var load in pending)
                {
                    _machines.EndLaunderLoad(load.MachineIndex);
                    Credit(load.MachineIndex, load.Amount);
                }
            }

            if (_roles == null || LaunderingRoles.HasCashier(_roles))
            {
                return;
            }

            var dirty = _treasury.DirtyBalance;
            if (dirty <= 0)
            {
                return;
            }

            var taken = _treasury.Extract(dirty, MoneyCategories.Laundering);
            MarkedMoney = 0;
            var clean = (int)Math.Round(taken * (decimal)_rules.AutoLaunderShare, MidpointRounding.AwayFromZero);
            if (clean > 0)
            {
                Credit(MoneyLaundered.NoMachine, clean);
            }
        }

        private void OnBasketOpened(BasketOpened e)
        {
            if (e.Content == BasketContent.MarkedMoney && e.Amount > 0)
            {
                MarkedMoney += e.Amount;
            }
        }

        private void Credit(int machineIndex, int amount)
        {
            if (amount <= 0)
            {
                return;
            }

            _treasury.Earn(MoneyKind.Clean, amount, MoneyCategories.Laundering);
            _bus.Publish(new MoneyLaundered(machineIndex, amount));
        }

        private void RequireAuthority()
        {
            if (!_isAuthority)
            {
                throw new InvalidOperationException("Aklamayı yalnızca host yapar.");
            }
        }
    }
}
