using UnityEngine;

namespace MrWashee.Economy
{
    /// <summary>Büyük mafya vadesi (docs/10 "Mafya vadesi", docs/28). Oyuncu sayısı çarpanı Session'dan gelir (PlayerScalingConfig).</summary>
    [CreateAssetMenu(fileName = "DebtConfig", menuName = "MrWashee/Economy/Debt Config")]
    public sealed class DebtConfig : ScriptableObject
    {
        [Tooltip("Mafyanın adamları ilk kez bu günün sonunda gelir, vadeyi haber verir (demo finali). Ödeme istenmez.")]
        [Min(1)][SerializeField] private int _announceDay = 5;

        [Tooltip("İlk vade günü (gün sonu).")]
        [Min(1)][SerializeField] private int _firstDueDay = 10;

        [Tooltip("Vadeler arası gün.")]
        [Min(1)][SerializeField] private int _intervalDays = 5;

        [Tooltip("İlk vade (₺ temiz, 5 oyuncu).")]
        [Min(0)][SerializeField] private int _firstAmount = 3000;

        [Tooltip("Her vadede çarpan.")]
        [Min(1f)][SerializeField] private float _growth = 1.5f;

        [Tooltip("Ödenemeyen kalanın sonraki vadeye çarpanı.")]
        [Min(1f)][SerializeField] private float _unpaidMultiplier = 2f;

        [Tooltip("Yaptırım süresi (gün).")]
        [Min(1)][SerializeField] private int _penaltyDays = 5;

        [Tooltip("Kaçıncı ödenemeyen vadede oyun biter.")]
        [Min(1)][SerializeField] private int _strikesToLose = 2;

        public int AnnounceDay => _announceDay;
        public int FirstDueDay => _firstDueDay;
        public int IntervalDays => _intervalDays;
        public int FirstAmount => _firstAmount;
        public float Growth => _growth;
        public float UnpaidMultiplier => _unpaidMultiplier;
        public int PenaltyDays => _penaltyDays;
        public int StrikesToLose => _strikesToLose;

        public DebtRules CreateRules() => new DebtRules(_announceDay, _firstDueDay, _intervalDays, _firstAmount, _growth,
            _unpaidMultiplier, _penaltyDays, _strikesToLose);
    }
}
