using System.Collections.Generic;
using FishNet;
using MrWashee.Customers;
using MrWashee.Economy;
using MrWashee.Player;
using MrWashee.Roles;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Tables
{
    /// <summary>
    /// Hilecileri oturuma bağlar (host): <see cref="TableCheating"/>'i kurar, zamanı ilerletir ve görüş taraması yapar
    /// (her oyuncunun gözü, işareti açık hileciyi <see cref="CheatSight"/> ile görüyor mu). Müşterideki
    /// <see cref="CheatSuspect"/>'e oturma ve işaret durumunu bildirir (istemciler oradan görür).
    /// <see cref="TablesController.Bind"/>'dan sonra <see cref="Bind"/> çağrılır.
    /// </summary>
    public sealed class CheatingController : MonoBehaviour
    {
        [SerializeField] private CheatingConfig _config;
        [SerializeField] private EconomyConfig _economy;
        [SerializeField] private TablesController _tables;

        [Tooltip("Oyuncu sayısına göre hileci sıklığı (Roles/Data/PlayerScalingConfig). Boşsa ×1.")]
        [SerializeField] private PlayerScalingConfig _playerScaling;

        // Teknik ayar (oyun sayısı değil): müşteri listesini en sık ne kadar tazeler.
        private const float RefreshCooldownSeconds = 0.5f;

        private readonly List<int> _activeSigns = new List<int>();
        private readonly Dictionary<int, CheatSuspect> _suspects = new Dictionary<int, CheatSuspect>();
        private readonly List<System.IDisposable> _subscriptions = new List<System.IDisposable>();
        private CasinoTables _boundTables;
        private float _sightTimer;
        private float _lastRefresh = float.NegativeInfinity;
        private float _autoBindTimer;

        public TableCheating Cheating { get; private set; }

        public IRoleService Roles { get; private set; }

        public bool IsHost { get; private set; }

        /// <summary>Oturum başlarken. Yalnızca host'ta mantık kurulur; istemci <see cref="CheatSuspect"/>'teki SyncVar'ları görür.</summary>
        public void Bind(EventBus bus, Treasury treasury, bool isHost, RunSeed seed, IRoleService roles)
        {
            Unbind();
            IsHost = isHost;
            Roles = roles;
            if (!isHost)
            {
                return;
            }

            _boundTables = _tables.Tables;
            Cheating = _config.CreateCheating(_economy, bus, _boundTables, treasury, roles, seed);
            _boundTables.CustomerSeated += OnSeated;
            _boundTables.CustomerUnseated += OnUnseated;
            _subscriptions.Add(bus.Subscribe<DayStarted>(_ => Cheating.IncidentFrequency = Frequency()));
            _subscriptions.Add(bus.Subscribe<CheaterSignChanged>(OnSign));
        }

        /// <summary>Host: müşterideki suçlama noktasından gelen istek.</summary>
        public CheatAccusationResult Accuse(PlayerId accuser, int customerId) =>
            Cheating != null ? Cheating.Accuse(accuser, customerId) : CheatAccusationResult.NotAllowed;

        private void Update()
        {
            if (Cheating == null && !IsHost)
            {
                TryAutoBind();
            }

            if (!IsHost || Cheating == null)
            {
                return;
            }

            Cheating.Tick(Time.deltaTime);
            _sightTimer += Time.deltaTime;
            if (_sightTimer >= _config.SightCheckSeconds)
            {
                _sightTimer = 0f;
                ScanSight();
            }
        }

        private void ScanSight()
        {
            Cheating.GetActiveSigns(_activeSigns);
            if (_activeSigns.Count == 0)
            {
                return;
            }

            var rules = Cheating.Rules;
            var players = FindObjectsByType<PlayerAvatar>(FindObjectsSortMode.None);
            foreach (var customerId in _activeSigns)
            {
                if (!TryGetSuspect(customerId, out var suspect))
                {
                    continue;
                }

                var target = suspect.transform.position + Vector3.up * _config.SightTargetHeight;
                foreach (var avatar in players)
                {
                    if (!avatar.TryGetComponent<PlayerMovement>(out var movement))
                    {
                        continue;
                    }

                    if (CheatSight.CanSee(movement.EyePosition, movement.LookDirection, target, rules.SightRange, rules.SightHalfAngle))
                    {
                        Cheating.ReportSighting(avatar.Id, customerId);
                    }
                }
            }
        }

        private void OnSeated(int customerId, string typeId, int table)
        {
            if (TryGetSuspect(customerId, out var suspect))
            {
                suspect.SetSeated(true);
            }
        }

        private void OnUnseated(int customerId, int table)
        {
            if (TryGetSuspect(customerId, out var suspect))
            {
                suspect.SetSeated(false);
                suspect.SetSign(false, null);
            }

            _suspects.Remove(customerId);
        }

        private void OnSign(CheaterSignChanged e)
        {
            if (TryGetSuspect(e.CustomerId, out var suspect))
            {
                suspect.SetSign(e.Active, e.MethodId);
            }
        }

        private bool TryGetSuspect(int customerId, out CheatSuspect suspect)
        {
            if (_suspects.TryGetValue(customerId, out suspect) && suspect != null)
            {
                return true;
            }

            // Müşteri yeni doğduysa ya da yok olduysa listeyi tazele; prefab'da CheatSuspect yoksa her karede aramasın.
            if (Time.unscaledTime - _lastRefresh < RefreshCooldownSeconds)
            {
                return false;
            }

            _lastRefresh = Time.unscaledTime;
            _suspects.Clear();
            foreach (var agent in FindObjectsByType<CustomerAgent>(FindObjectsSortMode.None))
            {
                if (agent.TryGetComponent<CheatSuspect>(out var candidate))
                {
                    candidate.Bind(this);
                    _suspects[agent.CustomerId] = candidate;
                }
            }

            return _suspects.TryGetValue(customerId, out suspect) && suspect != null;
        }

        /// <summary>
        /// Oturum bağlayıcısı <see cref="Bind"/> çağırmadıysa (henüz yok; "Mekanı gez") host kendisi bağlanır:
        /// olay yolu <c>CustomerDirector.Bus</c>, kasa <c>_economy</c> ile; masalar da bağlı değilse önce onlar.
        /// </summary>
        private void TryAutoBind()
        {
            _autoBindTimer -= Time.unscaledDeltaTime;
            if (_autoBindTimer > 0f || _economy == null || _config == null || _tables == null)
            {
                return;
            }

            _autoBindTimer = 1f;
            var manager = InstanceFinder.NetworkManager;
            var customers = FindFirstObjectByType<CustomerDirector>();
            if (manager == null || !manager.IsServerStarted || customers == null || customers.Bus == null)
            {
                return;
            }

            var bus = customers.Bus;
            var treasury = _economy.CreateTreasury(bus, true);
            if (_tables.Tables == null)
            {
                _tables.Bind(bus, treasury, true);
            }

            IRoleService roles = null;
            foreach (var behaviour in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))
            {
                if (behaviour is IRoleService found)
                {
                    roles = found;
                    break;
                }
            }

            Bind(bus, treasury, true, RunSeed.CreateNew(), roles);
        }

        private float Frequency()
        {
            if (_playerScaling == null)
            {
                return 1f;
            }

            var directory = SessionDirectoryLookup.FindDirectory();
            var count = directory != null && directory.PlayerCount > 0 ? directory.PlayerCount : 1;
            return _playerScaling.For(count).IncidentFrequency;
        }

        private void Unbind()
        {
            if (_boundTables != null)
            {
                _boundTables.CustomerSeated -= OnSeated;
                _boundTables.CustomerUnseated -= OnUnseated;
                _boundTables = null;
            }

            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
            _suspects.Clear();
            Cheating?.Dispose();
            Cheating = null;
        }

        private void OnDestroy() => Unbind();
    }
}
