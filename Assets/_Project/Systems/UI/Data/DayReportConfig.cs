using MrWashee.Economy;
using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>
    /// Gün sonu defterinin düzeni: bölümler, sıraları ve gizlenen kalemler. Kimlikler <c>MoneyCategories</c>'ten,
    /// başlıklar <c>Ledger</c> tablosundan.
    /// </summary>
    /// <remarks>
    /// Öneri: Varsayılan gruplama docs/03'teki kalemlere göre: Çamaşırhane (yıkama ücreti), Gazino (masa, içki,
    /// sepet parası, yakalanan hileci), Bahşiş, Aklama (kazanç değil, kirli paranın temize dönmesi), Kesintiler (yakalanmayan hileci, haraç, rüşvet). Düzende olmayan kalem
    /// "Diğer"de görünür, hiçbiri kaybolmaz.
    /// </remarks>
    [CreateAssetMenu(menuName = "MrWashee/UI/Day Report Config", fileName = "DayReportConfig")]
    public sealed class DayReportConfig : ScriptableObject
    {
        [SerializeField] private DayReportSectionDefinition[] _sections =
        {
            new DayReportSectionDefinition("section.laundry", MoneyCategories.LaundryFee),
            new DayReportSectionDefinition("section.casino", MoneyCategories.TableIncome, MoneyCategories.Drink,
                MoneyCategories.BasketMoney, MoneyCategories.CaughtCheaterBounty),
            new DayReportSectionDefinition("section.tips", MoneyCategories.Tip),
            new DayReportSectionDefinition("section.laundering", MoneyCategories.Laundering),
            new DayReportSectionDefinition("section.deductions", MoneyCategories.UncaughtCheaterPenalty,
                MoneyCategories.GangProtection, MoneyCategories.PoliceBribe)
        };

        [Tooltip("Defterde gösterilmeyen kalemler (gerçek gelir/gider değil).")]
        [SerializeField] private string[] _hidden = { MoneyCategories.Sync, MoneyCategories.SaveLoad };

        [SerializeField] private string _otherTitleKey = "section.other";

        [Header("Gün sonu gazetesi (docs/27)")]
        [Tooltip("Ödül ekranı kendiliğinden kaç saniyede kapanır (atlanabilir).")]
        [Min(1f)] [SerializeField] private float _awardsShowSeconds = 25f;

        [Tooltip("Gazetenin basılma (dönerek büyüme) animasyonu (sn).")]
        [Min(0f)] [SerializeField] private float _awardsPrintSeconds = 0.6f;

        public float AwardsShowSeconds => _awardsShowSeconds;

        public float AwardsPrintSeconds => _awardsPrintSeconds;

        public DayReportLayout CreateLayout() => new DayReportLayout(_sections, _hidden, _otherTitleKey);
    }
}
