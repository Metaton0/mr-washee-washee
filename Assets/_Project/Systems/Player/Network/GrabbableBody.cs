using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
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
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class GrabbableBody : NetworkBehaviour
    {
        [SerializeField] private Rigidbody _body;
        [Tooltip("Sahipliğin host'a dönüş süreleri buradan okunur.")]
        [SerializeField] private PlayerConfig _config;

        /// <summary>Tutan oyuncunun bağlantı numarası; -1 = kimse tutmuyor. Yalnızca host değiştirir.</summary>
        private readonly SyncVar<int> _holderClientId = new SyncVar<int>(-1);

        private bool _heldLocally;
        private bool _releasePending;
        private float _releasedAt = -1f;
        private Vector3 _lastServerPosition;

        public float Mass => _body != null ? _body.mass : 0f;
        public Vector3 Position => _body != null ? _body.position : transform.position;
        public int HolderClientId => _holderClientId.Value;

        /// <summary>Başka biri (verilen bağlantı dışında) tutuyor mu?</summary>
        public bool IsHeldByOther(int clientId) => _holderClientId.Value >= 0 && _holderClientId.Value != clientId;

        private bool IsHeld => _heldLocally || (_holderClientId.Value >= 0 && !_releasePending);

        private void Awake()
        {
            if (_body == null)
            {
                _body = GetComponent<Rigidbody>();
            }

            _holderClientId.OnChange += OnHolderChanged;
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

            _body.isKinematic = !IsController || IsHeld;
        }

        // ---- Tutan oyuncunun kendi makinesi ----

        /// <summary>Yerel oyuncu E'ye bastı: host cevabını beklemeden eşyayı eline alır.</summary>
        public void BeginLocalHold()
        {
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

        private void Update()
        {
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
