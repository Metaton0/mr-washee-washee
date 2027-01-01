using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;

namespace MrWashee.Laundering
{
    /// <summary>Çuvalı makineye atmanın sonucu.</summary>
    public enum SackLoad
    {
        /// <summary>Makine almadı; çuval durur.</summary>
        Rejected = 0,

        /// <summary>Para makinede; çuval biter.</summary>
        Loaded = 1,

        /// <summary>Kasada kirli para kalmamış (ör. haraca gitti); boş çuval biter.</summary>
        Empty = 2
    }

    /// <summary>
    /// Kasadan alınan para çuvalları, düz C# (docs/04 "Para çuvalı"). Yalnızca host.
    /// </summary>
    /// <remarks>
    /// Para makineye girene kadar kasada sayılır, çuval yalnızca ona ayrılmış bir tutardır. Böylece unutulan, kaybolan ya da
    /// oyuncusu düşen çuvalda para kaybolmaz, kayıt ve gün sonu hesabı da çuvalı bilmek zorunda kalmaz.
    /// </remarks>
    public sealed class MoneySacks : IDisposable
    {
        private readonly LaunderingRules _rules;
        private readonly EventBus _bus;
        private readonly Treasury _treasury;
        private readonly MoneyLaundering _laundering;
        private readonly IRoleService _roles;
        private readonly Dictionary<int, int> _amounts = new Dictionary<int, int>();
        private readonly HashSet<long> _seen = new HashSet<long>();
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private int _nextId;

        public MoneySacks(LaunderingRules rules, EventBus bus, Treasury treasury, MoneyLaundering laundering, IRoleService roles)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            _laundering = laundering ?? throw new ArgumentNullException(nameof(laundering));
            _roles = roles;
            _subscriptions.Add(_bus.Subscribe<DayStarted>(_ => Clear()));
            _subscriptions.Add(_bus.Subscribe<DayEnded>(_ => Clear()));
        }

        /// <summary>Gün bitti ya da başladı: ortadaki çuvallar kalkar, para zaten kasadadır.</summary>
        public event Action Cleared;

        /// <summary>Ortadaki çuval sayısı.</summary>
        public int Count => _amounts.Count;

        /// <summary>Kasada, henüz bir çuvala ayrılmamış kirli para (₺).</summary>
        public int Available
        {
            get
            {
                var left = _treasury.DirtyBalance;
                foreach (var amount in _amounts.Values)
                {
                    left -= amount;
                }

                return Math.Max(0, left);
            }
        }

        /// <summary>Oyuncunun çuvalı doldurma süresi (sn): kasiyer hızlıdır.</summary>
        public float FillSeconds(PlayerId actor) =>
            _rules.SackFillSeconds * (LaunderingRoles.IsStandIn(_roles, actor) ? _rules.StandInSlowdown : 1f);

        /// <summary>Yeni çuval doldurur; kasada ayrılmamış kirli para yoksa <c>false</c>.</summary>
        public bool TryFill(out int sackId)
        {
            sackId = 0;
            var amount = Math.Min(_rules.MaxLoadAmount, Available);
            if (amount <= 0)
            {
                return false;
            }

            sackId = ++_nextId;
            _amounts[sackId] = amount;
            return true;
        }

        /// <summary>Çuvaldaki para (₺); böyle bir çuval yoksa 0.</summary>
        public int AmountIn(int sackId) => _amounts.TryGetValue(sackId, out var amount) ? amount : 0;

        /// <summary>Çuvalı makineye atar.</summary>
        public SackLoad TryLoad(int sackId, PlayerId actor, int machineIndex)
        {
            if (!_amounts.TryGetValue(sackId, out var amount))
            {
                return SackLoad.Rejected;
            }

            if (_treasury.DirtyBalance <= 0)
            {
                _amounts.Remove(sackId);
                return SackLoad.Empty;
            }

            if (!_laundering.TryLaunder(actor, machineIndex, amount, sackId))
            {
                return SackLoad.Rejected;
            }

            _amounts.Remove(sackId);
            return SackLoad.Loaded;
        }

        /// <summary>Polis bu çuvalı görüyor; polis başına çuval başına bir kez yayınlanır.</summary>
        public void SeenBy(int sackId, int copId)
        {
            if (_amounts.ContainsKey(sackId) && _seen.Add(((long)copId << 32) | (uint)sackId))
            {
                _bus.Publish(new MoneySackSeen(sackId, copId));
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

        private void Clear()
        {
            _amounts.Clear();
            _seen.Clear();
            Cleared?.Invoke();
        }
    }
}
