using System.Collections.Generic;

namespace MrWashee.Shared
{
    /// <summary>
    /// Kim hangi rolde? Rolleri <c>Roles</c> sistemi tutar (yalnızca host değiştirir, ağda senkron);
    /// diğer sistemler buradan sorgular. Bir rol tek oyuncuya; 5'ten az oyuncuda boş roller boş kalır (docs/02).
    /// </summary>
    public interface IRoleService
    {
        /// <summary>Oyuncunun rolü; seçmemişse <see cref="RoleId.None"/>.</summary>
        RoleId GetRole(PlayerId player);

        /// <summary>Rolü alan oyuncu var mı?</summary>
        bool TryGetPlayer(RoleId role, out PlayerId player);

        /// <summary>Kimsenin almadığı roller.</summary>
        IReadOnlyList<RoleId> EmptyRoles { get; }

        /// <summary>
        /// Oyuncu bu rolün işini yapabilir mi? Kendi rolüyse evet; ayrıca barmen, boş kalan bir rolün
        /// yerine geçebilir (docs/02, onaylı). Yavaşlık çarpanı ilgili sistemin işidir.
        /// </summary>
        bool CanActAs(PlayerId player, RoleId role);
    }
}
