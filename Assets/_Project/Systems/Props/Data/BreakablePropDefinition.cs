using UnityEngine;

namespace MrWashee.Props
{
    /// <summary>
    /// Kırılabilir eşya türü ([docs/13](../../../../../docs/13-kavga-fizik.md#kırılabilir-eşyalar)): kırılma eşiği ve tamir bedeli.
    /// Yeni eşya türü kod değil, bu dosyadan yenisidir (<c>Create > MrWashee > Props > Breakable Prop</c>).
    /// </summary>
    [CreateAssetMenu(fileName = "BreakableProp", menuName = "MrWashee/Props/Breakable Prop")]
    public sealed class BreakablePropDefinition : ScriptableObject
    {
        [Tooltip("Sabit metin id, ör. bottle. Değiştirme.")]
        [SerializeField] private string _typeId = "";

        [Tooltip("Kaç sert çarpmada kırılır (şişe 1, sandalye 2).")]
        [Min(1)] [SerializeField] private int _hitsToBreak = 1;

        [Tooltip("Sert çarpma sayılması için en az çarpma hızı (m/sn).")]
        [Min(0f)] [SerializeField] private float _minImpactSpeed = 4f;

        [Tooltip("İki vuruş arası en az süre (sn); sekme iki kez sayılmaz.")]
        [Min(0f)] [SerializeField] private float _hitCooldownSeconds = 0.25f;

        [Tooltip("Tamir bedeli (₺, gün sonu).")]
        [Min(0)] [SerializeField] private int _repairCost;

        public string TypeId => _typeId;

        public PropDamageRules CreateRules() => new PropDamageRules(_typeId, _hitsToBreak, _minImpactSpeed, _hitCooldownSeconds, _repairCost);
    }
}
