namespace MrWashee.Shared
{
    /// <summary>
    /// Müşterinin yollanacağı yerde boş yer var mı (#191). <c>Customers</c> uygular (<see cref="ICustomerDesk"/> ile aynı nesne,
    /// yalnızca host); tezgahtaki düğme bununla "Boş makine yok" der, sessiz kalmaz.
    /// </summary>
    public interface ICustomerRoom
    {
        bool HasRoom(CustomerDestination destination);
    }
}
