using System;
using System.Collections.Generic;

namespace MrWashee.Customers
{
    /// <summary>
    /// Sepetli NPC'ler ([docs/11](../../../../../docs/11-npc.md#sepetli-npc)), düz C#, host: gün olayı
    /// <see cref="EventId"/> gelince bir sepetli doğar, tezgahın yanına yürür, sepeti bırakır (bir cümle söyler),
    /// biraz bekleyip çıkar. Sıraya girmez, yönlendirilmez. Sepetin kendisi <c>Baskets</c> sisteminde.
    /// </summary>
    public sealed class BasketCarriers
    {
        /// <summary>Gün tanımındaki olay kimliği (DayCycle, 5. gün).</summary>
        public const string EventId = "basket_carrier";

        /// <summary>Sepetli müşterinin tip id'si (konuşma ve renk için).</summary>
        public const string TypeId = "basket";

        public enum Phase
        {
            ToCounter = 0,
            AtCounter = 1,
            Leaving = 2,
        }

        public sealed class Carrier
        {
            public int Id { get; internal set; }

            public int Day { get; internal set; }

            public Phase Phase { get; internal set; }

            internal float Timer;
        }

        private readonly float _waitSeconds;
        private readonly List<Carrier> _carriers = new List<Carrier>();
        private int _nextId;

        /// <param name="waitSeconds">Sepeti bıraktıktan sonra tezgahta durma süresi (sn).</param>
        /// <param name="firstId">Sepetlilerin müşteri numaraları buradan başlar (akıştaki müşterilerle çakışmasın).</param>
        public BasketCarriers(float waitSeconds, int firstId)
        {
            if (waitSeconds < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(waitSeconds), waitSeconds, "Bekleme negatif olamaz.");
            }

            _waitSeconds = waitSeconds;
            _nextId = firstId;
        }

        public IReadOnlyList<Carrier> Carriers => _carriers;

        /// <summary>Yeni sepetli doğdu: sokağa koy, tezgahın yanına yürüt.</summary>
        public event Action<Carrier> Spawned;

        /// <summary>Sepetli tezgaha vardı: sepet bırakılır (<c>BasketCarrierArrived</c>), cümle söylenir.</summary>
        public event Action<Carrier> HandedOver;

        /// <summary>Sepetli çıkışa yürüyor.</summary>
        public event Action<Carrier> Leaving;

        /// <summary>Sepetli çıktı (ya da gün bitti): ağdan kaldır.</summary>
        public event Action<Carrier> Gone;

        /// <summary>Gün olayı. Bu sistemin olayıysa bir sepetli doğar.</summary>
        /// <returns>Doğdu mu.</returns>
        public bool OnDayEvent(int dayNumber, string eventId)
        {
            if (!string.Equals(eventId, EventId, StringComparison.Ordinal))
            {
                return false;
            }

            var carrier = new Carrier { Id = _nextId++, Day = dayNumber, Phase = Phase.ToCounter };
            _carriers.Add(carrier);
            Spawned?.Invoke(carrier);
            return true;
        }

        /// <summary>Ajan hedefine (tezgah ya da sokak) vardı.</summary>
        public void ReportArrived(int id)
        {
            var carrier = _carriers.Find(c => c.Id == id);
            if (carrier == null)
            {
                return;
            }

            switch (carrier.Phase)
            {
                case Phase.ToCounter:
                    carrier.Phase = Phase.AtCounter;
                    carrier.Timer = _waitSeconds;
                    HandedOver?.Invoke(carrier);
                    break;
                case Phase.Leaving:
                    Remove(carrier);
                    break;
            }
        }

        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds > 0f))
            {
                return;
            }

            foreach (var carrier in _carriers.ToArray())
            {
                if (carrier.Phase != Phase.AtCounter)
                {
                    continue;
                }

                carrier.Timer -= deltaSeconds;
                if (carrier.Timer <= 0f)
                {
                    carrier.Phase = Phase.Leaving;
                    Leaving?.Invoke(carrier);
                }
            }
        }

        /// <summary>Gün bitti: hepsi kalkar (sepeti gün sonunda sahibinin alması Baskets'te).</summary>
        public void EndDay()
        {
            foreach (var carrier in _carriers.ToArray())
            {
                Remove(carrier);
            }
        }

        private void Remove(Carrier carrier)
        {
            _carriers.Remove(carrier);
            Gone?.Invoke(carrier);
        }
    }
}
