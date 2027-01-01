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
        private readonly HashSet<int> _atBar = new HashSet<int>();
        private readonly Dictionary<int, string> _types = new Dictionary<int, string>();
        private readonly Dictionary<int, int> _drinks = new Dictionary<int, int>();
        private readonly HashSet<PlayerId> _carrying = new HashSet<PlayerId>();
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly List<int> _wishCandidates = new List<int>();
        private float _barTimer;
        private float _wishTimer;

        /// <param name="roles">Rol servisi; <c>null</c> ise (test sahnesi) herkes barmenlik yapabilir.</param>
        public BarService(BarRules rules, EventBus bus, Treasury treasury, IRoleService roles, Random random)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _roles = roles;
            _wishTimer = NextWishGap();

            _subscriptions.Add(_bus.Subscribe<CustomerRouted>(OnRouted));
            _subscriptions.Add(_bus.Subscribe<CustomerLeft>(OnLeft));
            _subscriptions.Add(_bus.Subscribe<CustomerPlaceChanged>(OnPlaceChanged));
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

        private ISupplies _supplies;

        /// <summary>Host: depodaki sarf malzemesi (Orders). Verilmezse ek kazanç yok.</summary>
        public void UseSupplies(ISupplies supplies) => _supplies = supplies;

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

        /// <summary>Host: elindeki içkiyi bırakır (tezgaha geri koyar ya da yere). İçki satılmadığı için para değişmez.</summary>
        public bool PutDown(PlayerId actor)
        {
            if (!_carrying.Remove(actor))
            {
                return false;
            }

            CarryingChanged?.Invoke();
            return true;
        }

        /// <summary>Masada oynayacak kimse bulamayıp barda bekleyen müşteri sayısı.</summary>
        public int WaitingAtBar => _atBar.Count;

        /// <summary>
        /// Host: barda bekleyenler kendi içkisini alır; her aralıkta kişi başına <see cref="BarRules.BarWaitIncome"/> kirli gelir
        /// (<c>drink</c>). Masadaki kumardan az kazandırır (öneri, oyun testi).
        /// </summary>
        public void Tick(float deltaSeconds)
        {
            TickWish(deltaSeconds);
            if (_atBar.Count == 0 || _rules.BarWaitIncome <= 0 || !(deltaSeconds > 0f))
            {
                _barTimer = _atBar.Count == 0 ? 0f : _barTimer;
                return;
            }

            _barTimer += deltaSeconds;
            while (_barTimer >= _rules.BarWaitSeconds)
            {
                _barTimer -= _rules.BarWaitSeconds;
                _treasury.Earn(MoneyKind.Dirty, _atBar.Count * _rules.BarWaitIncome, MoneyCategories.Drink);
            }
        }

        /// <summary>Şu an içki bekleyen müşteri; yoksa 0.</summary>
        public int WishingCustomer { get; private set; }

        /// <summary>Arada bir masadakilerden biri içki ister; masada kimse yokken sayaç durur.</summary>
        private void TickWish(float deltaSeconds)
        {
            if (_rules.WishSeconds <= 0f || !(deltaSeconds > 0f) || _seatOf.Count == 0)
            {
                return;
            }

            _wishTimer -= deltaSeconds;
            if (_wishTimer > 0f)
            {
                return;
            }

            if (WishingCustomer != 0)
            {
                EndWish(false);
                return;
            }

            _wishCandidates.Clear();
            foreach (var customer in _seatOf.Keys)
            {
                if (DrinksOf(customer) < AppetiteOf(customer).MaxEffective)
                {
                    _wishCandidates.Add(customer);
                }
            }

            if (_wishCandidates.Count == 0)
            {
                _wishTimer = NextWishGap();
                return;
            }

            _wishCandidates.Sort(); // Aynı tohum aynı kişiyi seçsin.
            WishingCustomer = _wishCandidates[_random.Next(_wishCandidates.Count)];
            _wishTimer = _rules.WishSeconds;
            _bus.Publish(new DrinkWished(WishingCustomer, _rules.WishSeconds));
        }

        private void EndWish(bool inTime)
        {
            if (WishingCustomer == 0)
            {
                return;
            }

            var customer = WishingCustomer;
            WishingCustomer = 0;
            _wishTimer = NextWishGap();
            _bus.Publish(new DrinkWishEnded(customer, inTime));
        }

        private float NextWishGap() => _rules.WishSeconds <= 0f
            ? 0f
            : _rules.WishGapMin + ((float)_random.NextDouble() * (_rules.WishGapMax - _rules.WishGapMin));

        private void Unseat(int customerId)
        {
            _seatOf.Remove(customerId);
            if (customerId == WishingCustomer)
            {
                EndWish(false);
            }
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

            if (WishingCustomer != 0 && _seatOf[WishingCustomer] / _rules.SeatsPerTable == tableIndex)
            {
                target = WishingCustomer; // İsteyen varken içki ona gider.
            }

            return target != 0 && ServeTo(actor, target) ? target : 0;
        }

        /// <summary>Host: barmenin elindeki içkiyi masada oturan bu müşteriye verir.</summary>
        public bool ServeTo(PlayerId actor, int target)
        {
            if (!_carrying.Contains(actor) || !_seatOf.ContainsKey(target))
            {
                return false;
            }

            _carrying.Remove(actor);
            var number = DrinksOf(target) + 1;
            _drinks[target] = number;
            var appetite = AppetiteOf(target);
            var price = appetite.Price;
            if (_supplies != null && _rules.CrateDrinkBonus > 0)
            {
                price += _supplies.Use(SupplyIds.DrinksCrate, 1) * _rules.CrateDrinkBonus;
            }

            var inTime = target == WishingCustomer;
            if (inTime)
            {
                price += _rules.WishBonus;
            }

            if (price > 0)
            {
                _treasury.Earn(MoneyKind.Dirty, price, MoneyCategories.Drink);
            }

            var effective = number <= appetite.MaxEffective;
            _bus.Publish(new DrinkServed(target, number, effective ? appetite.MoodGain : 0f,
                effective ? appetite.PlayTimeBonus : 0f));
            if (inTime)
            {
                EndWish(true);
            }

            CarryingChanged?.Invoke();
            return true;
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
            else
            {
                Unseat(e.CustomerId); // Gazinoya bakıp çamaşırına dönen artık masada değil.
            }
        }

        private void OnPlaceChanged(CustomerPlaceChanged e)
        {
            _atBar.Remove(e.CustomerId);
            _types[e.CustomerId] = e.TypeId;
            if (e.Place == CasinoPlace.Table && e.SeatIndex >= 0)
            {
                _seatOf[e.CustomerId] = e.SeatIndex;
                return;
            }

            Unseat(e.CustomerId);
            if (e.Place == CasinoPlace.Bar)
            {
                _atBar.Add(e.CustomerId);
            }
        }

        private void OnLeft(CustomerLeft e)
        {
            var wasSeated = _seatOf.ContainsKey(e.CustomerId) | _atBar.Remove(e.CustomerId);
            Unseat(e.CustomerId);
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
            EndWish(false);
            _wishTimer = NextWishGap();
            _seatOf.Clear();
            _atBar.Clear();
            _barTimer = 0f;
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
