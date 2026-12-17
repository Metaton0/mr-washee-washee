using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;

namespace MrWashee.Baskets
{
    /// <summary>
    /// Tezgahtaki sepetler, düz C# ([docs/11](../../../../docs/11-npc.md#sepetli-npc),
    /// [docs/04](../../../../docs/04-sistemler.md#sepetli-npcler)). Yalnızca host değiştirir ve olay dinler.
    /// </summary>
    /// <remarks>
    /// Akış (host): gün olayı <see cref="BasketEventIds.Arrives"/> gelince tezgaha bir sepet bırakılır
    /// (<see cref="BasketDelivered"/>). Oyuncu açınca <see cref="BasketRules.OpenSeconds"/> süren açılış başlar
    /// (<see cref="BasketOpeningStarted"/>), bitince içerik belli olur (<see cref="BasketOpened"/>): para kasaya kirli girer;
    /// çamaşırın ücreti gün sonunda sahibi alırken temiz girer. İçerik ve miktar oyunun tohumundan
    /// (<c>"Baskets/dayN"</c>); oyunun ilk sepeti garanti para dolu (docs/11).
    /// </remarks>
    public sealed class BasketCounter : IDisposable
    {
        private sealed class Basket
        {
            public int Id;
            public BasketContent Content;
            public int Amount;
            public bool IsOpening;
            public bool IsOpened;
            public float Remaining;
        }

        private readonly BasketRules _rules;
        private readonly EventBus _bus;
        private readonly Treasury _treasury;
        private readonly RunSeed _seed;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly List<Basket> _baskets = new List<Basket>();

        private Random _dayRandom;
        private int _day;
        private bool _extraRolledToday;
        private float _extraCountdown = -1f;

        /// <param name="basketsDeliveredBefore">Önceki günlerde gelen sepet sayısı (kayıttan); 0 ise ilk sepet garanti para.</param>
        public BasketCounter(BasketRules rules, EventBus bus, Treasury treasury, RunSeed seed, int basketsDeliveredBefore = 0)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            _seed = seed;
            DeliveredCount = Math.Max(0, basketsDeliveredBefore);

            _subscriptions.Add(_bus.Subscribe<DayStarted>(OnDayStarted));
            _subscriptions.Add(_bus.Subscribe<DayEventTriggered>(OnDayEvent));
            // Sepetli NPC (Customers) tezgaha varınca sepet bırakılır; gün olayıyla aynı yol.
            _subscriptions.Add(_bus.Subscribe<BasketCarrierArrived>(_ => Deliver()));
            _subscriptions.Add(_bus.Subscribe<DayEnded>(OnDayEnded));
        }

        /// <summary>Bu oyunda bugüne kadar gelen sepet sayısı (kayıtta tutulabilir).</summary>
        public int DeliveredCount { get; private set; }

        /// <summary>Bugün açılmış tuzak sepetlerden gelen işaretli para (kasiyer/aklama, #20).</summary>
        public int MarkedMoneyToday { get; private set; }

        /// <summary>Tezgahta duran (henüz sahibine verilmemiş) sepetler.</summary>
        public IReadOnlyList<int> BasketIds
        {
            get
            {
                var ids = new List<int>(_baskets.Count);
                foreach (var basket in _baskets)
                {
                    ids.Add(basket.Id);
                }

                return ids;
            }
        }

        public bool CanOpen(int basketId)
        {
            var basket = Find(basketId);
            return basket != null && !basket.IsOpening && !basket.IsOpened;
        }

        public bool IsOpened(int basketId) => Find(basketId)?.IsOpened ?? false;

        /// <summary>Host: sepeti açmaya başlar. Açılamıyorsa <c>false</c>.</summary>
        public bool TryOpen(int basketId)
        {
            var basket = Find(basketId);
            if (basket == null || basket.IsOpening || basket.IsOpened)
            {
                return false;
            }

            basket.IsOpening = true;
            basket.Remaining = _rules.OpenSeconds;
            _bus.Publish(new BasketOpeningStarted(basket.Id, _rules.OpenSeconds));

            if (_rules.OpenSeconds <= 0f)
            {
                FinishOpening(basket);
            }

            return true;
        }

        /// <summary>Host: zamanı ilerletir (açılış, ek sepet).</summary>
        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds > 0f))
            {
                return;
            }

            // Ek sepet sayacı önce işlenir: bu tick'te biten açılışın kurduğu sayaç aynı tick'te azalmasın.
            if (_extraCountdown >= 0f)
            {
                _extraCountdown -= deltaSeconds;
                if (_extraCountdown < 0f)
                {
                    _extraCountdown = -1f;
                    Deliver();
                }
            }

            foreach (var basket in _baskets.ToArray())
            {
                if (!basket.IsOpening)
                {
                    continue;
                }

                basket.Remaining -= deltaSeconds;
                if (basket.Remaining <= 0f)
                {
                    FinishOpening(basket);
                }
            }
        }

        /// <summary>Host: tezgaha bir sepet bırakır ve içeriğini (gizli) belirler. Yeni sepetin numarasını döner.</summary>
        public int Deliver()
        {
            EnsureDay();
            var isFirstEver = DeliveredCount == 0;
            DeliveredCount++;

            var content = isFirstEver ? BasketContent.Money : RollContent();
            var amount = content == BasketContent.Laundry ? 0 : _dayRandom.Next(_rules.MoneyMin, _rules.MoneyMax + 1);
            var basket = new Basket { Id = DeliveredCount, Content = content, Amount = amount };
            _baskets.Add(basket);
            _bus.Publish(new BasketDelivered(basket.Id, _day));
            return basket.Id;
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private BasketContent RollContent()
        {
            var roll = _dayRandom.NextDouble();
            if (_day < _rules.LaterFromDay)
            {
                return roll < _rules.EarlyLaundryChance ? BasketContent.Laundry : BasketContent.Money;
            }

            if (roll < _rules.LaterLaundryChance)
            {
                return BasketContent.Laundry;
            }

            return roll < _rules.LaterLaundryChance + _rules.LaterMarkedChance ? BasketContent.MarkedMoney : BasketContent.Money;
        }

        private void FinishOpening(Basket basket)
        {
            basket.IsOpening = false;
            basket.IsOpened = true;
            basket.Remaining = 0f;

            if (basket.Content != BasketContent.Laundry && basket.Amount > 0)
            {
                _treasury.Earn(MoneyKind.Dirty, basket.Amount, MoneyCategories.BasketMoney);
                if (basket.Content == BasketContent.MarkedMoney)
                {
                    MarkedMoneyToday += basket.Amount;
                }
            }

            _bus.Publish(new BasketOpened(basket.Id, basket.Content, basket.Amount));

            // docs/11: 5. günde ilk sepetten sonra %30 ihtimalle bir sepetli daha gelir.
            if (_day == _rules.ExtraBasketDay && !_extraRolledToday)
            {
                _extraRolledToday = true;
                if (_dayRandom.NextDouble() < _rules.ExtraBasketChance)
                {
                    _extraCountdown = _rules.ExtraBasketDelaySeconds;
                }
            }
        }

        private void OnDayStarted(DayStarted e)
        {
            _day = e.DayNumber;
            _dayRandom = new Random(_seed.Derive("Baskets/day" + e.DayNumber));
            _extraRolledToday = false;
            _extraCountdown = -1f;
            MarkedMoneyToday = 0;
        }

        private void OnDayEvent(DayEventTriggered e)
        {
            if (string.Equals(e.EventId, BasketEventIds.Arrives, StringComparison.Ordinal))
            {
                Deliver();
            }
        }

        private void OnDayEnded(DayEnded e)
        {
            // Öneri: Sahibi gün sonunda sepetini alır. Açılmış çamaşır sepeti yıkanmış sayılır ve ücreti temiz girer;
            // açılmamış sepet olduğu gibi gider (içindeki para da).
            foreach (var basket in _baskets)
            {
                if (basket.IsOpened && basket.Content == BasketContent.Laundry && _rules.LaundryFee > 0)
                {
                    _treasury.Earn(MoneyKind.Clean, _rules.LaundryFee, MoneyCategories.LaundryFee);
                }
            }

            _baskets.Clear();
            _extraCountdown = -1f;
        }

        private void EnsureDay()
        {
            if (_dayRandom == null)
            {
                // Gün başlamadan (ör. testte) gelen sepet: 0. gün dizisi.
                _dayRandom = new Random(_seed.Derive("Baskets/day" + _day));
            }
        }

        private Basket Find(int basketId)
        {
            foreach (var basket in _baskets)
            {
                if (basket.Id == basketId)
                {
                    return basket;
                }
            }

            return null;
        }
    }
}
