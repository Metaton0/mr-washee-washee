using MrWashee.Shared;

namespace MrWashee.Machines
{
    /// <summary>Makine işini kim, ne hızda yapar (docs/02, docs/10 boş rol tablosu). Düz C#.</summary>
    public static class MachineRoles
    {
        /// <summary>
        /// Tamir süresi çarpanı: çamaşırhaneci (ya da rol servisi yoksa herkes) ×1; çamaşırhanecinin yerine geçen
        /// barmen <paramref name="standInScale"/> (docs/10: ×1,5).
        /// </summary>
        public static float RepairScale(IRoleService roles, PlayerId actor, float standInScale) =>
            roles != null && roles.GetRole(actor) != RoleId.Laundromat ? System.Math.Max(1f, standInScale) : 1f;
    }
}
