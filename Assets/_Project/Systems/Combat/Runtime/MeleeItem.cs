using UnityEngine;

namespace MrWashee.Combat
{
    /// <summary>
    /// Elde vurulan eşya (sopa, şişe; docs/13 "Eşyayla vur"). Aynı nesnede <c>GrabbableBody</c> "Is Melee Weapon" açık olmalı:
    /// tutarken sol tık fırlatmaz, vurur. Şişe ilk vuruşta kırılır.
    /// </summary>
    public sealed class MeleeItem : MonoBehaviour
    {
        [Tooltip("İlk vuruşta kırılır (şişe). Enkaz/tamir #35 ile gelir.")]
        [SerializeField] private bool _breaksOnHit;

        public bool BreaksOnHit => _breaksOnHit;
    }
}
