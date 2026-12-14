using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Economy
{
    /// <summary>
    /// Ekonomi sayıları ([docs/10-denge.md](../../../../../docs/10-denge.md#para)). Hepsi placeholder
    /// (öneri) değerlerdir; denge ayarı burada yapılır, kodda sayı yoktur. Çete/şüphe/masa kendi
    /// ayarlarını kendi ScriptableObject'lerinde tutar.
    /// </summary>
    [CreateAssetMenu(fileName = "EconomyConfig", menuName = "MrWashee/Economy/Economy Config")]
    public sealed class EconomyConfig : ScriptableObject
    {
        [Tooltip("Başlangıç sermayesi (₺, temiz).")]
        [Min(0)] [SerializeField] private int _startingCleanMoney = 1500;

        [Tooltip("Çamaşır yıkatma ücreti (₺ temiz / müşteri).")]
        [Min(0)] [SerializeField] private int _laundryFee = 20;

        [Tooltip("Masa geliri: oturan müşteri başına, 10 sn'de (₺ kirli).")]
        [Min(0)] [SerializeField] private int _tableIncomePerSeatPer10s = 5;

        [Tooltip("Masa başında oyuncu varsa ek oran (0.5 = +%50).")]
        [Min(0f)] [SerializeField] private float _attendedTableBonus = 0.5f;

        [Tooltip("İçki fiyatı (₺ kirli).")]
        [Min(0)] [SerializeField] private int _drinkPrice = 15;

        [Tooltip("Bahşiş alt sınırı (₺ kirli).")]
        [Min(0)] [SerializeField] private int _tipMin = 10;

        [Tooltip("Bahşiş üst sınırı (₺ kirli).")]
        [Min(0)] [SerializeField] private int _tipMax = 25;

        [Tooltip("Müşteri çıkarken bahşiş verme eşiği (mutluluk, 0-100).")]
        [Range(0, 100)] [SerializeField] private int _tipMoodThreshold = 70;

        [Tooltip("Yakalanan hilecinin el konan parası (₺ kirli).")]
        [Min(0)] [SerializeField] private int _caughtCheaterBounty = 50;

        [Tooltip("Gün sonunda yakalanmayan hileci başına ceza (₺).")]
        [Min(0)] [SerializeField] private int _uncaughtCheaterPenalty = 150;

        public int StartingCleanMoney => _startingCleanMoney;
        public int LaundryFee => _laundryFee;
        public int TableIncomePerSeatPer10s => _tableIncomePerSeatPer10s;
        public float AttendedTableBonus => _attendedTableBonus;
        public int DrinkPrice => _drinkPrice;
        public int TipMin => _tipMin;
        public int TipMax => _tipMax;
        public int TipMoodThreshold => _tipMoodThreshold;
        public int CaughtCheaterBounty => _caughtCheaterBounty;
        public int UncaughtCheaterPenalty => _uncaughtCheaterPenalty;

        /// <summary>Başlangıç sermayesiyle yeni bir kasa kurar. <paramref name="isAuthority"/>: yalnızca host true.</summary>
        public Treasury CreateTreasury(EventBus bus, bool isAuthority) =>
            new Treasury(_startingCleanMoney, bus, isAuthority);
    }
}
