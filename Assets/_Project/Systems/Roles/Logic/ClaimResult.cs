namespace MrWashee.Roles
{
    /// <summary>Rol isteğinin sonucu.</summary>
    public enum ClaimResult
    {
        /// <summary>Rol oyuncuya verildi (ya da zaten onundu).</summary>
        Granted = 0,
        /// <summary>Rolü başka bir oyuncu almış.</summary>
        Taken = 1,
        /// <summary>Böyle bir rol yok (<see cref="MrWashee.Shared.RoleId.None"/> ya da bilinmeyen sayı).</summary>
        UnknownRole = 2,
    }
}
