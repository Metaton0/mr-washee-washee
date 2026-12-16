using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;

namespace MrWashee.Tables
{
    /// <summary>
    /// Gazino masaları, düz C# ([docs/02](../../../../docs/02-roller.md#masaya-bakmak-herkes),
    /// [docs/10](../../../../docs/10-denge.md#para)). Yalnızca host değiştirir.
    /// </summary>
    /// <remarks>
    /// Host'ta: perdeye yönlendirilen eski müşteri (<see cref="CustomerRouted"/>, <c>Casino</c>) açık masalardaki ilk boş
    /// koltuğa oturur, çıkınca (<see cref="CustomerLeft"/>) kalkar. Her ödeme aralığında (10 sn) her masa,
    /// oturan müşteri başına kirli para üretir; masa başında oyuncu varsa bonus eklenir. Gelir tek kalemde
    /// (<see cref="MoneyCategories.TableIncome"/>) kasaya yazılır.
    /// Öneri: Koltuk sırası Customers'ınkiyle aynıdır (masa-masa, ilk boş koltuk); Customers koltuk numarasını
    /// olayda taşıyınca ona geçilir.
    /// </remarks>
    public sealed class CasinoTables : ICasinoTables, IDisposable
    {
        private readonly TableRules _rules;
        private readonly Treasury _treasury;
        private readonly bool _isAuthority;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly int[] _seats;
        private readonly bool[] _attended;
        private float _timer;

        public CasinoTables(TableRules rules, EventBus bus, Treasury treasury, bool isAuthority)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            if (bus == null)
            {
                throw new ArgumentNullException(nameof(bus));
            }

            _isAuthority = isAuthority;
            if (_isAuthority)
            {
                _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            }

            _seats = new int[rules.MaxTables * rules.SeatsPerTable];
            for (var i = 0; i < _seats.Length; i++)
            {
                _seats[i] = -1;
            }

            _attended = new bool[rules.MaxTables];
            TableCount = rules.StartingTables;

            if (_isAuthority)
            {
                _subscriptions.Add(bus.Subscribe<CustomerRouted>(OnCustomerRouted));
                _subscriptions.Add(bus.Subscribe<CustomerLeft>(OnCustomerLeft));
            }
        }

        public int TableCount { get; private set; }

        public int MaxTables => _rules.MaxTables;

        public int GetSeatedCount(int tableIndex)
        {
            RequireTable(tableIndex, TableCount);
            var count = 0;
            var start = tableIndex * _rules.SeatsPerTable;
            for (var i = start; i < start + _rules.SeatsPerTable; i++)
            {
                if (_seats[i] >= 0)
                {
                    count++;
                }
            }

            return count;
        }

        public bool IsAttended(int tableIndex)
        {
            RequireTable(tableIndex, MaxTables);
            return _attended[tableIndex];
        }

        /// <summary>Host: masa başında oyuncu var mı (algılayıcı bileşen bildirir).</summary>
        public void SetAttended(int tableIndex, bool attended)
        {
            RequireAuthority();
            RequireTable(tableIndex, MaxTables);
            _attended[tableIndex] = attended;
        }

        public bool TryAddTable()
        {
            RequireAuthority();
            if (TableCount >= _rules.MaxTables)
            {
                return false;
            }

            TableCount++;
            return true;
        }

        /// <summary>Bir ödeme aralığında masanın üreteceği kirli para (şu anki duruma göre).</summary>
        public int GetIncomePerInterval(int tableIndex)
        {
            var seated = GetSeatedCount(tableIndex);
            var baseIncome = seated * _rules.IncomePerSeatPerInterval;
            var multiplier = _attended[tableIndex] ? 1f + _rules.AttendedBonus : 1f;
            return (int)Math.Round(baseIncome * multiplier, MidpointRounding.AwayFromZero);
        }

        /// <summary>Host: zamanı ilerletir; her aralık dolduğunda masaların gelirini kasaya yazar.</summary>
        public void Tick(float deltaSeconds)
        {
            RequireAuthority();
            if (!(deltaSeconds > 0f))
            {
                return;
            }

            _timer += deltaSeconds;
            while (_timer >= _rules.PayoutIntervalSeconds)
            {
                _timer -= _rules.PayoutIntervalSeconds;
                PayOut();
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

        private void PayOut()
        {
            var total = 0;
            for (var t = 0; t < TableCount; t++)
            {
                total += GetIncomePerInterval(t);
            }

            if (total > 0)
            {
                _treasury.Earn(MoneyKind.Dirty, total, MoneyCategories.TableIncome);
            }
        }

        private void OnCustomerRouted(CustomerRouted e)
        {
            if (e.Destination != CustomerDestination.Casino || FindSeat(e.CustomerId) >= 0)
            {
                return;
            }

            var openSeats = TableCount * _rules.SeatsPerTable;
            for (var i = 0; i < openSeats; i++)
            {
                if (_seats[i] < 0)
                {
                    _seats[i] = e.CustomerId;
                    return;
                }
            }
        }

        private void OnCustomerLeft(CustomerLeft e)
        {
            var seat = FindSeat(e.CustomerId);
            if (seat >= 0)
            {
                _seats[seat] = -1;
            }
        }

        private int FindSeat(int customerId)
        {
            for (var i = 0; i < _seats.Length; i++)
            {
                if (_seats[i] == customerId)
                {
                    return i;
                }
            }

            return -1;
        }

        private void RequireAuthority()
        {
            if (!_isAuthority)
            {
                throw new InvalidOperationException("Masaları yalnızca host değiştirir.");
            }
        }

        private static void RequireTable(int tableIndex, int count)
        {
            if (tableIndex < 0 || tableIndex >= count)
            {
                throw new ArgumentOutOfRangeException(nameof(tableIndex));
            }
        }
    }
}
