using MrWashee.Shared;

namespace MrWashee.Laundering
{
    /// <summary>Kasiyer işini kim yapabilir (docs/02, docs/10 boş rol tablosu).</summary>
    internal static class LaunderingRoles
    {
        /// <summary>Oyuncu kasiyer işini yapabilir mi? Rol kilidi yok (docs/02, karar Ferhat 2026-12-19): herkes yapabilir. Kasiyer olmayan daha yavaş yapar (<see cref="IsStandIn"/>).</summary>
        public static bool CanAct(IRoleService roles, PlayerId actor) => true;

        /// <summary>Kasiyer işini yapacak biri var mı: kasiyer ya da onun yerine geçebilecek barmen.</summary>
        public static bool HasCashier(IRoleService roles) =>
            roles == null || roles.TryGetPlayer(RoleId.Cashier, out _) || roles.TryGetPlayer(RoleId.Bartender, out _);

        /// <summary>Oyuncu kasiyer değil mi (işi daha yavaş yapar)?</summary>
        public static bool IsStandIn(IRoleService roles, PlayerId actor) =>
            roles != null && roles.GetRole(actor) != RoleId.Cashier;
    }
}
