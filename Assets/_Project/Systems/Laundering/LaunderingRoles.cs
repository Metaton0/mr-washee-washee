using MrWashee.Shared;

namespace MrWashee.Laundering
{
    /// <summary>Kasiyer işini kim yapabilir (docs/02, docs/10 boş rol tablosu).</summary>
    internal static class LaunderingRoles
    {
        /// <summary>Oyuncu kasiyer işini yapabilir mi? Rol servisi yoksa (test sahnesi) herkes yapar.</summary>
        public static bool CanAct(IRoleService roles, PlayerId actor) => roles == null || roles.CanActAs(actor, RoleId.Cashier);

        /// <summary>Kasiyer işini yapacak biri var mı: kasiyer ya da onun yerine geçebilecek barmen.</summary>
        public static bool HasCashier(IRoleService roles) =>
            roles == null || roles.TryGetPlayer(RoleId.Cashier, out _) || roles.TryGetPlayer(RoleId.Bartender, out _);

        /// <summary>Oyuncu kasiyerin yerine geçen barmen mi (işi daha yavaş yapar)?</summary>
        public static bool IsStandIn(IRoleService roles, PlayerId actor) =>
            roles != null && roles.GetRole(actor) != RoleId.Cashier;
    }
}
