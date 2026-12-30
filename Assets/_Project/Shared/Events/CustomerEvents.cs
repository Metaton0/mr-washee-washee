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

        /// <summary>
        /// Müşteriye ayrılan yer; yoksa (dışarı, yanlış yönlendirme) <see cref="NoSlot"/>.
        /// <see cref="CustomerDestination.Machine"/>: makine sırası (<c>MachineSlot_1..</c>, 0'dan).
        /// <see cref="CustomerDestination.Casino"/>: koltuk sırası, masa masa (<c>TableSlot_1..</c> sırasıyla),
        /// her masada <c>CustomerFlowConfig</c>'teki koltuk sayısı kadar: <c>masa * koltukSayısı + koltuk</c>.
        /// </summary>
        public int SlotIndex { get; }

        /// <summary>Ayrılmış yer yok.</summary>
        public const int NoSlot = -1;

        /// <exception cref="ArgumentException"><paramref name="typeId"/> boşsa.</exception>
        public CustomerRouted(int customerId, string typeId, CustomerDestination destination, bool selfService)
            : this(customerId, typeId, destination, selfService, NoSlot)
        {
        }

        /// <exception cref="ArgumentException"><paramref name="typeId"/> boşsa.</exception>
        public CustomerRouted(int customerId, string typeId, CustomerDestination destination, bool selfService, int slotIndex)
        {
            CustomerId = customerId;
            TypeId = CustomerEventRules.RequireTypeId(typeId);
            Destination = destination;
            SelfService = selfService;
            SlotIndex = slotIndex < 0 ? NoSlot : slotIndex;
        }
    }

    /// <summary>Gazinoya alınmış müşteri şu an nerede.</summary>
    public enum CasinoPlace
    {
        /// <summary>Masada oynuyor (ya da masasına yürüyor).</summary>
        Table = 0,

        /// <summary>Masada kimse yok: barda içkisini içip arkadaş bekliyor.</summary>
        Bar = 1,

        /// <summary>Gazinoda ama masada yeri yok (ör. yanlışlıkla girip etrafa bakan).</summary>
        Away = 2
    }

    /// <summary>
    /// Gazinodaki müşteri yer değiştirdi: masadan bara, bardan masaya ya da başka masaya. Yayıncı: <c>Customers</c> (yalnızca host).
    /// Hiç yayınlanmazsa müşteri <see cref="CustomerRouted"/>'daki koltuğunda oynuyordur.
    /// </summary>
    public readonly struct CustomerPlaceChanged : IGameEvent
    {
        public int CustomerId { get; }

        public string TypeId { get; }

        public CasinoPlace Place { get; }

        /// <summary>Ayrılmış koltuğu (<see cref="CustomerRouted.SlotIndex"/> ile aynı sayım); yoksa <see cref="CustomerRouted.NoSlot"/>.</summary>
        public int SeatIndex { get; }

        /// <exception cref="ArgumentException"><paramref name="typeId"/> boşsa.</exception>
        public CustomerPlaceChanged(int customerId, string typeId, CasinoPlace place, int seatIndex)
        {
            CustomerId = customerId;
            TypeId = CustomerEventRules.RequireTypeId(typeId);
            Place = place;
            SeatIndex = seatIndex < 0 ? CustomerRouted.NoSlot : seatIndex;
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
