using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;

namespace MrWashee.Suspicion
{
    /// <summary>
    /// Polis rüşveti ve baskın (düz C#, yalnızca host). docs/04 "Şüphe barı ve polis", docs/10 "Rüşvet ve baskın".
    /// <list type="bullet">
    /// <item>Şüphe dolunca (100) rüşvet dönemi başlar; fazla 0 ve şüphe <see cref="BribeRules.EndsBelow"/> altındaysa
    /// gün sonunda biter.</item>
    /// <item>Gün sonunda ertesi günün rüşveti hesaplanır ve <see cref="PoliceBribeDue"/> ile duyurulur.</item>
    /// <item>Gün başında o tutar kasadan alınır (<see cref="Treasury.Extract"/>, kalem <c>police_bribe</c>).
    /// Kasadaki toplam para yetmezse <see cref="VenueRaided"/>: baskın.</item>
    /// </list>
    /// </summary>
    public sealed class PoliceBribe : IDisposable
    {
        private readonly BribeRules _rules;
        private readonly SuspicionMeter _meter;
        private readonly Treasury _treasury;
        private readonly EventBus _bus;
        private readonly Func<float> _baseMultiplier;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        /// <param name="baseMultiplier">
        /// İsteğe bağlı: o anki oyuncu sayısının taban çarpanı (Roles <c>PlayerScaling.ExtortionBase</c>). Verilmezse
        /// <see cref="BribeRules.BaseMultiplier"/> kullanılır.
        /// </param>
        public PoliceBribe(BribeRules rules, SuspicionMeter meter, Treasury treasury, EventBus bus, Func<float> baseMultiplier = null)
        {
            _baseMultiplier = baseMultiplier;
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _meter = meter ?? throw new ArgumentNullException(nameof(meter));
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));

            if (!meter.IsAuthority)
            {
                throw new InvalidOperationException("Rüşvet yalnızca host'ta kurulur.");
            }

            _subscriptions.Add(_bus.Subscribe<SuspicionChanged>(OnSuspicionChanged));
            _subscriptions.Add(_bus.Subscribe<DayEnded>(OnDayEnded));
            _subscriptions.Add(_bus.Subscribe<DayStarted>(OnDayStarted));
        }

        /// <summary>Rüşvet dönemi sürüyor mu.</summary>
        public bool IsBribing { get; private set; }

        /// <summary>Bir sonraki gün başında alınacak rüşvet. 0 = yok.</summary>
        public int PendingAmount { get; private set; }

        /// <summary>Baskın oldu mu (oyun bitti).</summary>
        public bool IsRaided { get; private set; }

        /// <summary>
        /// Kayıttan dönüş: dönem durumu geri gelir. <paramref name="pendingAmount"/> kayıttaki bekleyen rüşvettir
        /// (gün başı kaydında 0: o günün rüşveti zaten ödendi, devamda ikinci kez alınmaz). Kayıtta yoksa (null, eski kayıt)
        /// ertesi günün rüşveti kayıttaki şüpheden yeniden hesaplanır.
        /// </summary>
        internal void RestoreState(bool bribing, int? pendingAmount = null)
        {
            IsBribing = bribing || _meter.Value >= SuspicionRules.MaxValue;
            PendingAmount = pendingAmount.HasValue ? Math.Max(0, pendingAmount.Value) : IsBribing ? CurrentAmount() : 0;
        }

        private int CurrentAmount() =>
            _baseMultiplier != null ? _rules.Amount(_meter.Excess, _baseMultiplier()) : _rules.Amount(_meter.Excess);

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void OnSuspicionChanged(SuspicionChanged e)
        {
            // Gün içinde bir an bile dolarsa dönem başlar (docs/04: "Şüphe dolarsa").
            if (e.Value >= SuspicionRules.MaxValue)
            {
                IsBribing = true;
            }
        }

        private void OnDayEnded(DayEnded e)
        {
            if (IsRaided)
            {
                return;
            }

            if (_meter.Value >= SuspicionRules.MaxValue)
            {
                IsBribing = true;
            }
            else if (IsBribing && _meter.Excess <= 0f && _meter.Value < _rules.EndsBelow)
            {
                IsBribing = false;
            }

            var nextDay = e.DayNumber + 1;
            PendingAmount = IsBribing && nextDay >= _rules.FirstDay ? CurrentAmount() : 0;
            _bus.Publish(new PoliceBribeDue(nextDay, PendingAmount));
        }

        private void OnDayStarted(DayStarted e)
        {
            var amount = PendingAmount;
            if (IsRaided || amount <= 0 || e.DayNumber < _rules.FirstDay)
            {
                return;
            }

            var available = (long)_treasury.CleanBalance + _treasury.DirtyBalance;
            if (available < amount)
            {
                // Öneri: baskında para alınmaz; oyun biter.
                IsRaided = true;
                _bus.Publish(new VenueRaided(e.DayNumber, amount, (int)Math.Min(int.MaxValue, available)));
                return;
            }

            var paid = _treasury.Extract(amount, MoneyCategories.PoliceBribe);
            PendingAmount = 0;
            _bus.Publish(new PoliceBribePaid(e.DayNumber, paid));
        }
    }
}
