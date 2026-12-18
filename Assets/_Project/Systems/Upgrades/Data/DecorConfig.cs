using UnityEngine;

namespace MrWashee.Upgrades
{
    /// <summary>Dekor sayıları (docs/10 "Geliştirmeler": parça başına +2 baz mutluluk, en fazla +20). Kodda sayı yok.</summary>
    [CreateAssetMenu(fileName = "DecorConfig", menuName = "MrWashee/Upgrades/Decor Config")]
    public sealed class DecorConfig : ScriptableObject
    {
        [Tooltip("Yerleştirilmiş parça başına yeni müşterinin baz mutluluğu (docs/10: +2).")]
        [Min(0f)] [SerializeField] private float _moodPerPiece = 2f;

        [Tooltip("Toplam en fazla (docs/10: +20).")]
        [Min(0f)] [SerializeField] private float _maxMoodBonus = 20f;

        [Tooltip("Öneri: hile tespitçisinin bir parçayı yerleştirme süresi (sn). Bu sırada masalara bakmaz (docs/02 gerilimi).")]
        [Min(0f)] [SerializeField] private float _placeSeconds = 5f;

        public DecorRules Rules => new DecorRules(_moodPerPiece, _maxMoodBonus, _placeSeconds);
    }
}
