using MrWashee.Shared;

namespace MrWashee.Upgrades
{
    /// <summary>Dekoru kim yerleştirir (docs/02 hile tespitçisi + dekorcu, docs/10 boş rol tablosu). Düz C#.</summary>
    public static class DecorRoles
    {
        /// <summary>
        /// Hile tespitçisi ya da onun yerine geçebilen barmen yerleştirir; tespitçi rolü boşsa herkes ("Dekoru herkes
        /// yerleştirebilir"). Rol servisi yoksa (deneme sahnesi) herkes. Barmen ancak tespitçi boşken yerleştirebildiği
        /// ve o durumda herkes yerleştirebildiği için vekil yavaşlığı (×1,5) burada yok.
        /// </summary>
        public static bool CanPlace(IRoleService roles, PlayerId actor) =>
            roles == null || roles.CanActAs(actor, RoleId.CheatSpotter) || !roles.TryGetPlayer(RoleId.CheatSpotter, out _);
    }
}
