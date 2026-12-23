using MrWashee.Shared;

namespace MrWashee.Upgrades
{
    /// <summary>Dekoru kim yerleştirir (docs/02 hile tespitçisi + dekorcu, docs/10 boş rol tablosu). Düz C#.</summary>
    public static class DecorRoles
    {
        /// <summary>Dekoru kim yerleştirir? Rol kilidi yok (docs/02, karar Ferhat 2026-12-19): herkes yapabilir.</summary>
        public static bool CanPlace(IRoleService roles, PlayerId actor) => true;
    }
}
