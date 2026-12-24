using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Characters;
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

        [Header("Elde duruş (Kurulum/Eller doldurur)")]
        [Tooltip("Nasıl tutulur. Auto: ince eşya tek elle, gerisi iki elle.")]
        [SerializeField] private HoldStyle _holdStyle = HoldStyle.Auto;
        [Tooltip("Tek elde sapın, yakada boynun yeri (nesneye göre, m).")]
        [SerializeField] private Vector3 _gripPoint;
        [Tooltip("Tek elde tutulan eşyanın elden yukarı çıkan ucu (nesneye göre yön).")]
        [SerializeField] private Vector3 _tip = Vector3.up;

        /// <summary>Şu an tutulanlar (her makinede): öteki oyuncuların kolları eşyaya gider.</summary>
        private static readonly System.Collections.Generic.List<GrabbableBody> Held = new System.Collections.Generic.List<GrabbableBody>();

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
        private HoldShape? _shape;
        private RigidbodyInterpolation _interpolation;
        private Pose _step;
        private Pose? _shown;
        private CharacterView _person;
        private float _wholeMass;

        /// <summary>Tutan makinede eşya elden çıktı (bırakma: hız sıfır, fırlatma: hızıyla); gövdeye bağlı parçalar da uçsun.</summary>
        public event System.Action<Vector3> LetGo;

        public float Mass => _body != null ? _body.mass : 0f;

        /// <summary>Bağlı parçalarıyla (ragdoll'da kollar, bacaklar) birlikte kütle: fırlatma hızı buna göre.</summary>
        public float WholeMass => _wholeMass;

        /// <summary>Eşyanın bu karede çizildiği yer: eller buraya değer.</summary>
        public Pose ShownPose => _shown ?? new Pose(transform.position, transform.rotation);
        public Vector3 Position => _body != null ? _body.position : transform.position;
        public int HolderClientId => _holderClientId.Value;

        public bool IsMeleeWeapon => _isMeleeWeapon;

        /// <summary>Elde nasıl durur: biçimi ve tutma yeri (<see cref="HoldRules"/>).</summary>
        public HoldShape Shape => (_shape ??= HoldRules.Resolve(_holdStyle, LocalBounds(), _gripPoint, _tip, _config != null ? _config.Hold.OneHandSize : 0f));

        /// <summary>Bu oyuncunun tuttuğu eşya (her makinede); yoksa <c>null</c>.</summary>
        public static GrabbableBody HeldBy(int clientId)
        {
            foreach (var body in Held)
            {
                if (body != null && body.HolderClientId == clientId)
                {
                    return body;
                }
            }

            return null;
        }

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

        /// <summary>Bu makinedeki oyuncunun elinde.</summary>
        public bool IsHeldLocally => _heldLocally;

        /// <summary>Birinin elinde mi (her makinede)? Tutan makine bırakınca host'un cevabını beklemez.</summary>
        public bool IsHeld => _heldLocally || (_holderClientId.Value >= 0 && !_releasePending);

        private void Awake()
        {
            if (_body == null)
            {
                _body = GetComponent<Rigidbody>();
            }

            _interpolation = _body.interpolation;
            _colliders = GetComponentsInChildren<Collider>();
            _person = _holdStyle == HoldStyle.Collar ? GetComponentInParent<CharacterView>() : null;
            foreach (var part in GetComponentsInChildren<Rigidbody>())
            {
                _wholeMass += part.mass;
            }

            _holderClientId.OnChange += OnHolderChanged;
        }

        private void OnDestroy()
        {
            _holderClientId.OnChange -= OnHolderChanged;
            Held.Remove(this);
            RestoreAllPlayers();
        }

        /// <summary>Çarpışma kutusu, nesnenin kendi yerine ve dönüşüne göre (ölçek hesaba katılmış).</summary>
        private Bounds LocalBounds()
        {
            var inverse = Quaternion.Inverse(transform.rotation);
            var bounds = new Bounds();
            var any = false;
            foreach (var c in _colliders)
            {
                if (c == null || c.isTrigger || !c.enabled || !c.gameObject.activeInHierarchy)
                {
                    continue;
                }

                var box = c is BoxCollider cube ? new Bounds(cube.center, cube.size)
                    : c is MeshCollider mesh && mesh.sharedMesh != null ? mesh.sharedMesh.bounds
                    : new Bounds(c.transform.InverseTransformPoint(c.bounds.center), Divide(c.bounds.size, c.transform.lossyScale));
                for (var i = 0; i < 8; i++)
                {
                    var corner = box.center + Vector3.Scale(box.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    var local = inverse * (c.transform.TransformPoint(corner) - transform.position);
                    if (any)
                    {
                        bounds.Encapsulate(local);
                    }
                    else
                    {
                        bounds = new Bounds(local, Vector3.zero);
                        any = true;
                    }
                }
            }

            return bounds;
        }

        private static Vector3 Divide(Vector3 size, Vector3 scale) => new Vector3(
            size.x / Mathf.Max(0.0001f, Mathf.Abs(scale.x)), size.y / Mathf.Max(0.0001f, Mathf.Abs(scale.y)), size.z / Mathf.Max(0.0001f, Mathf.Abs(scale.z)));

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
            Held.Remove(this);
            if (next >= 0)
            {
                Held.Add(this);
            }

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
            if (_holdStyle != HoldStyle.Collar)
            {
                // Kinematik gövdeyi ağ ya da el taşır; ara değerleme onu eski fizik yerine geri çekerdi (NPC'de Ragdoll ayarlar).
                _body.interpolation = _body.isKinematic ? RigidbodyInterpolation.None : _interpolation;
            }
        }

        // ---- Tutan oyuncunun kendi makinesi ----

        /// <summary>Yerel oyuncu E'ye bastı: host cevabını beklemeden eşyayı eline alır.</summary>
        public void BeginLocalHold(GameObject holder)
        {
            IgnoreHolder(holder);
            _heldLocally = true;
            _releasePending = false;
            _step = new Pose(transform.position, transform.rotation);
            ApplyAuthority();
        }

        /// <summary>
        /// Tutulan eşyayı eldeki yerine taşır (FixedUpdate'te): önceki adımdaki yerinden süpürülür, çarptığını iter.
        /// </summary>
        public void MoveHeld(Pose target)
        {
            if (_body == null || !_heldLocally)
            {
                return;
            }

            if (_holdStyle != HoldStyle.Collar)
            {
                // Çizim için araya giren ShowHeld yerini fiziğe geçir, sonra adımın başına dön.
                Physics.SyncTransforms();
                _body.position = _step.position;
                _body.rotation = _step.rotation;
            }

            _body.MovePosition(target.position);
            _body.MoveRotation(target.rotation);
            _step = target;
        }

        /// <summary>
        /// Eşyayı bu karede çizilecek yere koyar (LateUpdate'te): kamerayla aynı anda gider, elde titremez. Yakasından
        /// tutulan kişide yalnızca görünüş kayar: ona bağlı kollar ve bacaklar fizikte serbest sallanır.
        /// </summary>
        public void ShowHeld(Pose pose)
        {
            if (!_heldLocally)
            {
                return;
            }

            if (_holdStyle != HoldStyle.Collar)
            {
                transform.SetPositionAndRotation(pose.position, pose.rotation);
                return;
            }

            ShowPerson(pose);
        }

        private void ShowPerson(Pose? pose)
        {
            _shown = pose;
            if (_person != null)
            {
                _person.ShowPelvisAt(pose);
            }
        }

        /// <summary>Eşyayı bırakır; sahibi bu makineyse verilen hızla serbest kalır.</summary>
        public void EndLocalHold(Vector3 velocity)
        {
            _heldLocally = false;
            _releasePending = _holderClientId.Value >= 0;
            ShowPerson(null);
            BeginHolderRestore();
            ApplyAuthority();

            if (_body != null && !_body.isKinematic)
            {
                Physics.SyncTransforms();
                _body.linearVelocity = velocity;
                _body.angularVelocity = Vector3.zero;
                LetGo?.Invoke(velocity);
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

        /// <summary>
        /// Host: serbest duran eşyayı vuruş ya da itmeyle savurur (docs/13). Elde tutulan eşya savrulmaz.
        /// Savuran, eşyanın kırdıklarından sorumlu sayılır.
        /// </summary>
        [Server]
        public void ServerPush(Vector3 velocity, PlayerId? by)
        {
            if (_body == null || IsHeld || !_physicsEnabled)
            {
                return;
            }

            if (Owner.IsValid)
            {
                ServerReclaim();
            }

            if (by.HasValue)
            {
                _lastHolder.Record(by.Value, Time.time);
            }

            if (!_body.isKinematic)
            {
                _body.WakeUp();
                _body.linearVelocity += velocity;
            }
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

#if UNITY_EDITOR
        /// <summary>Kurulum scripti bağlar (Kurulum/Eller).</summary>
        public void EditorSetHold(HoldStyle style, Vector3 gripPoint, Vector3 tip)
        {
            _holdStyle = style;
            _gripPoint = gripPoint;
            _tip = tip;
        }
#endif
    }
}
