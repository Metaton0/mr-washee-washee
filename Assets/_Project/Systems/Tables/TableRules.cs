using System;
using System.Collections.Generic;

namespace MrWashee.Tables
{
    /// <summary>
    /// Masa sayıları, düz C#. Masa düzeni <see cref="TableConfig"/>'ten, gelir <c>EconomyConfig</c>'ten gelir
    /// ([docs/10](../../../../docs/10-denge.md#para)). Kodda sayı yoktur.
    /// </summary>
    public sealed class TableRules
    {
        public TableRules(int startingTables, int maxTables, int seatsPerTable, float payoutIntervalSeconds, int incomePerSeatPerInterval, float attendedBonus,
            IReadOnlyDictionary<string, float> playShares = null, int chipSetBonus = 0)
        {
            if (maxTables < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxTables), "En az bir masa olmalı.");
            }

            if (startingTables < 0 || startingTables > maxTables)
            {
                throw new ArgumentOutOfRangeException(nameof(startingTables), "Başlangıç masası 0 ile en fazla masa arasında olmalı.");
            }

            if (seatsPerTable < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(seatsPerTable), "Masada en az bir koltuk olmalı.");
            }

            if (!(payoutIntervalSeconds > 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(payoutIntervalSeconds), "Ödeme aralığı pozitif olmalı.");
            }

            if (incomePerSeatPerInterval < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(incomePerSeatPerInterval), "Gelir negatif olamaz.");
            }

            if (!(attendedBonus >= 0f))
            {
                throw new ArgumentOutOfRangeException(nameof(attendedBonus), "Bonus negatif olamaz.");
            }

            StartingTables = startingTables;
            MaxTables = maxTables;
            SeatsPerTable = seatsPerTable;
            PayoutIntervalSeconds = payoutIntervalSeconds;
            IncomePerSeatPerInterval = incomePerSeatPerInterval;
            AttendedBonus = attendedBonus;
            _playShares = playShares;
            ChipSetBonus = Math.Max(0, chipSetBonus);
        }

        private readonly IReadOnlyDictionary<string, float> _playShares;

        /// <summary>Bu tipin ne kadar oynadığı (1 = sıradan müşteri, 0,1 = on elde bir). Masa geliriyle çarpılır (öneri, #159).</summary>
        public float PlayShareOf(string typeId) =>
            typeId != null && _playShares != null && _playShares.TryGetValue(typeId, out var share) ? Math.Max(0f, share) : 1f;

        /// <summary>Siparişle gelen çip takımıyla oynanan el başına ek kirli gelir (₺; öneri).</summary>
        public int ChipSetBonus { get; }

        public int StartingTables { get; }

        public int MaxTables { get; }

        public int SeatsPerTable { get; }

        /// <summary>Gelirin ödendiği aralık (docs/10: 10 sn).</summary>
        public float PayoutIntervalSeconds { get; }

        /// <summary>Aralık başına oturan müşteri başına kirli ₺ (<c>EconomyConfig.TableIncomePerSeatPer10s</c>).</summary>
        public int IncomePerSeatPerInterval { get; }

        /// <summary>Masa başında oyuncu varken ek oran (0.5 = +%50, <c>EconomyConfig.AttendedTableBonus</c>).</summary>
        public float AttendedBonus { get; }
    }
}
