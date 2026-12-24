using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;

namespace MrWashee.Bar
{
    /// <summary>
    /// Bar, düz C# ([docs/02](../../../../docs/02-roller.md#5-barmen--garson)): barmen bardan içki alır (elinde bir içki),
    /// masaya götürüp oradaki bir müşteriye verir. İçki kasaya kirli gelir (<c>drink</c>) getirir ve müşteriyi mutlu eder
    /// (<see cref="DrinkServed"/>, etkiyi Customers uygular). Gazinodan memnun (mutluluk ≥ eşik) çıkan müşteri bahşiş bırakır
    /// (<c>tip</c>, kirli). Barmen yoksa içki ve bahşiş yok (docs/10). Yalnızca host değiştirir.
    /// </summary>
    /// <remarks>
    /// Öneri: içki tek tek taşınır; barmen masaya içkiyi bırakınca o masada en az içki almış oturan müşteri alır
    /// (eşitse küçük koltuk sırası). Bahşiş miktarı <c>RunSeed.Derive("Bar")</c> ile aralıktan seçilir.
    /// </remarks>
    public sealed class BarService : IDisposable
    {
        private readonly BarRules _rules;
        private readonly EventBus _bus;
        private readonly Treasury _treasury;
        private readonly IRoleService _roles;
        private readonly Random _random;
        private readonly Dictionary<int, int> _seatOf = new Dictionary<int, int>();
        private readonly Dictionary<int, string> _types = new Dictionary<int, string>();
        private readonly Dictionary<int, int> _drinks = new Dictionary<int, int>();
        private readonly HashSet<PlayerId> _carrying = new HashSet<PlayerId>();
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        /// <param name="roles">Rol servisi; <c>null</c> ise (test sahnesi) herkes barmenlik yapabilir.</param>
        public BarService(BarRules rules, EventBus bus, Treasury treasury, IRoleService roles, Random random)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _roles = roles;

            _subscriptions.Add(_bus.Subscribe<CustomerRouted>(OnRouted));
            _subscriptions.Add(_bus.Subscribe<CustomerLeft>(OnLeft));
            _subscriptions.Add(_bus.Subscribe<PlayerLeft>(e =>
            {
                if (_carrying.Remove(e.Player))
                {
                    CarryingChanged?.Invoke();
                }
            }));
            _subscriptions.Add(_bus.Subscribe<DayStarted>(_ => ClearDay()));
            _subscriptions.Add(_bus.Subscribe<DayEnded>(_ => ClearDay()));
        }

        /// <summary>Elinde içki taşıyan oyuncular değişti (ağ katmanı herkese gösterir).</summary>
        public event Action CarryingChanged;

        public bool IsCarrying(PlayerId player) => _carrying.Contains(player);

        public IReadOnlyCollection<PlayerId> Carriers => _carrying;

        /// <summary>Host: taşıyıcı değiştiğinde ağ kümesine yalnızca farkları uygular.</summary>
        public static void SyncCarriers(BarService service, ISet<int> carriers)
        {
            foreach (var id in new List<int>(carriers))
            {
                if (service == null || !service.IsCarrying(new PlayerId(id)))
                {
                    carriers.Remove(id);
                }
            }

            if (service != null)
            {
                foreach (var player in service._carrying)
                {
                    carriers.Add(player.Value);
                }
            }
        }

        /// <summary>Bu oyuncu bardan içki alabilir mi (elinde içki yok)? Rol kilidi yok (docs/02, karar Ferhat 2026-12-19): herkes yapabilir.</summary>
        public bool CanTakeDrink(PlayerId actor) => !_carrying.Contains(actor);

        public bool TakeDrink(PlayerId actor)
        {
            if (!CanTakeDrink(actor))
            {
                return false;
            }

            _carrying.Add(actor);
            CarryingChanged?.Invoke();
            return true;
        }

        /// <summary>Masada (0'dan) şu an oturan/yönlendirilmiş müşteri sayısı.</summary>
        public int SeatedAt(int tableIndex)
        {
            var count = 0;
            foreach (var seat in _seatOf.Values)
            {
                if (seat / _rules.SeatsPerTable == tableIndex)
                {
                    count++;
                }
            }

            return count;
        }

        public bool CanServe(PlayerId actor, int tableIndex) =>
            _carrying.Contains(actor) && SeatedAt(tableIndex) > 0;

        /// <summary>
        /// Host: barmenin elindeki içkiyi masadaki bir müşteriye verir. Verilen müşterinin numarasını döner; veremezse 0.
        /// </summary>
        public int Serve(PlayerId actor, int tableIndex)
        {
            if (!CanServe(actor, tableIndex))
            {
                return 0;
            }

            var target = 0;
            var bestFullness = float.MaxValue;
            var bestSeat = int.MaxValue;
            foreach (var pair in _seatOf)
            {
                if (pair.Value / _rules.SeatsPerTable != tableIndex)
                {
                    continue;
                }

                var fullness = AppetiteOf(pair.Key).Fullness(DrinksOf(pair.Key));
                if (fullness < bestFullness || (fullness == bestFullness && pair.Value < bestSeat))
                {
                    target = pair.Key;
                    bestFullness = fullness;
                    bestSeat = pair.Value;
                }
            }

            if (target == 0)
            {
                return 0;
            }

            _carrying.Remove(actor);
            var number = DrinksOf(target) + 1;
            _drinks[target] = number;
            var appetite = AppetiteOf(target);
            if (appetite.Price > 0)
            {
                _treasury.Earn(MoneyKind.Dirty, appetite.Price, MoneyCategories.Drink);
            }

            var effective = number <= appetite.MaxEffective;
            _bus.Publish(new DrinkServed(target, number, effective ? appetite.MoodGain : 0f,
                effective ? appetite.PlayTimeBonus : 0f));
            CarryingChanged?.Invoke();
            return target;
        }

        private BarAppetite AppetiteOf(int customerId) =>
            _rules.AppetiteOf(_types.TryGetValue(customerId, out var type) ? type : null);

        public int DrinksOf(int customerId) => _drinks.TryGetValue(customerId, out var drinks) ? drinks : 0;

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private bool HasBartender() => _roles == null || _roles.TryGetPlayer(RoleId.Bartender, out _);

        private void OnRouted(CustomerRouted e)
        {
            if (e.Destination == CustomerDestination.Casino && e.SlotIndex >= 0)
            {
                _seatOf[e.CustomerId] = e.SlotIndex;
                _types[e.CustomerId] = e.TypeId;
            }
        }

        private void OnLeft(CustomerLeft e)
        {
            var wasSeated = _seatOf.Remove(e.CustomerId);
            _drinks.Remove(e.CustomerId);
            _types.Remove(e.CustomerId);
            if (!wasSeated || e.Reason != CustomerLeaveReason.Served || e.Mood < _rules.TipMoodThreshold || !HasBartender())
            {
                return;
            }

            var tip = _rules.TipMin + _random.Next(_rules.TipMax - _rules.TipMin + 1);
            if (tip <= 0)
            {
                return;
            }

            _treasury.Earn(MoneyKind.Dirty, tip, MoneyCategories.Tip);
            _bus.Publish(new TipLeft(e.CustomerId, tip));
        }

        private void ClearDay()
        {
            _seatOf.Clear();
            _drinks.Clear();
            _types.Clear();
            if (_carrying.Count > 0)
            {
                _carrying.Clear();
                CarryingChanged?.Invoke();
            }
        }
    }
}
