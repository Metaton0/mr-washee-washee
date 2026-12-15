using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Roles
{
    /// <summary>
    /// Kim hangi rolde: kurallar (docs/02, docs/16). Düz C#; ağ bilmez, host'ta çalışır.
    /// <list type="bullet">
    /// <item>Bir rol tek oyuncuya, bir oyuncu tek role.</item>
    /// <item>Boş roller boş kalır, kimse otomatik atanmaz.</item>
    /// <item>Ayrılan oyuncunun rolü boşalır; aynı oyuncu dönünce eski rolü boşsa ona döner.</item>
    /// <item>Barmen boş kalan bir rolün işini yapabilir.</item>
    /// </list>
    /// </summary>
    public sealed class RoleAssignments : IRoleService
    {
        private readonly Dictionary<PlayerId, RoleId> _roleByPlayer = new Dictionary<PlayerId, RoleId>();
        private readonly Dictionary<RoleId, PlayerId> _playerByRole = new Dictionary<RoleId, PlayerId>();
        private readonly Dictionary<PlayerId, RoleId> _roleBeforeLeaving = new Dictionary<PlayerId, RoleId>();
        private readonly List<RoleId> _empty = new List<RoleId>();

        /// <summary>Bir oyuncunun rolü değişti. Host bunu <see cref="EventBus"/>'a yayınlar.</summary>
        public event Action<RoleChanged> Changed;

        public IReadOnlyList<RoleId> EmptyRoles
        {
            get
            {
                _empty.Clear();
                foreach (var role in RoleIds.All)
                {
                    if (!_playerByRole.ContainsKey(role))
                    {
                        _empty.Add(role);
                    }
                }

                return _empty;
            }
        }

        public int AssignedCount => _playerByRole.Count;

        public RoleId GetRole(PlayerId player) => _roleByPlayer.TryGetValue(player, out var role) ? role : RoleId.None;

        public bool TryGetPlayer(RoleId role, out PlayerId player) => _playerByRole.TryGetValue(role, out player);

        public bool CanActAs(PlayerId player, RoleId role)
        {
            var own = GetRole(player);
            if (own == RoleId.None || !RoleIds.IsPlayable(role))
            {
                return false;
            }

            return own == role || (own == RoleId.Bartender && !_playerByRole.ContainsKey(role));
        }

        /// <summary>Oyuncu bir rol ister. Önceki rolü varsa bırakılır.</summary>
        public ClaimResult TryClaim(PlayerId player, RoleId role)
        {
            if (!RoleIds.IsPlayable(role))
            {
                return ClaimResult.UnknownRole;
            }

            if (_playerByRole.TryGetValue(role, out var holder))
            {
                return holder.Equals(player) ? ClaimResult.Granted : ClaimResult.Taken;
            }

            var previous = GetRole(player);
            if (previous != RoleId.None)
            {
                _playerByRole.Remove(previous);
            }

            _roleByPlayer[player] = role;
            _playerByRole[role] = player;
            Changed?.Invoke(new RoleChanged(player, previous, role));
            return ClaimResult.Granted;
        }

        /// <summary>Oyuncu rolünü bırakır (lobide "rolü bırak").</summary>
        public void Release(PlayerId player)
        {
            if (!_roleByPlayer.TryGetValue(player, out var role))
            {
                return;
            }

            _roleByPlayer.Remove(player);
            _playerByRole.Remove(role);
            Changed?.Invoke(new RoleChanged(player, role, RoleId.None));
        }

        /// <summary>Oyuncu ayrıldı ya da düştü: rolü boşalır, dönerse geri almak için hatırlanır (docs/16).</summary>
        public void PlayerLeft(PlayerId player)
        {
            var role = GetRole(player);
            if (role != RoleId.None)
            {
                _roleBeforeLeaving[player] = role;
            }

            Release(player);
        }

        /// <summary>
        /// Oyuncu katıldı. Daha önce ayrılmışsa ve eski rolü hâlâ boşsa ona döner (docs/16).
        /// Döndüğü rolü verir; yoksa <see cref="RoleId.None"/>.
        /// </summary>
        public RoleId PlayerJoined(PlayerId player)
        {
            if (!_roleBeforeLeaving.TryGetValue(player, out var role))
            {
                return RoleId.None;
            }

            _roleBeforeLeaving.Remove(player);
            return TryClaim(player, role) == ClaimResult.Granted ? role : RoleId.None;
        }

        /// <summary>Tüm roller boşalır (yeni oturum, kayıt yükleme: docs/16 "roller boş başlar").</summary>
        public void Clear()
        {
            var players = new List<PlayerId>(_roleByPlayer.Keys);
            foreach (var player in players)
            {
                Release(player);
            }

            _roleBeforeLeaving.Clear();
        }
    }
}
