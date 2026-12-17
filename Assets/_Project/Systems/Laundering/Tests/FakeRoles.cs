using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Laundering.Tests
{
    /// <summary>Testler için basit rol servisi: oyuncu → rol.</summary>
    internal sealed class FakeRoles : IRoleService
    {
        private readonly Dictionary<PlayerId, RoleId> _roles = new Dictionary<PlayerId, RoleId>();

        public FakeRoles Set(PlayerId player, RoleId role)
        {
            _roles[player] = role;
            return this;
        }

        public RoleId GetRole(PlayerId player) => _roles.TryGetValue(player, out var role) ? role : RoleId.None;

        public bool TryGetPlayer(RoleId role, out PlayerId player)
        {
            foreach (var pair in _roles)
            {
                if (pair.Value == role)
                {
                    player = pair.Key;
                    return true;
                }
            }

            player = default;
            return false;
        }

        public IReadOnlyList<RoleId> EmptyRoles
        {
            get
            {
                var empty = new List<RoleId>();
                foreach (var role in RoleIds.All)
                {
                    if (!TryGetPlayer(role, out _))
                    {
                        empty.Add(role);
                    }
                }

                return empty;
            }
        }

        public bool CanActAs(PlayerId player, RoleId role)
        {
            var own = GetRole(player);
            if (own == role)
            {
                return true;
            }

            return own == RoleId.Bartender && !TryGetPlayer(role, out _);
        }
    }
}
