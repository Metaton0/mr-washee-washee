using System.Collections.Generic;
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

        // Teknik ayar: ekrandaki süre biraz erken biter ki son anda basan, ağ gecikmesi yüzünden kaçırmasın.
        private const float NetworkMarginSeconds = 0.2f;

        private readonly List<int> _activeSigns = new List<int>();
        private readonly Dictionary<int, CheatSuspect> _suspects = new Dictionary<int, CheatSuspect>();
        private readonly List<System.IDisposable> _subscriptions = new List<System.IDisposable>();
        private CasinoTables _boundTables;
        private float _sightTimer;
        private float _syncTimer;
        private float _lastRefresh = float.NegativeInfinity;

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
            _subscriptions.Add(bus.Subscribe<CheaterMarkChanged>(OnMark));
        }

        /// <summary>Host: müşterideki suçlama noktasından gelen istek.</summary>
        public CheatAccusationResult Accuse(PlayerId accuser, int customerId) =>
            Cheating != null ? Cheating.Accuse(accuser, customerId) : CheatAccusationResult.NotAllowed;

        /// <summary>Host: oyuncu işareti gördü ya da kişi kameradan işaretli; E yakalamadır.</summary>
        public bool CanCatch(PlayerId player, int customerId) =>
            Cheating != null && (Cheating.CanCatch(player, customerId) || Cheating.IsMarked(customerId));

        /// <summary>
        /// Host: bir CCTV kamerası (konum + bakış yönü) işareti açık hilecileri görüyor mu (#23, docs/11). Görülenler
        /// "kameradan görüldü" kaydı alır.
        /// </summary>
        public void ScanCamera(Vector3 position, Vector3 forward, float range, float halfAngleDegrees)
        {
            if (!IsHost || Cheating == null)
            {
                return;
            }

            Cheating.GetActiveSigns(_activeSigns);
            foreach (var customerId in _activeSigns)
            {
                if (!TryGetSuspect(customerId, out var suspect))
                {
                    continue;
                }

                var target = suspect.transform.position + Vector3.up * _config.SightTargetHeight;
                if (CheatSight.CanSee(position, forward, target, range, halfAngleDegrees))
                {
                    Cheating.RecordCameraSighting(customerId);
                }
            }
        }

        /// <summary>Host: CCTV monitöründen işaretleme isteği (<see cref="TableCheating.TryMark"/>).</summary>
        public bool Mark(int customerId, float sightWindowSeconds, float markSeconds) =>
            IsHost && Cheating != null && Cheating.TryMark(customerId, sightWindowSeconds, markSeconds);

        private void Update()
        {
            if (!IsHost || Cheating == null)
            {
                return;
            }

            Cheating.Tick(Time.deltaTime);
            SyncSuspects();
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
                        if (Cheating.ReportSighting(avatar.Id, customerId))
                        {
                            suspect.OfferCatch(avatar.Owner, Cheating.CatchSecondsFor(avatar.Id) - NetworkMarginSeconds);
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Müşterideki suçlama noktasını masanın gerçek haliyle eşitler. Koltuk, müşteri daha yoldayken ayrılır ve gövdesi yeni
        /// doğmuş olabilir; tek seferlik bildirim kaçınca o müşteri hiç suçlanamıyordu (oyun testi).
        /// </summary>
        private void SyncSuspects()
        {
            _syncTimer += Time.deltaTime;
            if (_syncTimer < RefreshCooldownSeconds)
            {
                return;
            }

            _syncTimer = 0f;
            Cheating.GetActiveSigns(_activeSigns);
            foreach (var agent in FindObjectsByType<CustomerAgent>(FindObjectsSortMode.None))
            {
                if (!agent.TryGetComponent<CheatSuspect>(out var suspect))
                {
                    continue;
                }

                var id = agent.CustomerId;
                suspect.Bind(this);
                _suspects[id] = suspect;
                var seated = agent.IsSeated && _boundTables.TryGetTable(id, out _);
                suspect.SetSeated(seated);
                var active = seated && _activeSigns.Contains(id);
                if (suspect.IsSignActive != active)
                {
                    suspect.SetSign(active, active ? Cheating.MethodOf(id) : null);
                }
            }
        }

        private void OnSeated(int customerId, string typeId, int table)
        {
            // Gövdesi sandalyeye oturunca SyncSuspects açar; o ana kadar E konuşma / yönlendirmedir.
            TryGetSuspect(customerId, out _);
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

        private void OnMark(CheaterMarkChanged e)
        {
            if (TryGetSuspect(e.CustomerId, out var suspect))
            {
                suspect.SetMarked(e.Marked);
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
