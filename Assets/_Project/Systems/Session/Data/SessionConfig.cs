using System.Collections.Generic;
using System.Linq;
using MrWashee.DayCycle;
using MrWashee.Economy;
using MrWashee.Suspicion;
using UnityEngine;

namespace MrWashee.Session
{
    /// <summary>Oturumun ortak ayarları: kasa, şüphe ve gün tanımları.</summary>
    [CreateAssetMenu(menuName = "MrWashee/Session/Session Config", fileName = "SessionConfig")]
    public sealed class SessionConfig : ScriptableObject
    {
        [SerializeField] private EconomyConfig _economy;
        [SerializeField] private SuspicionConfig _suspicion;

        [Tooltip("Gün tanımları (açık süre + gün olayları). Tanımı olmayan gün varsayılan süreyle, olaysız açılır.")]
        [SerializeField] private List<DayDefinition> _days = new List<DayDefinition>();

        [Min(1f)] [SerializeField] private float _defaultOpenSeconds = 720f;

        public EconomyConfig Economy => _economy;

        public SuspicionConfig Suspicion => _suspicion;

        public IReadOnlyList<DayDefinition> Days => _days;

        public DayPlanBook CreatePlanBook() =>
            new DayPlanBook(_days.Where(d => d != null).Select(d => d.ToPlan()), _defaultOpenSeconds);
    }
}
