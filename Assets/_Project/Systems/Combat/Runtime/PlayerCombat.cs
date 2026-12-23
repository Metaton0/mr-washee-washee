using System.Collections.Generic;
using System;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Customers;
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

        [Tooltip("Yere düşünce yatırılacak görsel (Graphics). Boşsa yalnızca girdi kapanır.")]
        [SerializeField] private Transform _graphics;

        /// <summary>Oyuncu yerde mi (#17 çeteci vuruşu: <see cref="PlayerKnockedDown"/>). Host yazar, herkes okur.</summary>
        private readonly SyncVar<bool> _knockedDown = new SyncVar<bool>(false);

        private IDisposable _knockedSubscription;
        private IDisposable _gotUpSubscription;
        private EventBus _subscribedBus;
        private CustomerDirector _director;
        private Quaternion _graphicsRest;

        public bool IsKnockedDown => _knockedDown.Value;

        private float _lastLocalAttack = -10f;
        private float _lastServerAttack = -10f;
        private IRoleService _roles;

        private void Awake()
        {
            _knockedDown.OnChange += OnKnockedDownChanged;
            if (_graphics != null)
            {
                _graphicsRest = _graphics.localRotation;
            }
        }

        private void OnDestroy()
        {
            _knockedDown.OnChange -= OnKnockedDownChanged;
            Unsubscribe();
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            Unsubscribe();
        }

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
            if (IsServerInitialized)
            {
                EnsureSubscribed();
            }

            if (!IsOwner || _input == null || !_input.IsReading)
            {
                return;
            }

            if (_input.PushPressedThisFrame && (_grabber == null || !_grabber.IsHolding))
            {
                Attack(HitKind.Push, 0f, null);
            }
        }

        // ---- Yere düşme (#17 çeteci vuruşu) ----

        /// <summary>Host: olayları session bus'ından dinler (bus, CustomerDirector bağlanınca hazır olur).</summary>
        private void EnsureSubscribed()
        {
            // Oturum bağlayıcısı director'ı ortak olay yoluna sonradan bağlayabilir: yol değişince yeniden abone ol.
            _director = _director != null ? _director : FindFirstObjectByType<CustomerDirector>();
            var bus = _director != null ? _director.Bus : null;
            if (bus == null || bus == _subscribedBus)
            {
                return;
            }

            Unsubscribe();
            _subscribedBus = bus;
            _knockedSubscription = bus.Subscribe<PlayerKnockedDown>(OnPlayerKnockedDown);
            _gotUpSubscription = bus.Subscribe<PlayerGotUp>(OnPlayerGotUp);
        }

        private void Unsubscribe()
        {
            _knockedSubscription?.Dispose();
            _gotUpSubscription?.Dispose();
            _knockedSubscription = null;
            _gotUpSubscription = null;
            _subscribedBus = null;
        }

        private void OnPlayerKnockedDown(PlayerKnockedDown e)
        {
            if (_avatar != null && e.Player.Equals(_avatar.Id))
            {
                _knockedDown.Value = true;
            }
        }

        private void OnPlayerGotUp(PlayerGotUp e)
        {
            if (_avatar != null && e.Player.Equals(_avatar.Id))
            {
                _knockedDown.Value = false;
            }
        }

        private void OnKnockedDownChanged(bool previous, bool next, bool asServer)
        {
            if (asServer && IsClientInitialized)
            {
                return; // Host: istemci tarafı çağrısı uygular.
            }

            if (_input != null && IsOwner)
            {
                _input.Blocked = next;
            }

            if (_graphics != null)
            {
                _graphics.localRotation = next ? _graphicsRest * Quaternion.Euler(-90f, 0f, 0f) : _graphicsRest;
            }

            if (_feel != null && IsOwner)
            {
                _feel.SetDowned(next);
            }

            if (next && _grabber != null && IsOwner)
            {
                _grabber.DropHeld();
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
            if (_knockedDown.Value)
            {
                return;
            }

            var role = RoleSettings();
            if (Time.time - _lastLocalAttack < role.CooldownSeconds)
            {
                return;
            }

            _lastLocalAttack = Time.time;
            var target = FindTarget(item != null ? item.transform : null, out var point);
            ShowAttack(kind, target != null ? point : (Vector3?)null, role.CooldownSeconds);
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

        // ---- Görünüş: eller hedefe uzanır, öteki oyuncular da görür ----

        private void ShowAttack(HitKind kind, Vector3? point, float cooldown)
        {
            var left = kind != HitKind.Item && (kind == HitKind.Push || (_fists != null && !_fists.Motion.RightActive));
            var right = kind != HitKind.Item && (kind == HitKind.Push || !left);
            if (_fists != null)
            {
                _fists.RestUntil(Time.time + cooldown);
                if (kind == HitKind.Punch)
                {
                    _fists.AimPunch(point);
                }
                else if (kind == HitKind.Push)
                {
                    _fists.Shove(point);
                }
            }

            if (kind == HitKind.Item)
            {
                // Sallanan eşyayı ağ taşır; öteki oyuncularda kol eşyayı izler.
                _grabber.Swing.Begin();
                return;
            }

            ShowStrike(left, right, point ?? Vector3.zero, point.HasValue);
            SendStrike(left, right, point ?? Vector3.zero, point.HasValue);
        }

        [ServerRpc]
        private void SendStrike(bool left, bool right, Vector3 point, bool aimed) => RpcStrike(left, right, point, aimed);

        [ObserversRpc(ExcludeOwner = true)]
        private void RpcStrike(bool left, bool right, Vector3 point, bool aimed) => ShowStrike(left, right, point, aimed);

        private void ShowStrike(bool left, bool right, Vector3 point, bool aimed)
        {
            if (_avatar != null && _avatar.Character != null)
            {
                _avatar.Character.Strike(left, right, aimed ? point : (Vector3?)null);
            }
        }

        /// <summary>
        /// Bakılan yöndeki en yakın vurulabilir hedef (NPC ya da başka oyuncu) ve vurulacak yeri. Kendini ve elindekini atlar.
        /// </summary>
        private NetworkObject FindTarget(Transform ignore, out Vector3 point)
        {
            var eye = _movement.EyePosition;
            var look = _movement.LookDirection;
            var layers = _movement.Config.InteractLayers;
            var count = Physics.SphereCastNonAlloc(eye, _config.HitRadius, look, Hits, _config.Reach, layers, QueryTriggerInteraction.Ignore);
            NetworkObject best = null;
            var bestDistance = float.MaxValue;
            point = eye + look * _config.Reach;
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
                // Küre hedefin içinde başladıysa (dip dibe) çarpma noktası yoktur.
                point = hit.distance > 0f ? hit.point : hit.collider.ClosestPoint(eye + look * _config.HitRadius);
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
            if (target == null || !target.IsSpawned || target == NetworkObject || _config == null || _knockedDown.Value)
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
                body.ServerHit(kind, charge, role, direction, _avatar != null ? _avatar.Id : (PlayerId?)null);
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
                    StartCoroutine(DespawnBroken(item.NetworkObject));
                }
            }
        }

        /// <summary>Kırılan eşya: önce gizlenir, sahiplik değişikliği istemcilere ulaştıktan sonra despawn olur.</summary>
        private System.Collections.IEnumerator DespawnBroken(NetworkObject item)
        {
            foreach (var r in item.GetComponentsInChildren<Renderer>())
            {
                r.enabled = false;
            }

            foreach (var c in item.GetComponentsInChildren<Collider>())
            {
                c.enabled = false;
            }

            yield return new WaitForSeconds(0.25f);
            if (item != null && item.IsSpawned)
            {
                ServerManager.Despawn(item);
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

        public void EditorSetGraphics(Transform graphics) => _graphics = graphics;
#endif
    }
}
