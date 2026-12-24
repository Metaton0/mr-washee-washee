using System.Collections.Generic;
using System.Linq;
using MrWashee.DayCycle;
using MrWashee.Economy;
using MrWashee.Roles;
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

        [Tooltip("Oyuncu sayısı çarpanları (docs/10): polis rüşveti tabanı (ExtortionBase) ve sivil polis sıklığı (IncidentFrequency). Boşsa ×1.")]
        [SerializeField] private PlayerScalingConfig _playerScaling;

        [Tooltip("Gün sonu gazetesi (ödül ekranı, docs/27). Boşsa ödül hesaplanmaz, ekran açılmaz.")]
        [SerializeField] private AwardsConfig _awards;

        [Tooltip("Rastgele gün olayları (docs/30, öneri). Boşsa yalnızca gün tanımlarındaki olaylar olur.")]
        [SerializeField] private RandomEventPool _randomEvents;

        [Header("Günü bitir isteği (#176)")]
        [Tooltip("Onay beklerken gün düğmesinin saniyedeki atış sayısı.")]
        [Min(0f)] [SerializeField] private float _askPulsesPerSecond = 1.4f;

        [Tooltip("Atışta düğmenin büyüme oranı.")]
        [Range(0f, 1f)] [SerializeField] private float _askGrow = 0.22f;

        [Tooltip("Atışın tepesinde uyarı lambasının parlaklığı.")]
        [Min(0f)] [SerializeField] private float _askLight = 2.5f;

        public float AskPulsesPerSecond => _askPulsesPerSecond;

        public float AskGrow => _askGrow;

        public float AskLight => _askLight;

        public EconomyConfig Economy => _economy;

        public SuspicionConfig Suspicion => _suspicion;

        public IReadOnlyList<DayDefinition> Days => _days;

        public PlayerScalingConfig PlayerScaling => _playerScaling;

        public AwardsConfig Awards => _awards;

        /// <summary>Rastgele olaylar; havuz atanmadıysa <c>null</c>.</summary>
        public RandomEvents CreateRandomEvents() => _randomEvents != null ? _randomEvents.Create() : null;

        public DayPlanBook CreatePlanBook() =>
            new DayPlanBook(_days.Where(d => d != null).Select(d => d.ToPlan()), _defaultOpenSeconds);
    }
}
