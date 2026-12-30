using System;
using System.Collections.Generic;
using FishNet.Connection;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Props
{
    /// <summary>
    /// Kırılabilir eşya ([docs/13](../../../../../docs/13-kavga-fizik.md#kırılabilir-eşyalar)). Kırılmaya host karar verir
    /// (<see cref="PropDamage"/>); kırılınca sağlam model ve çarpıştırıcılar kapanır, her makine kendi enkazını açar.
    /// </summary>
    /// <remarks>
    /// Öneri (ağ): Çarpmayı fiziği gerçekten simüle eden makine görür. Fırlatılan eşya fırlatanın makinesinde simüle
    /// edildiği için (Player, <c>GrabbableBody</c>) o istemci çarpma hızını host'a bildirir; host sınırlayıp sayar.
    /// Sekme/çift bildirim <see cref="PropDamageRules.HitCooldownSeconds"/> ile ayıklanır.
    /// </remarks>
    public sealed class BreakableProp : NetworkBehaviour, IHittable
    {
        /// <summary>Host'un kendi gördüğü çarpışma: bildiren istemci yok.</summary>
        private const int NoReporter = -1;

        private static readonly List<BreakableProp> Instances = new List<BreakableProp>();
        private static ImpactReportBudget _reportBudget;

        [SerializeField] private BreakablePropDefinition _definition;
        [SerializeField] private PropsConfig _config;
        [Tooltip("Sağlam görünüm ve çarpıştırıcıları taşıyan alt nesne. Kırılınca kapanır.")]
        [SerializeField] private GameObject _intact;
        [Tooltip("Önceden parçalanmış kopya (ağ nesnesi değil; parçalarında Rigidbody olur).")]
        [SerializeField] private GameObject _fracturedPrefab;

        [Tooltip("Görünüşü değişen eşyada (Venue seviyeleri: köhne/düzgün/Cozy masa) o an görünen modelin kırık kopyası. " +
                 "İlk görünen (renderer'ı açık) seçilir; hiçbiri görünmüyorsa Fractured Prefab.")]
        [SerializeField] private List<DebrisVariant> _variants = new List<DebrisVariant>();

        /// <summary>Bir görünüşün kırık kopyası: <see cref="Model"/> görünürken enkaz onun yerinde ve şeklinde açılır.</summary>
        [Serializable]
        public sealed class DebrisVariant
        {
            [Tooltip("Intact altındaki görünüş modeli (FBX örneğinin kökü). Enkaz bu çerçeveye konur.")]
            public Transform Model;

            [Tooltip("Bu modelden kesilmiş parçalar (ağ nesnesi değil; parçalarında Rigidbody).")]
            public GameObject Fractured;
        }

        private readonly SyncVar<bool> _broken = new SyncVar<bool>();
        private PropDamage _damage;
        private NetworkObject _networkObject;
        private Rigidbody _body;
        private RigidbodyConstraints _constraints;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private bool _hasBreaker;
        private PlayerId _breaker;

        /// <summary>Host: bir eşya kırıldı (eşya, çarpma yönü). <c>PropsController</c> olay yoluna taşır.</summary>
        public static event Action<BreakableProp, Vector3> BrokenOnServer;

        /// <summary>Sahnedeki kırılabilir eşyalar.</summary>
        public static IReadOnlyList<BreakableProp> All => Instances;

        public BreakablePropDefinition Definition => _definition;

        public bool IsBroken => _broken.Value;

        /// <summary>Host: son kırılmada kıran oyuncu (docs/27); NPC tek başına kırdıysa ya da bilinmiyorsa false.</summary>
        public bool TryGetBreaker(out PlayerId player)
        {
            player = _breaker;
            return _hasBreaker;
        }

        public IReadOnlyList<DebrisVariant> Variants => _variants;

        /// <summary>
        /// Enkazın kopyası ve yeri: görünen ilk görünüşün kırık kopyası, yoksa genel kopya. Kırılma sağlam modeli kapatmadan
        /// önce seçilir (renderer'ın kendi açık/kapalı durumuna bakılır, nesnenin etkinliğine değil).
        /// </summary>
        public void ChooseDebris(out GameObject fractured, out Transform pose)
        {
            foreach (var variant in _variants)
            {
                if (variant == null || variant.Model == null || variant.Fractured == null)
                {
                    continue;
                }

                var shown = false;
                foreach (var r in variant.Model.GetComponentsInChildren<Renderer>(true))
                {
                    // TierOnly gizlerken forceRenderingOff yazar; FishNet gizlinin enabled'ını geri açabilir.
                    shown |= r.enabled && !r.forceRenderingOff;
                }

                if (shown)
                {
                    fractured = variant.Fractured;
                    pose = variant.Model;
                    return;
                }
            }

            fractured = _fracturedPrefab;
            pose = _intact != null ? _intact.transform : transform;
        }

        private PropDamage Damage => _damage ??= new PropDamage(_definition.CreateRules());

        private void Awake()
        {
            _body = GetComponent<Rigidbody>();
            _networkObject = GetComponent<NetworkObject>();
            _broken.OnChange += OnBrokenChanged;
        }

        private void OnEnable() => Instances.Add(this);

        private void OnDisable() => Instances.Remove(this);

        private void OnDestroy() => _broken.OnChange -= OnBrokenChanged;

        public override void OnStartServer()
        {
            base.OnStartServer();
            _startPosition = transform.position;
            _startRotation = transform.rotation;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ApplyBroken(_broken.Value);
        }

        /// <summary>Host: eşyayı tamir eder ve ilk yerine koyar (yeni gün).</summary>
        public void Repair()
        {
            if (!IsServerInitialized)
            {
                return;
            }

            Damage.Repair();

            // Eşya bir istemcide simüle ediliyorsa (fırlatılmış/tutuluyor) onun konum güncellemesi tamiri ezmesin.
            if (_networkObject != null && _networkObject.Owner.IsValid)
            {
                _networkObject.RemoveOwnership();
            }
            if (_body != null && !_body.isKinematic)
            {
                _body.linearVelocity = Vector3.zero;
                _body.angularVelocity = Vector3.zero;
            }

            transform.SetPositionAndRotation(_startPosition, _startRotation);
            _broken.Value = false;
            ApplyBroken(false);
        }

        private void OnCollisionEnter(Collision collision)
        {
            // NetworkBehaviour.IsSpawned ağ başlamadan NRE verir; NetworkObject'e sorulur.
            if (_definition == null || _networkObject == null || !_networkObject.IsSpawned || _broken.Value)
            {
                return;
            }

            // Enkaz kozmetik (docs/13): parçalar eşya kırmaz, zincirleme kırılma olmaz.
            if (collision.collider.GetComponentInParent<DebrisPiece>() != null)
            {
                return;
            }

            var speed = collision.relativeVelocity.magnitude;
            var direction = collision.relativeVelocity.sqrMagnitude > 0.0001f ? -collision.relativeVelocity.normalized : Vector3.up;

            if (IsServerInitialized)
            {
                Impact(speed, direction, collision.rigidbody != null ? collision.rigidbody.gameObject : null, NoReporter);
            }
            else if (SimulatedHere(_body))
            {
                ReportImpact(_networkObject, speed, direction);
            }
            else if (SimulatedHere(collision.rigidbody))
            {
                var impactor = collision.rigidbody.GetComponentInParent<NetworkObject>();
                if (impactor != null)
                {
                    ReportImpact(impactor, speed, direction);
                }
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void ReportImpact(NetworkObject impactor, float speed, Vector3 direction, NetworkConnection sender = null)
        {
            // Bildiren yalnızca kendi simüle ettiği cismi (fırlattığı eşya ya da bu eşyanın kendisi) bildirebilir;
            // cisim host'un gördüğü konumda eşyaya yakın olmalı. Bağlantı başına bildirim bütçesi var (ImpactReportBudget).
            // Kalan risk: host temasın gerçekten olduğunu doğrulamaz (fizik istemcide); bkz. README.
            var ownsImpactor = impactor != null && impactor.IsSpawned && sender != null && impactor.Owner == sender;
            var distance = impactor != null ? Vector3.Distance(impactor.transform.position, transform.position) : -1f;
            if (!ImpactReportRules.IsAcceptable(_config != null, ownsImpactor, distance, _config != null ? _config.MaxReportDistance : 0f))
            {
                return;
            }

            _reportBudget ??= new ImpactReportBudget(_config.MaxReportsPerWindow, _config.ReportWindowSeconds);
            if (!_reportBudget.TryConsume(sender.ClientId, Time.time))
            {
                return;
            }

            // Bildiren çarpan cismin sahibidir: tutan/fırlatan bilinmiyorsa kırılma bildirene yazılır.
            Impact(ImpactReportRules.ClampSpeed(speed, _config.MaxReportedImpactSpeed), direction, impactor.gameObject, sender.ClientId);
        }

        /// <summary>
        /// Kırılmanın sorumlusu (docs/27): çarpan cismin, yoksa eşyanın kendisinin son tutan/fırlatan/vuran oyuncusu;
        /// ikisi de yoksa çarpmayı bildiren istemci. Oyuncu kimliği sahne taranarak bulunur
        /// (<see cref="SessionDirectoryLookup.FindDirectory"/>); bu yüzden yalnızca eşya kırılınca çağrılır.
        /// </summary>
        private PlayerId? Responsible(GameObject impactor, int reporterClientId)
        {
            var window = _config != null ? _config.AttributionWindowSeconds : 0f;
            if (impactor != null && impactor != gameObject)
            {
                var other = impactor.GetComponentInParent<IPlayerAttributable>();
                if (other != null && other.TryGetResponsiblePlayer(Time.time, window, out var by))
                {
                    return by;
                }
            }

            var self = GetComponentInParent<IPlayerAttributable>();
            if (self != null && self.TryGetResponsiblePlayer(Time.time, window, out var mine))
            {
                return mine;
            }

            return reporterClientId == NoReporter
                ? (PlayerId?)null
                : SessionDirectoryLookup.Resolve(SessionDirectoryLookup.FindDirectory(), reporterClientId);
        }

        /// <inheritdoc />
        public bool CanBeHit => _definition != null && !_broken.Value;

        /// <inheritdoc />
        public void ServerHit(float speed, Vector3 direction, PlayerId? by)
        {
            if (IsServerInitialized && CanBeHit && Damage.RegisterImpact(speed, Time.time))
            {
                Break(direction, by);
            }
        }

        private void Impact(float speed, Vector3 direction, GameObject impactor, int reporterClientId)
        {
            if (!_broken.Value && Damage.RegisterImpact(speed, Time.time))
            {
                Break(direction, Responsible(impactor, reporterClientId));
            }
        }

        private void Break(Vector3 direction, PlayerId? by)
        {
            _hasBreaker = by.HasValue;
            _breaker = by ?? default;
            _broken.Value = true;
            ApplyBroken(true);
            Shatter(direction);
            BrokenOnServer?.Invoke(this, direction);
        }

        [ObserversRpc]
        private void Shatter(Vector3 direction)
        {
            ChooseDebris(out var fractured, out var pose);
            DebrisField.Spawn(fractured, pose, direction, _config);
        }

        private void OnBrokenChanged(bool previous, bool next, bool asServer) => ApplyBroken(next);

        private void ApplyBroken(bool broken)
        {
            if (_intact != null)
            {
                _intact.SetActive(!broken);
            }

            if (_body == null)
            {
                return;
            }

            // Çarpıştırıcısı kapanan gövde düşmesin; tamirde eski hali.
            if (broken)
            {
                if (_body.constraints != RigidbodyConstraints.FreezeAll)
                {
                    _constraints = _body.constraints;
                }

                _body.constraints = RigidbodyConstraints.FreezeAll;
            }
            else if (_body.constraints == RigidbodyConstraints.FreezeAll)
            {
                _body.constraints = _constraints;
            }
        }

        private static bool SimulatedHere(Rigidbody body) => body != null && !body.isKinematic;
    }
}
