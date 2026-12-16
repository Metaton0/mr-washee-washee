namespace MrWashee.Shared
{
    /// <summary>
    /// Tezgah: sıranın başında yönlendirilmeyi bekleyen müşteri ve onu yönlendirme. <c>Customers</c> uygular
    /// (yalnızca host); kapı sistemi (<c>Entry</c>, #12) çamaşırhanecinin seçimini buradan iletir.
    /// </summary>
    /// <remarks>
    /// Öneri: <see cref="ExternalRouting"/> kapalıyken ya da çamaşırhaneci rolü boşken kapı kendi işler
    /// (docs/10 "Boş rolün işi"): şifreli müşteri gazinoya, çamaşır müşterisi boş makineye geçer.
    /// </remarks>
    public interface ICustomerDesk
    {
        /// <summary>Sıranın başında yönlendirilmeyi bekleyen müşteri var mı?</summary>
        bool TryGetWaitingCustomer(out int customerId, out string customerTypeId);

        /// <summary>
        /// Bekleyen müşteriyi yönlendir. Müşteri beklemiyorsa ya da hedefte yer yoksa <c>false</c>.
        /// Yalnızca host çağırır.
        /// </summary>
        bool Route(int customerId, CustomerDestination destination);

        /// <summary>
        /// Yönlendirmeyi bir sistem (kapı) mı yapıyor? <c>true</c> iken ve çamaşırhaneci rolü doluyken
        /// müşteri kendiliğinden geçmez, <see cref="Route"/> bekler.
        /// </summary>
        bool ExternalRouting { get; set; }
    }
}
