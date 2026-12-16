using System;

namespace MrWashee.Shared
{
    /// <summary>Müşteri mekana girdi. Yayıncı: <c>Customers</c> (yalnızca host).</summary>
    public readonly struct CustomerArrived : IGameEvent
    {
        /// <summary>Oturum içi müşteri numarası (yalnızca bu gün için anlamlı).</summary>
        public int CustomerId { get; }

        /// <summary>Müşteri tipinin sabit metin id'si (ör. <c>laundry</c>, <c>regular</c>).</summary>
        public string TypeId { get; }

        /// <exception cref="ArgumentException"><paramref name="typeId"/> boşsa.</exception>
        public CustomerArrived(int customerId, string typeId)
        {
            CustomerId = customerId;
            TypeId = CustomerEventRules.RequireTypeId(typeId);
        }
    }

    /// <summary>Tezgahtaki müşteri bir yere yönlendirildi. Yayıncı: <c>Customers</c> (yalnızca host).</summary>
    public readonly struct CustomerRouted : IGameEvent
    {
        public int CustomerId { get; }

        public string TypeId { get; }

        public CustomerDestination Destination { get; }

        /// <summary>Kapı kendi mi işledi (çamaşırhaneci yok / yönlendiren sistem yok)?</summary>
        public bool SelfService { get; }

        /// <exception cref="ArgumentException"><paramref name="typeId"/> boşsa.</exception>
        public CustomerRouted(int customerId, string typeId, CustomerDestination destination, bool selfService)
        {
            CustomerId = customerId;
            TypeId = CustomerEventRules.RequireTypeId(typeId);
            Destination = destination;
            SelfService = selfService;
        }
    }

    /// <summary>Müşteri mekandan çıktı. Yayıncı: <c>Customers</c> (yalnızca host).</summary>
    public readonly struct CustomerLeft : IGameEvent
    {
        public int CustomerId { get; }

        public string TypeId { get; }

        public CustomerLeaveReason Reason { get; }

        /// <summary>Çıkarken mutluluk (0-100). Bahşiş vb. bunu kullanır.</summary>
        public float Mood { get; }

        /// <exception cref="ArgumentException"><paramref name="typeId"/> boşsa.</exception>
        public CustomerLeft(int customerId, string typeId, CustomerLeaveReason reason, float mood)
        {
            CustomerId = customerId;
            TypeId = CustomerEventRules.RequireTypeId(typeId);
            Reason = reason;
            Mood = mood;
        }
    }

    internal static class CustomerEventRules
    {
        public static string RequireTypeId(string typeId)
        {
            if (string.IsNullOrEmpty(typeId))
            {
                throw new ArgumentException("Müşteri tipi id'si boş olamaz.", nameof(typeId));
            }

            return typeId;
        }
    }
}
