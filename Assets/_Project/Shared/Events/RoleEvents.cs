namespace MrWashee.Shared
{
    /// <summary>
    /// Bir oyuncunun rolü değişti (seçti, bıraktı ya da oyundan ayrıldı). <see cref="NewRole"/>
    /// <see cref="RoleId.None"/> ise rol boşaldı. Yayıncı: <c>Roles</c> (yalnızca host).
    /// </summary>
    public readonly struct RoleChanged : IGameEvent
    {
        public PlayerId Player { get; }
        public RoleId PreviousRole { get; }
        public RoleId NewRole { get; }

        public RoleChanged(PlayerId player, RoleId previousRole, RoleId newRole)
        {
            Player = player;
            PreviousRole = previousRole;
            NewRole = newRole;
        }
    }
}
