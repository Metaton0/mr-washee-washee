using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Bar
{
    /// <summary>
    /// Bar sayıları (docs/10; başlangıç değerleri öneri). Ayar burada yapılır, kodda sayı yoktur.
    /// </summary>
    /// <remarks>Öneri: docs/10 içki etkilerini <c>TableConfig</c>/<c>CustomerTypeDefinition</c>'a yazıyor; içki Bar'ın işi olduğu için burada.</remarks>
    [CreateAssetMenu(fileName = "BarConfig", menuName = "MrWashee/Bar/Bar Config")]
    public sealed class BarConfig : ScriptableObject
    {
        [Tooltip("İçki başına kirli gelir (₺).")]
        [Min(0)] [SerializeField] private int _drinkPrice = 15;

        [Tooltip("İçki alınca mutluluk artışı (0-100).")]
        [Min(0f)] [SerializeField] private float _drinkMoodGain = 30f;

        [Tooltip("İçki alınca oynama süresine eklenen oran (0,3 = %30).")]
        [Min(0f)] [SerializeField] private float _drinkPlayTimeBonus = 0.3f;

        [Tooltip("Etkisi olan en fazla içki sayısı.")]
        [Min(0)] [SerializeField] private int _maxEffectiveDrinks = 2;

        [Tooltip("Bahşiş en az (₺, kirli).")]
        [Min(0)] [SerializeField] private int _tipMin = 10;

        [Tooltip("Bahşiş en çok (₺, kirli).")]
        [Min(0)] [SerializeField] private int _tipMax = 25;

        [Tooltip("Müşteri çıkarken bu mutluluk ve üstündeyse bahşiş bırakır.")]
        [Range(0f, 100f)] [SerializeField] private float _tipMoodThreshold = 70f;

        [Tooltip("Masa başına koltuk (Customers'ın koltuk sırası ile aynı olmalı).")]
        [Min(1)] [SerializeField] private int _seatsPerTable = 4;

        [Tooltip("Masada kimse olmadığı için barda bekleyen kişi başına, her aralıkta kirli gelir (₺; öneri). Masadaki koltuktan az olmalı.")]
        [Min(0)] [SerializeField] private int _barWaitIncome = 2;

        [Tooltip("Barda bekleyenin geliri kaç saniyede bir yazılır.")]
        [Min(0.1f)] [SerializeField] private float _barWaitSeconds = 10f;

        [Tooltip("Siparişle gelen içki kasasından verilen içkinin ek kirli geliri (₺; öneri). Kasada kaç içki olduğu OrdersConfig'te.")]
        [Min(0)] [SerializeField] private int _crateDrinkBonus = 20;

        [Header("İçki isteği (docs/10, öneri)")]
        [Tooltip("Masadaki biri içki isteyince kaç saniye bekler. 0 = istek olmaz.")]
        [Min(0f)] [SerializeField] private float _wishSeconds = 20f;

        [Tooltip("İki istek arası en az süre (sn).")]
        [Min(0f)] [SerializeField] private float _wishGapMin = 25f;

        [Tooltip("İki istek arası en çok süre (sn).")]
        [Min(0f)] [SerializeField] private float _wishGapMax = 45f;

        [Tooltip("İsteğe süresinde yetişilen içkinin ek kirli geliri (₺).")]
        [Min(0)] [SerializeField] private int _wishBonus = 15;

        /// <summary>Bir müşteri tipinin ikram satırı.</summary>
        [Serializable]
        public struct AppetiteRow
        {
            [Tooltip("Müşteri tipi id'si (ör. glutton).")]
            public string TypeId;

            [Tooltip("İkram başına kirli gelir (₺).")]
            [Min(0)] public int Price;

            [Tooltip("İkram başına mutluluk artışı (0-100).")]
            [Min(0f)] public float MoodGain;

            [Tooltip("Kalış süresine eklenen oran.")]
            [Min(0f)] public float PlayTimeBonus;

            [Tooltip("Etkisi olan en fazla ikram.")]
            [Min(0)] public int MaxEffective;
        }

        [Tooltip("İkramdan farklı etkilenen müşteri tipleri (öneri, #159). Listede olmayan genel değerleri kullanır.")]
        [SerializeField] private AppetiteRow[] _appetites = new AppetiteRow[0];

        private IEnumerable<BarAppetite> Appetites()
        {
            foreach (var row in _appetites)
            {
                if (!string.IsNullOrEmpty(row.TypeId))
                {
                    yield return new BarAppetite(row.TypeId, row.Price, row.MoodGain, row.PlayTimeBonus, row.MaxEffective);
                }
            }
        }

        public BarRules CreateRules() => new BarRules(_drinkPrice, _drinkMoodGain, _drinkPlayTimeBonus, _maxEffectiveDrinks,
            _tipMin, _tipMax, _tipMoodThreshold, _seatsPerTable, Appetites(), _barWaitIncome, _barWaitSeconds, _crateDrinkBonus,
            _wishSeconds, _wishGapMin, Mathf.Max(_wishGapMin, _wishGapMax), _wishBonus);
    }
}
