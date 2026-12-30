using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Tables
{
    /// <summary>
    /// Masa düzeni (docs/10 öneri değerleri). Gelir sayıları <see cref="EconomyConfig"/>'te (masa geliri, oyuncu bonusu);
    /// burada yalnızca masa sayısı, koltuk ve aralık var. Kodda sayı yoktur.
    /// </summary>
    [CreateAssetMenu(fileName = "TableConfig", menuName = "MrWashee/Tables/Table Config")]
    public sealed class TableConfig : ScriptableObject
    {
        [Tooltip("Oyun başında açık masa (docs/10: 2; 3. masa geliştirmeyle).")]
        [Min(0)] [SerializeField] private int _startingTables = 2;

        [Tooltip("En fazla masa (mekandaki TableSlot_N sayısı).")]
        [Min(1)] [SerializeField] private int _maxTables = 3;

        [Tooltip("Masa başına koltuk (Customers'taki koltuk düzeniyle aynı olmalı).")]
        [Min(1)] [SerializeField] private int _seatsPerTable = 4;

        [Tooltip("Gelir ödeme aralığı (sn). EconomyConfig'teki gelir bu aralık içindir (10 sn).")]
        [Min(1f)] [SerializeField] private float _payoutIntervalSeconds = 10f;

        [Tooltip("Masa başında oyuncu sayılma kutusunun yarı boyutu (m).")]
        [SerializeField] private Vector3 _attendanceHalfExtents = new Vector3(1.8f, 1.2f, 1.8f);

        [Tooltip("Oyuncu algılama sıklığı (sn).")]
        [Min(0.05f)] [SerializeField] private float _attendanceCheckSeconds = 0.25f;

        [Tooltip("Siparişle gelen çip takımıyla oynanan el başına ek kirli gelir (₺; öneri). Bir el = oturan bir müşteri, bir ödeme aralığı.")]
        [Min(0)] [SerializeField] private int _chipSetBonus = 2;

        /// <summary>Sıradandan farklı oynayan müşteri tipi.</summary>
        [Serializable]
        public struct PlayShareRow
        {
            [Tooltip("Müşteri tipi id'si (ör. glutton).")]
            public string TypeId;

            [Tooltip("Masa gelirine katkısı (1 = sıradan müşteri, 0,1 = onda biri).")]
            [Min(0f)] public float Share;
        }

        [Tooltip("Az (ya da çok) oynayan müşteri tipleri (öneri, #159). Listede olmayan 1 sayılır.")]
        [SerializeField] private PlayShareRow[] _playShares = new PlayShareRow[0];

        private Dictionary<string, float> PlayShares()
        {
            var shares = new Dictionary<string, float>(StringComparer.Ordinal);
            foreach (var row in _playShares)
            {
                if (!string.IsNullOrEmpty(row.TypeId))
                {
                    shares[row.TypeId] = row.Share;
                }
            }

            return shares;
        }

        public Vector3 AttendanceHalfExtents => _attendanceHalfExtents;
        public float AttendanceCheckSeconds => _attendanceCheckSeconds;

        public TableRules CreateRules(EconomyConfig economy) => new TableRules(
            Mathf.Min(_startingTables, _maxTables), _maxTables, _seatsPerTable, _payoutIntervalSeconds,
            economy != null ? economy.TableIncomePerSeatPer10s : 0,
            economy != null ? economy.AttendedTableBonus : 0f, PlayShares(), _chipSetBonus);

        public CasinoTables CreateTables(EconomyConfig economy, EventBus bus, Treasury treasury, bool isAuthority) =>
            new CasinoTables(CreateRules(economy), bus, treasury, isAuthority);
    }
}
