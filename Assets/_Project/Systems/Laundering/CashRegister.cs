using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;

namespace MrWashee.Laundering
{
    /// <summary>
    /// Kasiyerin yazar kasası, düz C# ([docs/02](../../../../docs/02-roller.md#4-kasiyer-aklayıcı),
    /// [docs/21](../../../../docs/21-kontroller-ve-arayuz.md#yazar-kasa)): gazinoda oyununu bitirip çıkan müşterinin fişi
    /// kasada bekler, kasiyer "nakite çevir" deyince bekleyen fişlerin komisyonu kasaya (kirli) girer.
    /// </summary>
    /// <remarks>
    /// Öneri: fiş <see cref="LaunderingRules.CashOutTicketSeconds"/> bekler; süre dolarsa müşteri kendi çıkar, komisyon
    /// yok. Kasiyer (ve yerine geçecek barmen) yoksa fiş hiç oluşmaz (docs/10: "müşteriler kendi çıkar, kasiyer komisyonu
    /// yok"). Komisyon tutarı docs/10'da yok; <see cref="LaunderingRules.CashOutCommission"/> öneri.
    /// Yalnızca host değiştirir.
    /// </remarks>
    public sealed class CashRegister : IDisposable
    {
        private readonly LaunderingRules _rules;
        private readonly EventBus _bus;
        private readonly Treasury _treasury;
        private readonly IRoleService _roles;
        private readonly HashSet<int> _casinoCustomers = new HashSet<int>();
        private readonly List<float> _tickets = new List<float>();
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        public CashRegister(LaunderingRules rules, EventBus bus, Treasury treasury, IRoleService roles)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            _roles = roles;

            _subscriptions.Add(_bus.Subscribe<CustomerRouted>(OnRouted));
            _subscriptions.Add(_bus.Subscribe<CustomerLeft>(OnLeft));
            _subscriptions.Add(_bus.Subscribe<DayEnded>(_ => Clear()));
            _subscriptions.Add(_bus.Subscribe<DayStarted>(_ => Clear()));
        }

        /// <summary>Kasada bekleyen fiş sayısı.</summary>
        public int PendingTickets => _tickets.Count;

        public bool CanCashOut(PlayerId actor) => _tickets.Count > 0 && LaunderingRoles.CanAct(_roles, actor);

        /// <summary>Host: bekleyen tüm fişleri nakite çevirir; kasaya giren komisyonu döner (yetkisi yoksa ya da fiş yoksa 0).</summary>
        public int CashOut(PlayerId actor)
        {
            if (!CanCashOut(actor))
            {
                return 0;
            }

            var total = checked(_tickets.Count * _rules.CashOutCommission);
            _tickets.Clear();
            if (total > 0)
            {
                _treasury.Earn(MoneyKind.Dirty, total, MoneyCategories.CashOut);
            }

            Publish();
            return total;
        }

        /// <summary>Host: fişlerin bekleme süresini ilerletir.</summary>
        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds > 0f) || _tickets.Count == 0)
            {
                return;
            }

            var removed = 0;
            for (var i = _tickets.Count - 1; i >= 0; i--)
            {
                _tickets[i] -= deltaSeconds;
                if (_tickets[i] <= 0f)
                {
                    _tickets.RemoveAt(i);
                    removed++;
                }
            }

            if (removed > 0)
            {
                Publish();
            }
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void OnRouted(CustomerRouted e)
        {
            if (e.Destination == CustomerDestination.Casino)
            {
                _casinoCustomers.Add(e.CustomerId);
            }
            else
            {
                _casinoCustomers.Remove(e.CustomerId); // Gazinoya bakıp çamaşırına dönen fiş bırakmaz.
            }
        }

        private void OnLeft(CustomerLeft e)
        {
            if (!_casinoCustomers.Remove(e.CustomerId) || e.Reason != CustomerLeaveReason.Served)
            {
                return;
            }

            if (!LaunderingRoles.HasCashier(_roles))
            {
                return;
            }

            _tickets.Add(_rules.CashOutTicketSeconds);
            Publish();
        }

        private void Clear()
        {
            _casinoCustomers.Clear();
            if (_tickets.Count == 0)
            {
                return;
            }

            _tickets.Clear();
            Publish();
        }

        private void Publish() => _bus.Publish(new CashOutQueueChanged(_tickets.Count));
    }
}
