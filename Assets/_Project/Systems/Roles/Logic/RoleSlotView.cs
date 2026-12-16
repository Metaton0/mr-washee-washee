using MrWashee.Shared;

namespace MrWashee.Roles
{
    /// <summary>Lobideki bir rol düğmesinin durumu.</summary>
    public enum RoleSlotState
    {
        /// <summary>Boş: seçilebilir.</summary>
        Free,
        /// <summary>Bu makinedeki oyuncunun rolü: vurgulu, basınca bırakılır.</summary>
        Mine,
        /// <summary>Başka oyuncuda: düğme kapalı, sahibi görünür.</summary>
        Taken,
    }

    /// <summary>Rol düğmesinin durumu ve tıklanabilirliği. Düz C#.</summary>
    public static class RoleSlotView
    {
        public static RoleSlotState StateOf(IRoleService roles, RoleId role, bool hasLocalPlayer, PlayerId localPlayer, out PlayerId owner)
        {
            owner = default;
            if (roles == null || !roles.TryGetPlayer(role, out owner))
            {
                return RoleSlotState.Free;
            }

            return hasLocalPlayer && owner.Equals(localPlayer) ? RoleSlotState.Mine : RoleSlotState.Taken;
        }

        /// <summary>Boş rol alınabilir, kendi rolüne basınca bırakılır; başkasının rolü kapalı.</summary>
        public static bool IsInteractable(RoleSlotState state) => state != RoleSlotState.Taken;

        /// <summary>
        /// Sahibin ekrandaki numarası. &gt; Öneri: oyuncu adları (Steam) lobi ekranına bağlanana kadar "Oyuncu N";
        /// N = <c>PlayerId</c> + 1 (host 1).
        /// </summary>
        public static int DisplayNumber(PlayerId owner) => owner.Value + 1;
    }
}
