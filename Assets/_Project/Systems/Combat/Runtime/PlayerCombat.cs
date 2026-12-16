using System.Collections.Generic;
using FishNet.Object;
using MrWashee.Player;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Combat
{
    /// <summary>
    /// Oyuncunun vuruşları (docs/13): yumruk (sol tık, basılı tut = güçlü), itme (sağ tık), elde sopa/şişeyle vuruş.
    /// İstemci vuruşu hemen hisseder (donma + sarsıntı), host doğrular (menzil, bekleme, rol) ve sonucu uygular.
    /// Takım arkadaşına yumruk da itme de yalnızca iter (karar: dost teması yalnızca itme).
    /// </summary>
    public sealed class PlayerCombat : NetworkBehaviour
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        [SerializeField] private CombatConfig _config;
        [SerializeField] private PlayerMovement _movement;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private FistsView _fists;
        [SerializeField] private PlayerGrabber _grabber;
        [SerializeField] private PlayerAvatar _avatar;
        [SerializeField] private CombatFeel _feel;

        private float _lastLocalAttack = -10f;
        private float _lastServerAttack = -10f;
        private IRoleService _roles;

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (!IsOwner)
            {
                return;
            }

            if (_fists != null)
            {
                _fists.PunchReleased += OnPunchReleased;
            }

            if (_grabber != null)
            {
                _grabber.MeleeSwung += OnMeleeSwung;
            }
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            if (_fists != null)
            {
                _fists.PunchReleased -= OnPunchReleased;
            }

            if (_grabber != null)
            {
                _grabber.MeleeSwung -= OnMeleeSwung;
            }
        }

        private void Update()
        {
            if (!IsOwner || _input == null || !_input.IsReading)
            {
                return;
            }

            if (_input.PushPressedThisFrame && (_grabber == null || !_grabber.IsHolding))
            {
                Attack(HitKind.Push, 0f, null);
            }
        }

        private void OnPunchReleased(float charge01)
        {
            var heldSeconds = charge01 * _movement.Config.Fists.ChargeDuration;
            Attack(HitKind.Punch, heldSeconds, null);
        }

        private void OnMeleeSwung(GrabbableBody item)
        {
            if (item != null && item.GetComponent<MeleeItem>() != null)
            {
                Attack(HitKind.Item, 0f, item);
            }
        }

        private void Attack(HitKind kind, float heldSeconds, GrabbableBody item)
        {
            var role = RoleSettings();
            if (Time.time - _lastLocalAttack < role.CooldownSeconds)
            {
                return;
            }

            _lastLocalAttack = Time.time;
            var target = FindTarget(item != null ? item.transform : null);
            if (target == null)
            {
                return;
            }

            if (_feel != null && kind != HitKind.Push)
            {
                _feel.Hit(kind == HitKind.Item || Combatant.EffectiveCharge(heldSeconds, role) >= 1f);
            }

            RequestHit(target, kind, heldSeconds, item);
        }

        /// <summary>Bakılan yöndeki en yakın vurulabilir hedef (NPC ya da başka oyuncu). Kendini ve elindekini atlar.</summary>
        private NetworkObject FindTarget(Transform ignore)
        {
            var eye = _movement.EyePosition;
            var look = _movement.LookDirection;
            var layers = _movement.Config.InteractLayers;
            var count = Physics.SphereCastNonAlloc(eye, _config.HitRadius, look, Hits, _config.Reach, layers, QueryTriggerInteraction.Ignore);
            NetworkObject best = null;
            var bestDistance = float.MaxValue;
            for (var i = 0; i < count; i++)
            {
                var hit = Hits[i];
                var t = hit.collider.transform;
                if (t.IsChildOf(transform) || (ignore != null && t.IsChildOf(ignore)) || hit.distance >= bestDistance)
                {
                    continue;
                }

                var nob = Target(hit.collider);
                if (nob == null)
                {
                    // Duvar vb.: arkasındakine vurulmaz.
                    if (hit.distance > 0f)
                    {
                        bestDistance = hit.distance;
                        best = null;
                    }

                    continue;
                }

                bestDistance = hit.distance;
                best = nob;
            }

            return best;
        }

        private static NetworkObject Target(Collider collider)
        {
            var body = collider.GetComponentInParent<CombatBody>();
            if (body != null)
            {
                return body.NetworkObject;
            }

            var player = collider.GetComponentInParent<PlayerMovement>();
            return player != null ? player.NetworkObject : null;
        }

        // ---- Host ----

        [ServerRpc]
        private void RequestHit(NetworkObject target, HitKind kind, float heldSeconds, GrabbableBody item)
        {
            if (target == null || !target.IsSpawned || target == NetworkObject || _config == null)
            {
                return;
            }

            var role = RoleSettings();
            if (!CombatRules.CooldownPassed(Time.time - _lastServerAttack, role.CooldownSeconds, _config.HostCooldownTolerance))
            {
                return;
            }

            if (!IsWithinReach(target))
            {
                return;
            }

            _lastServerAttack = Time.time;

            // Eşyayla vuruş: eşya gerçekten bu oyuncunun elinde mi?
            if (kind == HitKind.Item && (item == null || !item.IsSpawned || item.HolderClientId != Owner.ClientId || !item.IsMeleeWeapon))
            {
                kind = HitKind.Punch;
                item = null;
            }

            var direction = CombatRules.Flat(_movement.LookDirection);
            var body = target.GetComponent<CombatBody>();
            if (body != null)
            {
                var charge = kind == HitKind.Punch ? Combatant.EffectiveCharge(heldSeconds, role) : 0f;
                body.ServerHit(kind, charge, role, direction);
            }
            else if (target.TryGetComponent<PlayerMovement>(out var other))
            {
                // Dost teması yalnızca itme (karar): yumruk da itme de hasarsız iter.
                other.ApplyKnockback(direction * _config.PushPlayerSpeed);
            }

            if (item != null && kind == HitKind.Item)
            {
                var melee = item.GetComponent<MeleeItem>();
                if (melee != null && melee.BreaksOnHit)
                {
                    // Önce sahipliği geri al: tutan istemci despawn'dan sonra bu nesne için paket göndermesin.
                    item.ServerReclaim();
                    ServerManager.Despawn(item.NetworkObject);
                }
            }
        }

        private bool IsWithinReach(NetworkObject target)
        {
            var eye = _movement.EyePosition;
            var best = float.MaxValue;
            var closest = target.transform.position;
            foreach (var c in target.GetComponentsInChildren<Collider>())
            {
                if (!c.enabled)
                {
                    continue;
                }

                var p = c.ClosestPoint(eye);
                var d = (p - eye).sqrMagnitude;
                if (d < best)
                {
                    best = d;
                    closest = p;
                }
            }

            return InteractionReach.IsWithinReach(eye, closest, _config.Reach + _config.HitRadius, _config.HostReachTolerance);
        }

        private RoleCombatSettings RoleSettings()
        {
            if (_roles == null)
            {
                _roles = FindRoles();
            }

            var role = _roles != null && _avatar != null ? _roles.GetRole(_avatar.Id) : RoleId.None;
            return _config.For(role);
        }

        private static IRoleService FindRoles()
        {
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (behaviour is IRoleService roles)
                {
                    return roles;
                }
            }

            return null;
        }

#if UNITY_EDITOR
        public void EditorSetup(CombatConfig config, PlayerMovement movement, PlayerInputReader input, FistsView fists,
            PlayerGrabber grabber, PlayerAvatar avatar, CombatFeel feel)
        {
            _config = config;
            _movement = movement;
            _input = input;
            _fists = fists;
            _grabber = grabber;
            _avatar = avatar;
            _feel = feel;
        }
#endif
    }
}
