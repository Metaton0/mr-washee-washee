namespace MrWashee.Shared
{
    /// <summary>
    /// Mekanın yeni müşterilere verdiği baz mutluluk artışı (docs/10: yerleştirilmiş dekor parçası başına +2, en fazla +20).
    /// <c>Upgrades</c> uygular (host); <c>Customers</c> müşteri gelirken ekler.
    /// </summary>
    public interface IVenueMoodBonus
    {
        /// <summary>Yeni gelen müşterinin baz mutluluğuna eklenecek değer (0-100 ölçeği).</summary>
        float BaseMoodBonus { get; }
    }
}
