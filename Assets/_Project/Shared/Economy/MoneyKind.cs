namespace MrWashee.Shared
{
    /// <summary>
    /// Paranın türü ([docs/10-denge.md](../../../../docs/10-denge.md#kirli-ve-temiz)). Sayılar kayıtta ve
    /// olaylarda kullanılır, değiştirilmez: yeni tür yalnızca sona eklenir.
    /// </summary>
    public enum MoneyKind
    {
        /// <summary>Temiz para: çamaşırhane geliri, aklanmış para. Geliştirmeler yalnızca bununla alınır.</summary>
        Clean = 0,

        /// <summary>Kirli para: gazino, içki, bahşiş, sepet parası. Kasiyer aklayarak temize çevirir.</summary>
        Dirty = 1
    }
}
