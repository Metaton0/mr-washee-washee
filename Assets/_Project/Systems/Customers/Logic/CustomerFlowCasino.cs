using System;
using MrWashee.Shared;

namespace MrWashee.Customers
{
    /// <summary>
    /// Akışın gazino yarısı (öneri, oyun testi): koltuk seçimi ve masada kimsenin tek başına oynamaması. Yalnız kalan barda
    /// bekler, oynayacak biri çıkınca masaya geçer; yeri değiştikçe <see cref="CustomerPlaceChanged"/> yayınlanır.
    /// </summary>
    public sealed partial class CustomerFlow
    {
        private bool AvoidsPlayingAlone(Customer customer) =>
            customer.Type.NeedsCompany && _settings.Habits.AloneSeconds > 0f && _settings.SeatsPerTable > 0;

        /// <summary>Oturulacak koltuk: önce tek kalanın yanı, sonra en kalabalık masa, sonra ilk boş masa. Yoksa -1.</summary>
        /// <param name="company">O masada oynayacak biri (müşteri ya da başında duran oyuncu) var mı?</param>
        private int PickSeat(Customer customer, out bool company, bool onlyWithCompany = false)
        {
            company = false;
            var best = -1;
            var bestScore = -1;
            for (var i = 0; i < _seats.Count; i++)
            {
                if (!CanTake(i))
                {
                    continue;
                }

                if (_settings.SeatsPerTable <= 0)
                {
                    return i;
                }

                var table = i / _settings.SeatsPerTable;
                var others = PlayersAt(table, customer);
                var attended = TableAttended != null && TableAttended(table);
                if (onlyWithCompany && others == 0 && !attended)
                {
                    continue;
                }

                var score = others == 1 ? 100 : others > 0 ? 10 + others : attended ? 5 : 0;
                if (score > bestScore)
                {
                    best = i;
                    bestScore = score;
                    company = others > 0 || attended;
                }
            }

            return best;
        }

        private bool CanTake(int seat) => _seats.IsFree(seat) && (SeatAvailable == null || SeatAvailable(seat));

        /// <summary>Masada oturan (ya da oraya yürüyen) başka müşteri sayısı.</summary>
        private int PlayersAt(int table, Customer except)
        {
            var count = 0;
            foreach (var customer in _customers)
            {
                if (customer != except && customer.SeatSlot >= 0 && customer.SeatSlot / _settings.SeatsPerTable == table)
                {
                    count++;
                }
            }

            return count;
        }

        private bool HasCompany(Customer customer)
        {
            var table = customer.SeatSlot / _settings.SeatsPerTable;
            return PlayersAt(table, customer) > 0 || (TableAttended != null && TableAttended(table));
        }

        /// <summary>
        /// Masada tek başına kalan bir süre sonra başka masaya katılır ya da barda bekler; bardaki, oynayacak biri çıkınca
        /// (müşteri, masaya gelen oyuncu ya da barda bekleyen ikinci kişi) masaya geçer.
        /// </summary>
        private void TickCompany(float deltaTime)
        {
            if (CasinoPaused)
            {
                return;
            }

            _tickCustomers.Clear();
            _tickCustomers.AddRange(_customers);
            foreach (var customer in _tickCustomers)
            {
                if (customer.State != CustomerState.AtDestination || !customer.AtTarget || !AvoidsPlayingAlone(customer))
                {
                    continue;
                }

                if (customer.SeatSlot >= 0)
                {
                    TickAlone(customer, deltaTime);
                }
                else if (customer.StoolSlot >= 0)
                {
                    TickAtBar(customer, deltaTime);
                }
            }
        }

        private void TickAlone(Customer customer, float deltaTime)
        {
            if (HasCompany(customer))
            {
                customer.Alone = 0f;
                return;
            }

            customer.Alone += deltaTime;
            if (customer.Alone < _settings.Habits.AloneSeconds)
            {
                return;
            }

            var seat = PickSeat(customer, out _, true);
            if (seat >= 0)
            {
                MoveToSeat(customer, seat);
            }
            else if (_stools.HasFree())
            {
                MoveToBar(customer);
            }
        }

        private void TickAtBar(Customer customer, float deltaTime)
        {
            var seat = PickSeat(customer, out _, true);
            var partner = seat < 0 ? PartnerAtBar(customer) : null;
            var partnerSeat = -1;
            if (partner != null)
            {
                seat = PairOfSeats(out partnerSeat);
            }

            if (seat < 0)
            {
                customer.Alone = 0f;
                return;
            }

            customer.Alone += deltaTime;
            if (customer.Alone < _settings.Habits.CompanySeconds)
            {
                return;
            }

            MoveToSeat(customer, seat);
            Happened?.Invoke(customer, CustomerMoment.FoundCompany);
            if (partner != null)
            {
                MoveToSeat(partner, partnerSeat);
            }
        }

        private Customer PartnerAtBar(Customer customer)
        {
            foreach (var other in _customers)
            {
                if (other != customer && other.StoolSlot >= 0 && other.AtTarget && other.State == CustomerState.AtDestination && AvoidsPlayingAlone(other))
                {
                    return other;
                }
            }

            return null;
        }

        /// <summary>Aynı masada iki boş koltuk; yoksa -1.</summary>
        private int PairOfSeats(out int second)
        {
            second = -1;
            var first = -1;
            for (var i = 0; i < _seats.Count; i++)
            {
                if (!CanTake(i))
                {
                    continue;
                }

                if (first >= 0 && first / _settings.SeatsPerTable == i / _settings.SeatsPerTable)
                {
                    second = i;
                    return first;
                }

                first = i;
            }

            return -1;
        }

        private void MoveToSeat(Customer customer, int seat)
        {
            _stools.Release(customer.StoolSlot);
            _seats.Release(customer.SeatSlot);
            _seats.TryTake(seat, customer.Id);
            customer.StoolSlot = -1;
            customer.SeatSlot = seat;
            customer.Alone = 0f;
            SetTarget(customer, new CustomerTarget(CustomerTargetKind.Seat, seat));
            Publish(new CustomerPlaceChanged(customer.Id, customer.Type.Id, CasinoPlace.Table, seat));
        }

        private void MoveToBar(Customer customer)
        {
            _seats.Release(customer.SeatSlot);
            customer.SeatSlot = -1;
            customer.StoolSlot = _stools.Reserve(customer.Id);
            customer.Alone = 0f;
            SetTarget(customer, new CustomerTarget(CustomerTargetKind.BarStool, customer.StoolSlot));
            Publish(new CustomerPlaceChanged(customer.Id, customer.Type.Id, CasinoPlace.Bar, CustomerRouted.NoSlot));
            Happened?.Invoke(customer, CustomerMoment.AloneAtBar);
        }

        /// <summary>Masada (0'dan) oturanların mutluluğu düşer (ör. yanlarındaki haksız yere suçlandı, docs/11).</summary>
        public void LowerTableMood(int table, float amount)
        {
            foreach (var customer in _customers)
            {
                if (AtTable(customer) && customer.SeatSlot >= 0 && _settings.SeatsPerTable > 0 && customer.SeatSlot / _settings.SeatsPerTable == table)
                {
                    customer.Mood = Math.Max(0f, customer.Mood - Math.Max(0f, amount));
                }
            }
        }

        /// <summary>
        /// Host: müşterinin koltuğu artık yok (masası ya da sandalyesi kırıldı, sandalyesi çekildi). Başka koltuğa, yoksa bara geçer.
        /// </summary>
        /// <returns><c>false</c>: gidecek yer yok, olduğu yerde kalır.</returns>
        public bool LoseSeat(int customerId)
        {
            var customer = Find(customerId);
            if (customer == null || customer.SeatSlot < 0 ||
                (customer.State != CustomerState.AtDestination && customer.State != CustomerState.ToDestination))
            {
                return false;
            }

            var seat = PickSeat(customer, out _);
            if (seat >= 0)
            {
                MoveToSeat(customer, seat);
                return true;
            }

            if (!_stools.HasFree())
            {
                return false;
            }

            MoveToBar(customer);
            return true;
        }
    }
}
