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
    /// Eşya da vurulur: serbestse savrulur, vuruş yeterince sertse kırılır (<see cref="IHittable"/>).
    /// </summary>
    public sealed class PlayerCombat : NetworkBehaviour
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[32];
        private static readonly RaycastHit[] Sight = new RaycastHit[32];
        private static readonly List<HitCandidate> Candidates = new List<HitCandidate>();
        private static readonly List<(NetworkObject target, Vector3 point)> Found = new List<(NetworkObject, Vector3)>();

        [SerializeField] private CombatConfig _config;
        [SerializeField] private PlayerMovement _movement;
        [SerializeField] private PlayerInputReader _input;
        [SerializeField] private FistsView _fists;
        [SerializeField] private PlayerGrabber _grabber;
        [SerializeField] private PlayerAvatar _avatar;
        [SerializeField] private CombatFeel _feel;

        /// <summary>Oyuncu yerde mi (#17 çeteci vuruşu: <see cref="PlayerKnockedDown"/>). Host yazar, herkes okur.</summary>
        private readonly SyncVar<bool> _knockedDown = new SyncVar<bool>(false);

        private IDisposable _knockedSubscription;
        private IDisposable _gotUpSubscription;
        private EventBus _subscribedBus;
        private CustomerDirector _director;

        public bool IsKnockedDown => _knockedDown.Value;

        /// <summary>Bir eşyaya vuruldu (her makinede): yeri ve vuruş türü. Ses buradan çalar (Feedback).</summary>
        public static event Action<Vector3, HitKind> PropHitShown;

        private float _lastLocalAttack = -10f;
        private float _lastServerAttack = -10f;
        private IRoleService _roles;

        private void Awake()
        {
            _knockedDown.OnChange += OnKnockedDownChanged;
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

            if (_avatar != null && _avatar.Character != null)
            {
                _avatar.Character.SetLying(next);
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

            if (IsServerInitialized && item == null)
            {
                ServerHit(target, kind, heldSeconds, null); // Host'un kendi vuruşu ağ sırasını beklemez.
            }
            else
            {
                RequestHit(target, kind, heldSeconds, item); // Eşyayla vuruş, eşyayı tutma isteğinin arkasından gitmeli.
            }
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
        /// Vurulacak hedef (NPC, başka oyuncu ya da eşya) ve vurulacak yeri. Kendini ve elindekini atlar.
        /// Nişangahın altındaki hedef önce gelir (<see cref="HitTargeting"/>); araya duvar girmişse vurulmaz,
        /// ama yumruğun kenardaki duvara, tezgaha ya da sandalyeye sürtünmesi vuruşu yutmaz.
        /// </summary>
        private NetworkObject FindTarget(Transform ignore, out Vector3 point)
        {
            var eye = _movement.EyePosition;
            var look = _movement.LookDirection;
            var layers = _movement.Config.InteractLayers;
            Candidates.Clear();
            Found.Clear();

            var count = Physics.RaycastNonAlloc(eye, look, Hits, _config.Reach + _config.HitRadius, layers, QueryTriggerInteraction.Ignore);
            Collect(count, eye, look, ignore, layers, aimed: true);
            count = Physics.SphereCastNonAlloc(eye, _config.HitRadius, look, Hits, _config.Reach, layers, QueryTriggerInteraction.Ignore);
            Collect(count, eye, look, ignore, layers, aimed: false);

            var best = HitTargeting.Pick(Candidates, _config.PersonBehindProp);
            point = best == HitTargeting.None ? eye + look * _config.Reach : Found[best].point;
            return best == HitTargeting.None ? null : Found[best].target;
        }

        private void Collect(int count, Vector3 eye, Vector3 look, Transform ignore, int layers, bool aimed)
        {
            for (var i = 0; i < count; i++)
            {
                var collider = Hits[i].collider;
                if (IsOwn(collider, ignore))
                {
                    continue;
                }

                var target = Target(collider, out var isPerson);
                if (target == null)
                {
                    continue;
                }

                // Küre hedefin içinde başladıysa (dip dibe) çarpma noktası yoktur.
                var point = Hits[i].distance > 0f ? Hits[i].point : ClosestPoint(collider, eye + look * _config.HitRadius);
                if (!IsBlocked(eye, point, ignore, layers))
                {
                    Candidates.Add(new HitCandidate(Vector3.Distance(eye, point), isPerson, aimed));
                    Found.Add((target, point));
                }
            }
        }

        private bool IsOwn(Collider collider, Transform ignore)
        {
            var t = collider.transform;
            return t.IsChildOf(transform) || (ignore != null && t.IsChildOf(ignore));
        }

        /// <summary>Gözle vurulacak yer arasında duvar, tezgah gibi vurulamayan bir şey var mı?</summary>
        private bool IsBlocked(Vector3 eye, Vector3 point, Transform ignore, int layers)
        {
            var way = point - eye;
            var distance = way.magnitude;
            if (distance < 0.01f)
            {
                return false;
            }

            var count = Physics.RaycastNonAlloc(eye, way / distance, Sight, distance - 0.01f, layers, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                if (!IsOwn(Sight[i].collider, ignore) && Target(Sight[i].collider, out _) == null)
                {
                    return true;
                }
            }

            return false;
        }

        private static NetworkObject Target(Collider collider, out bool isPerson)
        {
            isPerson = true;
            var body = collider.GetComponentInParent<CombatBody>();
            if (body != null)
            {
                return body.NetworkObject;
            }

            var player = collider.GetComponentInParent<PlayerMovement>();
            if (player != null)
            {
                return player.NetworkObject;
            }

            isPerson = false;
            var prop = collider.GetComponentInParent<IHittable>() as NetworkBehaviour;
            if (prop != null)
            {
                return ((IHittable)prop).CanBeHit ? prop.NetworkObject : null;
            }

            var loose = collider.GetComponentInParent<GrabbableBody>();
            return loose != null && loose.GrabEnabled && loose.PhysicsEnabled ? loose.NetworkObject : null;
        }

        /// <summary><c>Collider.ClosestPoint</c> dışbükey olmayan mesh'te çalışmaz; orada sınır kutusu yeter.</summary>
        private static Vector3 ClosestPoint(Collider collider, Vector3 from) =>
            collider is MeshCollider mesh && !mesh.convex ? collider.bounds.ClosestPoint(from) : collider.ClosestPoint(from);

        // ---- Host ----

        [ServerRpc]
        private void RequestHit(NetworkObject target, HitKind kind, float heldSeconds, GrabbableBody item) =>
            ServerHit(target, kind, heldSeconds, item);

        private void ServerHit(NetworkObject target, HitKind kind, float heldSeconds, GrabbableBody item)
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

            // Dolum süresini istemci söyler: son kabul edilen vuruştan beri geçenden uzun olamaz.
            heldSeconds = CombatRules.ClampHeld(heldSeconds, Time.time - _lastServerAttack, _config.HostCooldownTolerance);

            // Bildirilen eşya gerçekten bu oyuncunun elinde mi? Değilse yok sayılır (görüş denetimi de ona güvenmez).
            if (item != null && (!item.IsSpawned || item.HolderClientId != Owner.ClientId))
            {
                item = null;
            }

            if (kind == HitKind.Item && (item == null || !item.IsMeleeWeapon))
            {
                kind = HitKind.Punch;
            }

            if (!CanHit(target, item))
            {
                return;
            }

            _lastServerAttack = Time.time;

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
            else
            {
                HitProp(target, kind, Combatant.EffectiveCharge(heldSeconds, role));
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

        /// <summary>Host: hedef gerçekten vurulabilir mi ve en az bir yeri oyuncunun gözünden görünüyor mu? (İstemcinin seçimine güvenilmez.)</summary>
        private bool CanHit(NetworkObject target, GrabbableBody item)
        {
            var ignore = item != null ? item.transform : null;
            var eye = _movement.EyePosition;
            var layers = _movement.Config.InteractLayers;
            foreach (var c in target.GetComponentsInChildren<Collider>())
            {
                if (c.enabled && !c.isTrigger && Target(c, out _) == target
                    && (!IsBlocked(eye, ClosestPoint(c, eye), ignore, layers) || !IsBlocked(eye, c.bounds.center, ignore, layers)))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Host: eşyaya vuruş. Kırılmazsa ve serbestse bakılan yöne savrulur; ses herkese gider.</summary>
        private void HitProp(NetworkObject target, HitKind kind, float charge)
        {
            var by = _avatar != null ? _avatar.Id : (PlayerId?)null;
            var look = _movement.LookDirection;
            var hits = _config.PropHits;
            var prop = target.GetComponent<IHittable>();
            if (prop != null)
            {
                prop.ServerHit(hits.ImpactSpeed(kind, charge), look, by);
            }

            if ((prop == null || prop.CanBeHit) && target.TryGetComponent<GrabbableBody>(out var loose))
            {
                loose.ServerPush(look * hits.LaunchSpeed(kind, charge), by);
            }

            RpcPropHit(target.transform.position, kind);
        }

        [ObserversRpc]
        private void RpcPropHit(Vector3 position, HitKind kind) => PropHitShown?.Invoke(position, kind);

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

                var p = ClosestPoint(c, eye);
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
