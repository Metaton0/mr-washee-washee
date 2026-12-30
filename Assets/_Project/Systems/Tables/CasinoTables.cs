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
    /// Koltuk: <see cref="CustomerRouted.SlotIndex"/> (Customers'ın ayırdığı koltuk) açık ve boşsa o, değilse ilk boş koltuk.
    /// Oturunca <see cref="CustomerSeated"/>, kalkınca <see cref="CustomerUnseated"/> (hile sistemi dinler).
    /// Müşteri gazinoda yer değiştirince (<see cref="CustomerPlaceChanged"/>) koltuğu da değişir; barda bekleyen masada sayılmaz,
    /// masaya para bırakmaz.
    /// </remarks>
    public sealed class CasinoTables : ICasinoTables, IDisposable
    {
        private readonly TableRules _rules;
        private readonly Treasury _treasury;
        private readonly bool _isAuthority;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly int[] _seats;
        private readonly string[] _seatTypes;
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
            _seatTypes = new string[_seats.Length];
            for (var i = 0; i < _seats.Length; i++)
            {
                _seats[i] = -1;
            }

            _attended = new bool[rules.MaxTables];
            TableCount = rules.StartingTables;

            if (_isAuthority)
            {
                _subscriptions.Add(bus.Subscribe<CustomerRouted>(OnCustomerRouted));
                _subscriptions.Add(bus.Subscribe<CustomerLeft>(e => Unseat(e.CustomerId)));
                _subscriptions.Add(bus.Subscribe<CustomerPlaceChanged>(OnPlaceChanged));
            }
        }

        private ISupplies _supplies;

        /// <summary>Host: depodaki sarf malzemesi (Orders). Verilmezse ek kazanç yok.</summary>
        public void UseSupplies(ISupplies supplies) => _supplies = supplies;

        /// <summary>Host: müşteri bir masaya oturdu (müşteri no, tip id, masa).</summary>
        public event Action<int, string, int> CustomerSeated;

        /// <summary>Host: müşteri masadan kalktı (müşteri no, masa).</summary>
        public event Action<int, int> CustomerUnseated;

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

        /// <summary>Müşteri hangi masada oturuyor? Oturmuyorsa <c>false</c>.</summary>
        public bool TryGetTable(int customerId, out int tableIndex)
        {
            var seat = FindSeat(customerId);
            tableIndex = seat >= 0 ? seat / _rules.SeatsPerTable : -1;
            return seat >= 0;
        }

        /// <summary>Masada oturanlar (müşteri no, tip id), koltuk sırasıyla.</summary>
        public IReadOnlyList<(int customerId, string typeId)> GetSeatedCustomers(int tableIndex)
        {
            RequireTable(tableIndex, MaxTables);
            var list = new List<(int, string)>(_rules.SeatsPerTable);
            var start = tableIndex * _rules.SeatsPerTable;
            for (var i = start; i < start + _rules.SeatsPerTable; i++)
            {
                if (_seats[i] >= 0)
                {
                    list.Add((_seats[i], _seatTypes[i]));
                }
            }

            return list;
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
            var baseIncome = PlayingSeats(tableIndex) * _rules.IncomePerSeatPerInterval;
            var multiplier = _attended[tableIndex] ? 1f + _rules.AttendedBonus : 1f;
            return (int)Math.Round(baseIncome * multiplier, MidpointRounding.AwayFromZero);
        }

        /// <summary>Masada oynayan koltuk sayısı: az oynayan misafir (obur) bir koltuğun yalnızca payı kadar sayılır.</summary>
        private float PlayingSeats(int tableIndex)
        {
            RequireTable(tableIndex, TableCount);
            var playing = 0f;
            var start = tableIndex * _rules.SeatsPerTable;
            for (var i = start; i < start + _rules.SeatsPerTable; i++)
            {
                if (_seats[i] >= 0)
                {
                    playing += _rules.PlayShareOf(_seatTypes[i]);
                }
            }

            return playing;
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
            var hands = 0f;
            for (var t = 0; t < TableCount; t++)
            {
                total += GetIncomePerInterval(t);
                hands += PlayingSeats(t);
            }

            if (_supplies != null && _rules.ChipSetBonus > 0)
            {
                var played = (int)Math.Round(hands, MidpointRounding.AwayFromZero);
                total += _supplies.Use(SupplyIds.ChipSet, played) * _rules.ChipSetBonus;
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

            Seat(e.CustomerId, e.TypeId, e.SlotIndex);
        }

        private void OnPlaceChanged(CustomerPlaceChanged e)
        {
            Unseat(e.CustomerId);
            if (e.Place == CasinoPlace.Table)
            {
                Seat(e.CustomerId, e.TypeId, e.SeatIndex);
            }
        }

        private void Seat(int customerId, string typeId, int wanted)
        {
            var openSeats = TableCount * _rules.SeatsPerTable;
            var seat = wanted >= 0 && wanted < openSeats && _seats[wanted] < 0 ? wanted : -1;
            for (var i = 0; seat < 0 && i < openSeats; i++)
            {
                if (_seats[i] < 0)
                {
                    seat = i;
                }
            }

            if (seat < 0)
            {
                return;
            }

            _seats[seat] = customerId;
            _seatTypes[seat] = typeId;
            CustomerSeated?.Invoke(customerId, typeId, seat / _rules.SeatsPerTable);
        }

        private void Unseat(int customerId)
        {
            var seat = FindSeat(customerId);
            if (seat >= 0)
            {
                _seats[seat] = -1;
                _seatTypes[seat] = null;
                CustomerUnseated?.Invoke(customerId, seat / _rules.SeatsPerTable);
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
