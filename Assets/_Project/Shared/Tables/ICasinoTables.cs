namespace MrWashee.Shared
{
    /// <summary>
    /// Gazino masaları. <c>Tables</c> uygular (yalnızca host değiştirir). Geliştirmeler (<c>Upgrades</c>) masa ekler;
    /// hile sistemi (#15) masadaki müşterileri sorar.
    /// </summary>
    public interface ICasinoTables
    {
        /// <summary>Açık masa sayısı.</summary>
        int TableCount { get; }

        /// <summary>Ulaşılabilecek en fazla masa (mekandaki <c>TableSlot_N</c> sayısı).</summary>
        int MaxTables { get; }

        /// <summary>Masada oturan müşteri sayısı.</summary>
        int GetSeatedCount(int tableIndex);

        /// <summary>Host: bir masa daha açar (geliştirme). Sınırdaysa <c>false</c>.</summary>
        bool TryAddTable();
    }
}
