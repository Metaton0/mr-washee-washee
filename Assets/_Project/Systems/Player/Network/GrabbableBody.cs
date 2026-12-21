using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Tutulup fırlatılabilen fizik eşyası (docs/13: E = tut, tutarken sol tık = fırlat).
    /// Aynı GameObject'te <see cref="NetworkObject"/>, <see cref="Rigidbody"/> ve istemci yetkili bir
    /// <c>NetworkTransform</c> durur.
    /// > Öneri (ağ): fiziği her an tek taraf simüle eder, <see cref="NetworkBehaviour.IsController"/>:
    /// eşyanın sahibi varsa sahibi, yoksa host. Tutan oyuncuya host sahipliği verir; eşya bırakılıp durunca
    /// ya da süre dolunca sahiplik host'a döner (<see cref="GrabRules.ShouldReturnOwnership"/>).
    /// Diğerlerinde gövde kinematiktir, konumu NetworkTransform taşır.
    /// Tutulurken eşya ile oyuncular (tutan ve diğerleri, CharacterController dahil) birbirine çarpmaz, her makinede:
    /// yoksa oyuncu tutulan eşyanın üstüne çıkar, eşya tutma noktasına döndükçe onu havaya taşır.
    /// Bırakılınca her oyuncuyla çarpışma ayrı açılır: eşya o oyuncudan açılınca ya da kısa süre sonra (<see cref="GrabRules.ShouldRestoreHolderCollision"/>).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class GrabbableBody : NetworkBehaviour, IPlayerAttributable
    {
        [SerializeField] private Rigidbody _body;
        [Tooltip("Sahipliğin host'a dönüş süreleri buradan okunur.")]
        [SerializeField] private PlayerConfig _config;
        [Tooltip("Elde vurulacak eşya (sopa, şişe): tutarken sol tık fırlatmaz, vurur (docs/13). Vuruşu Combat yapar.")]
        [SerializeField] private bool _isMeleeWeapon;

        /// <summary>Tutan oyuncunun bağlantı numarası; -1 = kimse tutmuyor. Yalnızca host değiştirir.</summary>
        private readonly SyncVar<int> _holderClientId = new SyncVar<int>(-1);

        private bool _heldLocally;
        private bool _releasePending;
        private float _releasedAt = -1f;
        private Vector3 _lastServerPosition;
        private Collider[] _colliders = new Collider[0];
        private readonly System.Collections.Generic.List<Collider[]> _ignoredPlayers = new System.Collections.Generic.List<Collider[]>();
        private float _holderReleasedAt = -1f;
        private PlayerTouch _lastHolder;

        public float Mass => _body != null ? _body.mass : 0f;
        public Vector3 Position => _body != null ? _body.position : transform.position;
        public int HolderClientId => _holderClientId.Value;

        public bool IsMeleeWeapon => _isMeleeWeapon;

        private bool _grabEnabled = true;
        private bool _physicsEnabled = true;

        /// <summary>
        /// Şu an tutulabilir mi? Ör. NPC gövdesi yalnızca sersemken (yerde) tutulur (<c>Combat</c> ayarlar, her makinede).
        /// </summary>
        public bool GrabEnabled
        {
            get => _grabEnabled;
            set => _grabEnabled = value;
        }

        /// <summary>
        /// Fizik açık mı? Kapalıyken gövde her makinede kinematiktir (ör. ayaktaki NPC'nin pelvisi; ragdoll'da açılır).
        /// </summary>
        public bool PhysicsEnabled
        {
            get => _physicsEnabled;
            set
            {
                _physicsEnabled = value;
                ApplyAuthority();
            }
        }

        /// <summary>Gövdenin fiziğini bu makine mi simüle ediyor (sahibi ya da sahipsizken host)?</summary>
        public bool SimulatesPhysics => IsController && !IsHeld && _physicsEnabled;

        /// <summary>Başka biri (verilen bağlantı dışında) tutuyor mu?</summary>
        public bool IsHeldByOther(int clientId) => _holderClientId.Value >= 0 && _holderClientId.Value != clientId;

        private bool IsHeld => _heldLocally || (_holderClientId.Value >= 0 && !_releasePending);

        private void Awake()
        {
            if (_body == null)
            {
                _body = GetComponent<Rigidbody>();
            }

            _colliders = GetComponentsInChildren<Collider>();
            _holderClientId.OnChange += OnHolderChanged;
        }

        private void OnDestroy()
        {
            _holderClientId.OnChange -= OnHolderChanged;
            RestoreAllPlayers();
        }

        public override void OnStartNetwork()
        {
            base.OnStartNetwork();
            ApplyAuthority();
        }

        public override void OnOwnershipServer(NetworkConnection prevOwner)
        {
            base.OnOwnershipServer(prevOwner);

            // Tutan oyuncu çıktıysa (sahiplik düştü) eşya serbest kalır.
            if (!Owner.IsValid && _holderClientId.Value >= 0)
            {
                _holderClientId.Value = -1;
            }

            ApplyAuthority();
        }

        public override void OnOwnershipClient(NetworkConnection prevOwner)
        {
            base.OnOwnershipClient(prevOwner);
            ApplyAuthority();
        }

        private void OnHolderChanged(int previous, int next, bool asServer)
        {
            if (next < 0)
            {
                _releasePending = false;
                if (!_heldLocally)
                {
                    BeginHolderRestore();
                }
            }
            else
            {
                var holder = FindHolder(next);
                if (holder != null)
                {
                    IgnoreHolder(holder);
                }
            }

            ApplyAuthority();
        }

        /// <summary>Fiziği yalnızca yetkili taraf simüle eder; tutulurken herkeste kinematik.</summary>
        private void ApplyAuthority()
        {
            if (_body == null)
            {
                return;
            }

            _body.isKinematic = !IsController || IsHeld || !_physicsEnabled;
        }

        // ---- Tutan oyuncunun kendi makinesi ----

        /// <summary>Yerel oyuncu E'ye bastı: host cevabını beklemeden eşyayı eline alır.</summary>
        public void BeginLocalHold(GameObject holder)
        {
            IgnoreHolder(holder);
            _heldLocally = true;
            _releasePending = false;
            ApplyAuthority();
        }

        /// <summary>Tutulan eşyayı el noktasına taşır (FixedUpdate'te).</summary>
        public void MoveHeld(Vector3 target)
        {
            if (_body != null && _heldLocally)
            {
                _body.MovePosition(target);
            }
        }

        /// <summary>Eşyayı bırakır; sahibi bu makineyse verilen hızla serbest kalır.</summary>
        public void EndLocalHold(Vector3 velocity)
        {
            _heldLocally = false;
            _releasePending = _holderClientId.Value >= 0;
            BeginHolderRestore();
            ApplyAuthority();

            if (_body != null && !_body.isKinematic)
            {
                _body.linearVelocity = velocity;
                _body.angularVelocity = Vector3.zero;
            }
        }

        // ---- Host ----

        /// <summary>Host: eşyayı bu bağlantıya verir. Başkası tutuyorsa false.</summary>
        [Server]
        public bool TryServerGrab(NetworkConnection connection)
        {
            if (connection == null || !connection.IsValid || IsHeldByOther(connection.ClientId))
            {
                return false;
            }

            _holderClientId.Value = connection.ClientId;
            _releasedAt = -1f;
            _lastHolder.Record(ResolvePlayer(connection.ClientId), Time.time);

            if (Owner != connection)
            {
                GiveOwnership(connection);
            }

            ApplyAuthority();
            return true;
        }

        /// <summary>Host: tutan oyuncu bıraktı ya da fırlattı. Sahiplik eşya durunca host'a döner.</summary>
        [Server]
        public void ServerRelease(int clientId)
        {
            if (_holderClientId.Value != clientId)
            {
                return;
            }

            _holderClientId.Value = -1;
            _releasedAt = Time.time;
            _lastHolder.Record(ResolvePlayer(clientId), Time.time);
            _lastServerPosition = transform.position;
            ApplyAuthority();
        }

        /// <summary>Host: sahipliği hemen geri alır (ör. inanılmaz bir fırlatma hızı bildirildi).</summary>
        [Server]
        public void ServerReclaim()
        {
            _holderClientId.Value = -1;
            _releasedAt = -1f;
            RemoveOwnership();
            ApplyAuthority();
        }

        /// <summary>
        /// Host: eşyanın "kimin işi" olduğu (docs/27, ödül ekranı): şu an tutan, yoksa son <paramref name="windowSeconds"/>
        /// saniye içinde bırakan/fırlatan oyuncu.
        /// </summary>
        public bool TryGetResponsiblePlayer(float now, float windowSeconds, out PlayerId player)
        {
            if (_holderClientId.Value >= 0)
            {
                player = ResolvePlayer(_holderClientId.Value);
                return true;
            }

            return _lastHolder.TryGet(now, windowSeconds, out player);
        }

        private static PlayerId ResolvePlayer(int clientId) =>
            SessionDirectoryLookup.Resolve(SessionDirectoryLookup.FindDirectory(), clientId);

        // ---- Oyuncularla çarpışma (her makinede) ----

        private static GameObject FindHolder(int clientId)
        {
            foreach (var grabber in FindObjectsByType<PlayerGrabber>(FindObjectsSortMode.None))
            {
                if (grabber.OwnerId == clientId)
                {
                    return grabber.gameObject;
                }
            }

            return null;
        }

        /// <summary>Tutuş başladı: eşya, tutan dahil sahnedeki tüm oyuncularla çarpışmaz.</summary>
        private void IgnoreHolder(GameObject holder)
        {
            if (holder == null)
            {
                return;
            }

            RestoreAllPlayers();
            _ignoredPlayers.Add(holder.GetComponentsInChildren<Collider>());
            foreach (var grabber in FindObjectsByType<PlayerGrabber>(FindObjectsSortMode.None))
            {
                if (grabber.gameObject != holder)
                {
                    _ignoredPlayers.Add(grabber.GetComponentsInChildren<Collider>());
                }
            }

            foreach (var player in _ignoredPlayers)
            {
                SetIgnored(player, true);
            }

            _holderReleasedAt = -1f;
        }

        private void BeginHolderRestore()
        {
            if (_ignoredPlayers.Count > 0 && _holderReleasedAt < 0f)
            {
                _holderReleasedAt = Time.time;
            }
        }

        private void SetIgnored(Collider[] player, bool ignore)
        {
            foreach (var own in _colliders)
            {
                foreach (var other in player)
                {
                    if (own != null && other != null)
                    {
                        Physics.IgnoreCollision(own, other, ignore);
                    }
                }
            }
        }

        private void RestoreAllPlayers()
        {
            foreach (var player in _ignoredPlayers)
            {
                SetIgnored(player, false);
            }

            _ignoredPlayers.Clear();
            _holderReleasedAt = -1f;
        }

        private bool IsClearOf(Collider[] player, float clearance)
        {
            foreach (var own in _colliders)
            {
                if (own == null)
                {
                    continue;
                }

                var bounds = own.bounds;
                bounds.Expand(clearance * 2f);
                foreach (var other in player)
                {
                    if (other != null && other.enabled && bounds.Intersects(other.bounds))
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        /// <summary>Bırakıldıktan sonra her oyuncuyla çarpışma ayrı ayrı açılır: fırlatılan eşya uzaktaki oyuncuya çarpar.</summary>
        private void TickHolderCollision()
        {
            if (_ignoredPlayers.Count == 0 || _holderReleasedAt < 0f || _config == null)
            {
                return;
            }

            var held = IsHeld;
            var elapsed = Time.time - _holderReleasedAt;
            for (var i = _ignoredPlayers.Count - 1; i >= 0; i--)
            {
                var player = _ignoredPlayers[i];
                var restore = GrabRules.ShouldRestoreHolderCollision(
                    held, elapsed, IsClearOf(player, _config.HolderCollisionClearance), _config.HolderCollisionRestoreTime);
                if (restore)
                {
                    SetIgnored(player, false);
                    _ignoredPlayers.RemoveAt(i);
                }
            }

            if (_ignoredPlayers.Count == 0)
            {
                _holderReleasedAt = -1f;
            }
        }

        private void Update()
        {
            TickHolderCollision();

            if (!IsServerInitialized || _releasedAt < 0f || _config == null)
            {
                return;
            }

            if (!Owner.IsValid || _holderClientId.Value >= 0)
            {
                _releasedAt = -1f;
                return;
            }

            var position = transform.position;
            var speed = Time.deltaTime > 0f ? (position - _lastServerPosition).magnitude / Time.deltaTime : 0f;
            _lastServerPosition = position;

            if (GrabRules.ShouldReturnOwnership(Time.time - _releasedAt, speed, _config.Grab))
            {
                _releasedAt = -1f;
                RemoveOwnership();
            }
        }
    }
}
