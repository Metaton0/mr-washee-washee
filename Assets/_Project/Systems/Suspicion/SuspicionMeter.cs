using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Suspicion
{
    /// <summary>
    /// Şüphe barı, düz C# ([docs/04](../../../../docs/04-sistemler.md#şüphe-barı-ve-polis),
    /// [docs/10](../../../../docs/10-denge.md#şüphe-suspicionconfig)). Yalnızca host (<c>isAuthority</c>) değiştirir:
    /// host'ta <see cref="BrawlHappened"/>, <see cref="ThrownOut"/>, <see cref="SuspicionIncident"/> ve
    /// <see cref="DayStarted"/> olaylarını dinler. İstemci host'tan gelen <see cref="SuspicionSnapshot"/>'ı uygular.
    /// Bar 1-3. günlerde arkada sayılır ama görünmez; <see cref="SuspicionRules.RevealDay"/>'den itibaren açılır.
    /// </summary>
    /// <remarks>
    /// Öneri (docs/10): Şüphe 100'e ulaşınca bar dolu kalır, sonraki artışlar <see cref="Excess"/> olarak birikir;
    /// düşüşler önce fazladan düşer.
    /// </remarks>
    public sealed class SuspicionMeter : IDisposable
    {
        private readonly SuspicionRules _rules;
        private readonly EventBus _bus;
        private readonly bool _isAuthority;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();

        private float _customerReliefToday;
        private readonly IncidentWatch _watch;

        public SuspicionMeter(SuspicionRules rules, EventBus bus, bool isAuthority)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _isAuthority = isAuthority;

            if (_isAuthority)
            {
                _subscriptions.Add(_bus.Subscribe<DayStarted>(OnDayStarted));
                _subscriptions.Add(_bus.Subscribe<BrawlHappened>(OnBrawlHappened));
                _subscriptions.Add(_bus.Subscribe<ThrownOut>(_ => Change(_rules.ThrownOut)));
                _subscriptions.Add(_bus.Subscribe<SuspicionIncident>(OnIncident));

                // Başka sistemlerin olaylarından çıkan şüphe olayları (çamaşır müşterisi, şifresiz giriş, polis yakınında aklama).
                _watch = new IncidentWatch(_bus);
            }
        }

        /// <summary>Bar değeri, 0-100.</summary>
        public float Value { get; private set; }

        /// <summary>Bar doluyken biriken fazla (öneri; rüşvet hesabı bunu kullanır).</summary>
        public float Excess { get; private set; }

        /// <summary>Son başlayan gün; 0: henüz gün başlamadı.</summary>
        public int CurrentDay { get; private set; }

        /// <summary>Bar oyunculara görünüyor mu.</summary>
        public bool IsRevealed => CurrentDay >= _rules.RevealDay;

        public SuspicionLevel Level => _rules.GetLevel(Value);

        public bool IsAuthority => _isAuthority;

        /// <summary>Her değişiklikten sonra (host'ta) ağ katmanının istemcilere yollaması için.</summary>
        public event Action<SuspicionSnapshot> SnapshotReady;

        public SuspicionSnapshot CreateSnapshot() => new SuspicionSnapshot(Value, Excess, CurrentDay);

        /// <summary>İstemci: host'tan gelen durumu uygular ve <see cref="SuspicionChanged"/> yayınlar.</summary>
        public void ApplySnapshot(SuspicionSnapshot snapshot)
        {
            if (_isAuthority)
            {
                throw new InvalidOperationException("Host kendi şüphesine anlık görüntü uygulamaz.");
            }

            Value = Clamp(snapshot.Value);
            Excess = Math.Max(0f, snapshot.Excess);
            CurrentDay = Math.Max(0, snapshot.CurrentDay);
            PublishChanged();
        }

        /// <summary>
        /// Host: kayıttan yüklerken değeri doğrudan ayarlar. Yalnızca <see cref="SuspicionSaveable"/> çağırır.
        /// </summary>
        internal void RestoreState(float value, float excess, int currentDay)
        {
            RequireAuthority();
            CurrentDay = currentDay;
            Value = Clamp(value);
            Excess = Value >= SuspicionRules.MaxValue ? Math.Max(0f, excess) : 0f;
            RaiseChanged();
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
            _watch?.Dispose();
        }

        private void OnDayStarted(DayStarted e)
        {
            var newDay = e.DayNumber > CurrentDay;
            CurrentDay = e.DayNumber;
            _customerReliefToday = 0f;

            if (newDay && e.DayNumber > 1)
            {
                // Her gece (gün başında) düşer; 1. günden önce gece yok.
                ApplyDelta(-_rules.NightlyDecay);
            }

            // Gün değiştiği için görünürlük de değişmiş olabilir: her gün başında yayınla.
            RaiseChanged();
        }

        private void OnBrawlHappened(BrawlHappened e)
        {
            // docs/10'da yalnızca büyük arbede şüphe artırır; küçük kavganın sonucu (dışarı atma) ThrownOut'la gelir.
            if (e.Scale == BrawlScale.Major)
            {
                Change(_rules.MajorBrawl);
            }
        }

        private void OnIncident(SuspicionIncident e)
        {
            var delta = _rules.GetIncidentDelta(e.Kind);

            if (e.Kind == SuspicionIncidentKind.LaundryCustomerServed && delta < 0f)
            {
                // Normal müşteri düşüşü günde en fazla CustomerServedDailyCap.
                var room = Math.Max(0f, _rules.CustomerServedDailyCap - _customerReliefToday);
                var relief = Math.Min(-delta, room);
                if (relief <= 0f)
                {
                    return;
                }

                _customerReliefToday += relief;
                delta = -relief;
            }

            Change(delta);
        }

        private void Change(float delta)
        {
            if (ApplyDelta(delta))
            {
                RaiseChanged();
            }
        }

        /// <summary>Değişimi uygular; bir şey değiştiyse <c>true</c>.</summary>
        private bool ApplyDelta(float delta)
        {
            if (delta == 0f || float.IsNaN(delta))
            {
                return false;
            }

            var oldValue = Value;
            var oldExcess = Excess;

            if (delta > 0f)
            {
                var room = SuspicionRules.MaxValue - Value;
                var toBar = Math.Min(delta, room);
                Value += toBar;
                Excess += delta - toBar;
            }
            else
            {
                var amount = -delta;
                var fromExcess = Math.Min(amount, Excess);
                Excess -= fromExcess;
                Value = Math.Max(0f, Value - (amount - fromExcess));
            }

            return oldValue != Value || oldExcess != Excess;
        }

        private void RaiseChanged()
        {
            PublishChanged();
            SnapshotReady?.Invoke(CreateSnapshot());
        }

        private void PublishChanged() => _bus.Publish(new SuspicionChanged(Value, Excess, IsRevealed));

        private void RequireAuthority()
        {
            if (!_isAuthority)
            {
                throw new InvalidOperationException("Şüpheyi yalnızca host değiştirir.");
            }
        }

        private static float Clamp(float value) =>
            float.IsNaN(value) ? 0f : Math.Min(SuspicionRules.MaxValue, Math.Max(0f, value));
    }
}
