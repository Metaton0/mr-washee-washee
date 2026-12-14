using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.DayCycle
{
    /// <summary>
    /// Bir günün verisi ([docs/08](../../../../../docs/08-teknik-mimari.md#veri-dosyaları-scriptableobject-öneri),
    /// [docs/10](../../../../../docs/10-denge.md#gün-süresi)): numara, açık kalma süresi ve o gün tetiklenecek
    /// olaylar. Yeni gün eklemek kod değil, yeni bir <c>DayDefinition</c> dosyasıdır. Sayılar burada, kodda yok.
    /// </summary>
    [CreateAssetMenu(fileName = "Day1", menuName = "MrWashee/DayCycle/Day Definition")]
    public sealed class DayDefinition : ScriptableObject
    {
        [Tooltip("Gün numarası (1'den başlar).")]
        [Min(1)] [SerializeField] private int _dayNumber = 1;

        [Tooltip("Mekanın açık kaldığı süre (sn). 720 = 12 dk (oyun saati 20:00 → 02:00). Dolunca yeni müşteri gelmez; gün oyuncular bitirene dek sürer.")]
        [Min(1f)] [SerializeField] private float _openDurationSeconds = 720f;

        [Tooltip("Bu gün tetiklenecek olaylar. Boş olabilir.")]
        [SerializeField] private List<DayEventEntry> _events = new List<DayEventEntry>();

        public int DayNumber => _dayNumber;

        public float OpenDurationSeconds => _openDurationSeconds;

        public IReadOnlyList<DayEventEntry> Events => _events;

        /// <summary>Çalışma zamanı planını üretir.</summary>
        public DayPlan ToPlan() => new DayPlan(_dayNumber, _openDurationSeconds, _events);
    }
}
