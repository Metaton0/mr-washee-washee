namespace MrWashee.Shared
{
    /// <summary>
    /// Tezgahta başka bir tipin cümlesini söyleyen müşteri. <c>Customers</c> uygular (<see cref="ICustomerDesk"/> ile aynı
    /// nesne, yalnızca host); kapı (<c>Entry</c>) cümleyi bu tipten seçer. Ör. şifreyi bilen sivil polis (docs/11, şüphe ≥ 80)
    /// eski müşteri gibi şifreyi söyler. Olaylardaki tip yine müşterinin kendi tipidir.
    /// </summary>
    public interface ICustomerSpeakAs
    {
        /// <summary>Bu müşteri başka bir tipin cümlesini mi söylüyor? Söylemiyorsa <c>false</c>.</summary>
        bool TryGetSpeakAs(int customerId, out string speakAsTypeId);
    }
}
