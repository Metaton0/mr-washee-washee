using System;
using System.Collections.Generic;
using FishNet.Object;
using MrWashee.Alarm;
using MrWashee.Bar;
using MrWashee.Baskets;
using MrWashee.Customers;
using MrWashee.DayCycle;
using MrWashee.Economy;
using MrWashee.Entry;
using MrWashee.Feedback;
using MrWashee.Gang;
using MrWashee.Laundering;
using MrWashee.Machines;
using MrWashee.Networking;
using MrWashee.OldMan;
using MrWashee.Props;
using MrWashee.Roles;
using MrWashee.Save;
using MrWashee.Shared;
using MrWashee.Suspicion;
using MrWashee.Tables;
using MrWashee.UI;
using MrWashee.Orders;
using MrWashee.Upgrades;
using UnityEngine;

namespace MrWashee.Session
{
    /// <summary>
    /// Oturumun tek bağlama noktası (composition root): <c>Venue</c> sahnesinde bir sahne ağ nesnesi.
    /// Host'ta tek olay yolu, tek kasa, tek şüphe ölçeri, gün döngüsü ve tohumu kurar (<see cref="SessionGraph"/>),
    /// sahnedeki sistemlere <c>Bind</c> eder, kaydı bağlar ve kasa/şüphe/gün anlık görüntülerini istemcilere yollar.
    /// İstemcide aynı parçaları yetkisiz kurar, gelen görüntüleri uygular. Lobiden gelinse de ("Oyunu başlat"),
    /// <c>Venue</c> tek başına açılsa da ("Mekanı gez", editörde Play) aynı yol çalışır.
    /// </summary>
    public sealed class VenueSession : NetworkBehaviour
    {
        [SerializeField] private SessionConfig _config;

        [Tooltip("Host'un kendi oyuncu kimliği bu süre içinde bulunamazsa oturum yine kurulur (ayrılmış sunucu yok, emniyet).")]
        [SerializeField, Min(0.5f)] private float _hostIdTimeoutSeconds = 3f;

        private readonly List<ISaveable> _saveables = new List<ISaveable>();
        private SaveRuntime _save;
        private AutoSaver _saver;
        private SaveBlobTransfer _transfer;
        private IDisposable _confirmed;
        private readonly List<IDisposable> _police = new List<IDisposable>();
        private bool _raidPending;
        private float _waitHostId;
        private bool _pendingHostBuild;
        private DayAwardsTracker _awards;
        private string[] _notes = Array.Empty<string>();

        /// <summary>Açık oturum (sahnede tek). Gün düğmesi ve testler buradan ulaşır.</summary>
        public static VenueSession Current { get; private set; }

        public SessionGraph Graph { get; private set; }

        /// <summary>Oturum kuruldu (host'ta yetkili, istemcide yetkisiz).</summary>
        public event Action<SessionGraph> Built;

        public override void OnStartServer()
        {
            base.OnStartServer();
            Current = this;
            _pendingHostBuild = true;
            _waitHostId = _hostIdTimeoutSeconds;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            Current = this;
            if (!IsServerInitialized)
            {
                Build(false, default);
            }
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            Teardown();
        }

        public override void OnStopClient()
        {
            base.OnStopClient();
            if (!IsServerInitialized)
            {
                Teardown();
            }
        }

        private void OnDestroy() => Teardown();

        private void Update()
        {
            if (_pendingHostBuild)
            {
                TryBuildHost();
                return;
            }

            if (Graph != null && Graph.IsHost)
            {
                if (_raidPending)
                {
                    // Baskın gün başında olur; müşteri akışı aynı olayda başladığı için bir sonraki karede durdurulur.
                    _raidPending = false;
                    foreach (var director in FindObjectsByType<CustomerDirector>(FindObjectsSortMode.None))
                    {
                        director.EndDay();
                    }
                }

                Graph.Tick(Time.deltaTime);
            }
        }

        /// <summary>Host: gün düğmesi. Gün kapalıysa sıradaki günü açar, sürüyorsa "Günü bitir" ister.</summary>
        public void Press(PlayerId actor)
        {
            if (Graph == null || !Graph.IsHost)
            {
                return;
            }

            if (Graph.DayRunning)
            {
                Graph.RequestEndDay(actor);
            }
            else
            {
                Graph.StartNextDay();
            }
        }

        private void TryBuildHost()
        {
            // Host'un kendi oyuncu kimliği (Günü bitir'i onaysız yapabilen kişi) yerel istemci bağlanınca bilinir.
            var connection = ClientManager != null ? ClientManager.Connection : null;
            var hasLocalClient = connection != null && connection.IsActive;
            _waitHostId -= Time.unscaledDeltaTime;
            if (!hasLocalClient && _waitHostId > 0f)
            {
                return;
            }

            _pendingHostBuild = false;
            var host = hasLocalClient
                ? SessionDirectoryLookup.Resolve(SessionDirectoryLookup.FindDirectory(), connection.ClientId)
                : default;
            Build(true, host);
        }

        private void Build(bool isHost, PlayerId hostPlayer)
        {
            if (Graph != null || _config == null)
            {
                if (_config == null)
                {
                    Debug.LogError("[VenueSession] SessionConfig atanmamış.", this);
                }

                return;
            }

            var lobby = FindFirstObjectByType<LobbyController>();
            var bus = lobby != null ? lobby.Bus : new EventBus();
            _save = SaveRuntimeHost.Current;
            var selection = _save?.Selected;
            var seed = selection != null ? new RunSeed(selection.Run.Seed) : RunSeed.CreateNew();
            var plans = _config.CreatePlanBook();

            Graph = isHost
                ? SessionGraph.CreateHost(bus, seed, _config.Economy, _config.Suspicion, plans, hostPlayer,
                    selection != null ? selection.LastCompletedDay : 0,
                    () => Scaling().ExtortionBase, () => Scaling().IncidentFrequency, _config.CreateRandomEvents())
                : SessionGraph.CreateClient(bus, seed, _config.Economy, _config.Suspicion, plans);

            if (isHost)
            {
                Graph.Treasury.SnapshotReady += SendTreasury;
                Graph.Suspicion.SnapshotReady += SendSuspicion;
                Graph.Days.SnapshotReady += SendDay;
                _confirmed = bus.Subscribe<DayReportConfirmed>(_ => SendDay(Graph.Days.CreateSnapshot()));
                _police.Add(bus.Subscribe<CopVisitsPlanned>(PlanCops));
                _police.Add(bus.Subscribe<PoliceBribeDue>(e => SendBribeDue(e.DayNumber, e.Amount)));
                _police.Add(bus.Subscribe<VenueRaided>(OnRaided));
            }

            var roles = FindRoles();
            BindSystems(Graph, roles);
            BindSave(Graph, lobby, selection != null);

            if (isHost)
            {
                // Geç katılan istemci ve devamda yüklenen durum için ilk görüntüler.
                SendTreasury(Graph.Treasury.CreateSnapshot());
                SendSuspicion(Graph.Suspicion.CreateSnapshot());
                SendDay(Graph.Days.CreateSnapshot());
                SendNotes();
            }

            Debug.Log($"[VenueSession] Oturum kuruldu ({(isHost ? "host" : "istemci")}, tohum {seed}, son biten gün {Graph.Days.DayNumber}).", this);
            Built?.Invoke(Graph);
        }

        private void BindSystems(SessionGraph graph, IRoleService roles)
        {
            var bus = graph.Bus;
            var treasury = graph.Treasury;
            var isHost = graph.IsHost;
            var seed = graph.Seed;

            if (isHost)
            {
                foreach (var director in FindObjectsByType<CustomerDirector>(FindObjectsSortMode.None))
                {
                    director.Bind(bus, seed);
                }

                foreach (var entry in FindObjectsByType<EntryController>(FindObjectsSortMode.None))
                {
                    entry.Bind(seed, roles);
                }
            }

            GangController storyGang = null;
            foreach (var gang in FindObjectsByType<GangController>(FindObjectsSortMode.None))
            {
                gang.Bind(bus, treasury, roles, isHost);
                storyGang = gang;
                Register(gang.Saveable);
            }

            // Çete gün biterken de sonuçlanabilir. Gazete bu sonucu bekler.
            if (isHost && _config.Awards != null)
            {
                // Gün sonu gazetesi (docs/27): host sayar ve hesaplar, sonucu istemcilere yollar.
                _awards = new DayAwardsTracker(bus, _config.Awards.CreateSettings(), Roster);
                _police.Add(bus.Subscribe<DayAwardsReady>(SendAwards));
                _police.Add(bus.Subscribe<DayAwardsDismissed>(e => SendAwardsDismissed(e.DayNumber)));
            }

            foreach (var tables in FindObjectsByType<TablesController>(FindObjectsSortMode.None))
            {
                tables.Bind(bus, treasury, isHost);
                if (isHost && tables.Tables != null)
                {
                    // Masanın başında duran oyuncu, yalnız müşteriye eşlik eder (oyun testi).
                    var casino = tables.Tables;
                    foreach (var director in FindObjectsByType<CustomerDirector>(FindObjectsSortMode.None))
                    {
                        director.UseTables(table => table < casino.MaxTables && casino.IsAttended(table));
                    }
                }
            }

            foreach (var cheating in FindObjectsByType<CheatingController>(FindObjectsSortMode.None))
            {
                cheating.Bind(bus, treasury, isHost, seed, roles);
            }

            // Geliştirmeler masalardan sonra: 3. masa geliştirmesi (alımda ve kayıttan devamda) masa açar.
            var casinoTables = FindFirstObjectByType<TablesController>();
            foreach (var upgrades in FindObjectsByType<UpgradesController>(FindObjectsSortMode.None))
            {
                upgrades.Bind(bus, treasury, isHost, casinoTables != null ? casinoTables.Tables : null);
                upgrades.UseRoles(roles);
                Register(upgrades.Saveable);
                if (isHost)
                {
                    // Yerleştirilmiş dekor yeni müşterilerin baz mutluluğunu artırır (docs/10).
                    foreach (var director in FindObjectsByType<CustomerDirector>(FindObjectsSortMode.None))
                    {
                        director.UseMoodBonus(upgrades);
                    }
                }
            }

            foreach (var machines in FindObjectsByType<MachinesController>(FindObjectsSortMode.None))
            {
                machines.Bind(bus, treasury, isHost, seed, roles);
                if (isHost)
                {
                    // Müşteriler bozuk ya da tamirdeki makineye gönderilmez; yıkama yönlendirilen makinede başlar.
                    foreach (var director in FindObjectsByType<CustomerDirector>(FindObjectsSortMode.None))
                    {
                        director.UseMachines(machines.Machines);
                    }

                    // Yeni makine geliştirmesi (alımda ve kayıttan devamda) makine ekler; kayıt BindSave'de yüklenir.
                    foreach (var upgrades in FindObjectsByType<UpgradesController>(FindObjectsSortMode.None))
                    {
                        upgrades.UseMachines(machines.Machines);
                    }

                    // Çete kavgasında makine devirir (docs/11); devrilen makine bozulur, çamaşırhaneci tamir eder.
                    foreach (var gang in FindObjectsByType<GangController>(FindObjectsSortMode.None))
                    {
                        gang.UseMachines(machines.Machines);
                    }
                }
            }

            foreach (var barService in FindObjectsByType<BarController>(FindObjectsSortMode.None))
            {
                barService.Bind(bus, treasury, isHost, roles, seed);
            }

            // Gün içi online sipariş (#142, docs/26 §4): tezgah bilgisayarı, kurye, paket, hırsız.
            foreach (var orders in FindObjectsByType<OrdersController>(FindObjectsSortMode.None))
            {
                orders.Bind(bus, treasury, isHost, seed);
                Register(orders.Book);
                if (orders.Book == null)
                {
                    continue;
                }

                // Siparişle gelen sarf malzemesi: içki kasası barda, deterjan makinede, çip takımı masada harcanır (docs/26).
                foreach (var barService in FindObjectsByType<BarController>(FindObjectsSortMode.None))
                {
                    barService.Service?.UseSupplies(orders.Book);
                }

                foreach (var machines in FindObjectsByType<MachinesController>(FindObjectsSortMode.None))
                {
                    machines.Machines?.UseSupplies(orders.Book);
                }

                foreach (var tables in FindObjectsByType<TablesController>(FindObjectsSortMode.None))
                {
                    tables.Tables?.UseSupplies(orders.Book);
                }
            }

            // Gün sonu build modu ve duvar yıkma (#143, docs/26 §3). Siparişten sonra: açılan paketteki eşya envantere girer.
            var navigation = FindFirstObjectByType<CustomerDirector>();
            foreach (var build in FindObjectsByType<BuildController>(FindObjectsSortMode.None))
            {
                build.Bind(bus, treasury, isHost, navigation);
                Register(build.Saveable);
            }

            // Büyük mafyanın vadesi (#144, docs/28): 5. gün sonu haber, 10. günden itibaren her 5 günde temiz para.
            // Tutar "Haraç, rüşvet tabanı" oyuncu çarpanıyla ölçeklenir (docs/10).
            foreach (var debt in FindObjectsByType<DebtController>(FindObjectsSortMode.None))
            {
                debt.Bind(bus, treasury, isHost, seed.CreateRandom("Debt"), Scaling().ExtortionBase);
                Register(debt.Saveable);
            }

            // Alarm (#164, öneri): gizli zil, gazinoyu saklama, arkaya bakan polis. Müşterilerden ve masalardan sonra.
            foreach (var alarm in FindObjectsByType<AlarmController>(FindObjectsSortMode.None))
            {
                alarm.Bind(bus, isHost, PlayerCount);
                if (isHost)
                {
                    foreach (var director in FindObjectsByType<CustomerDirector>(FindObjectsSortMode.None))
                    {
                        director.UseInspection(alarm);
                    }
                }
            }

            // Elektrik kesintisi (docs/30, öneri): sigorta kutusu, karanlık. Kararı host verir.
            foreach (var power in FindObjectsByType<MrWashee.Venue.PowerController>(FindObjectsSortMode.None))
            {
                power.Bind(bus, isHost);
            }

            // Ses ve his: olayların sesi, parçacığı, para yazısı. Yalnızca görünüş, kayda ve kurallara dokunmaz.
            foreach (var feedback in FindObjectsByType<FeedbackController>(FindObjectsSortMode.None))
            {
                feedback.Bind(bus, isHost, new[] { MoneyCategories.Sync, MoneyCategories.SaveLoad });
            }

            // Mekan kedisi (#145, docs/30): host'ta gezer, polis içerideyken dolabın önüne oturur, E ile sevilir.
            foreach (var cat in FindObjectsByType<MrWashee.Venue.CatController>(FindObjectsSortMode.None))
            {
                cat.Bind(bus, isHost, seed.CreateRandom("Cat"));
            }

            // Aklama makinelerin üstüne kurulur (#20): kasiyer boş makineye kirli para koyar, yazar kasa fişleri nakite çevirir.
            var venueMachines = FindFirstObjectByType<MachinesController>();
            foreach (var laundering in FindObjectsByType<LaunderingController>(FindObjectsSortMode.None))
            {
                if (venueMachines != null && venueMachines.Machines != null)
                {
                    laundering.Bind(bus, treasury, isHost, roles, venueMachines.Machines, action => venueMachines.LaunderAction = action);
                }
            }

            foreach (var baskets in FindObjectsByType<BasketsController>(FindObjectsSortMode.None))
            {
                baskets.Bind(bus, treasury, isHost, seed);
            }

            foreach (var oldMan in FindObjectsByType<OldManController>(FindObjectsSortMode.None))
            {
                // Sonuç ziyaret anında okunur: kayıt bu bağlamadan sonra yüklenir.
                oldMan.Bind(bus, isHost, fact => StoryFactReader.IsTrue(fact, storyGang != null ? storyGang.Director?.Outcomes : null));
                Register(oldMan.Saveable);
                if (isHost)
                {
                    // 1. gün (docs/05): yaşlı adam anahtarları verip gidene kadar gün saati de müşteriler de bekler.
                    var keyGiver = oldMan;
                    graph.HoldOpeningWhile(() => keyGiver != null && keyGiver.HoldsOpening);
                    foreach (var director in FindObjectsByType<CustomerDirector>(FindObjectsSortMode.None))
                    {
                        director.HoldArrivalsWhile(() => graph.OpeningHeld);
                        var entrance = director;
                        oldMan.UseDoor(() => entrance != null && entrance.TryGetDoor(out var door) ? door : (Pose?)null);
                    }
                }
            }

            foreach (var props in FindObjectsByType<PropsController>(FindObjectsSortMode.None))
            {
                props.Bind(bus, isHost);
            }

            foreach (var report in FindObjectsByType<DayReportController>(FindObjectsSortMode.None))
            {
                report.Bind(bus, treasury, isHost);
            }

            // Tab defteri (docs/21): notlar host'ta tutulur, istemciye yollanır.
            if (isHost)
            {
                _police.Add(bus.Subscribe<OldManNoteAdded>(_ => SendNotes()));
            }

            var ledger = FindFirstObjectByType<DayReportController>();
            foreach (var notebook in FindObjectsByType<NotebookController>(FindObjectsSortMode.None))
            {
                notebook.Bind(() => ReadNotebook(ledger, roles));
            }

            foreach (var paper in FindObjectsByType<DayAwardsController>(FindObjectsSortMode.None))
            {
                paper.Bind(bus, isHost);
            }

            foreach (var bar in FindObjectsByType<SuspicionBarView>(FindObjectsSortMode.None))
            {
                bar.Bind(bus, graph.Suspicion);
            }

            foreach (var raid in FindObjectsByType<RaidScreenView>(FindObjectsSortMode.None))
            {
                raid.Bind(bus);
            }

            Register(new TreasurySaveable(treasury));
            Register(new SuspicionSaveable(graph.Suspicion, graph.Police));
        }

        private void Register(ISaveable saveable)
        {
            if (saveable != null && Graph.IsHost)
            {
                _saveables.Add(saveable);
            }
        }

        [ServerRpc(RequireOwnership = false)]
        private void RpcRequestLatestSave(FishNet.Connection.NetworkConnection caller = null)
        {
            if (caller != null && _saver != null)
            {
                _transfer?.PublishLatest((version, data) => ServerManager.Broadcast(caller,
                    new SaveBlobBroadcast { Version = version, Data = data }));
            }
        }

        private void BindSave(SessionGraph graph, LobbyController lobby, bool hasRun)
        {
            if (_save == null)
            {
                return; // Boot'suz açılış (editörde doğrudan Venue): kayıt yok.
            }

            if (lobby != null)
            {
                _transfer = lobby.AttachSave(_save.Sync, _save.Sync);
                if (!graph.IsHost)
                {
                    RpcRequestLatestSave();
                }
            }

            if (!graph.IsHost || !hasRun)
            {
                return; // "Mekanı gez": seçilmiş oyun yok, kayıt yazılmaz.
            }

            foreach (var saveable in _saveables)
            {
                _save.Service.Register(saveable);
            }

            _save.RestoreSelected();
            if (_save.Selected.IsContinue)
            {
                var build = FindFirstObjectByType<BuildController>();
                if (build != null)
                {
                    foreach (var orders in FindObjectsByType<OrdersController>(FindObjectsSortMode.None))
                    {
                        orders.Book?.RestorePlacements(build.Inventory);
                    }
                }

                // Host kurulmadan önce hazır olan istemciler.
                _transfer?.PublishLatest();
            }
            _saver = _save.CreateAutoSaver(graph.Bus, true);
            _saver.Saved += _ => _transfer?.PublishLatest();
            _saver.Failed += e => Debug.LogWarning($"[VenueSession] Kayıt yazılamadı: {e.Message}", this);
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

        private void Teardown()
        {
            if (Current == this)
            {
                Current = null;
            }

            _pendingHostBuild = false;
            _saver?.Dispose();
            _saver = null;
            _transfer = null;
            if (_save != null)
            {
                foreach (var saveable in _saveables)
                {
                    _save.Service.Unregister(saveable);
                }
            }

            _saveables.Clear();
            if (Graph == null)
            {
                return;
            }

            if (Graph.IsHost)
            {
                Graph.Treasury.SnapshotReady -= SendTreasury;
                Graph.Suspicion.SnapshotReady -= SendSuspicion;
                Graph.Days.SnapshotReady -= SendDay;
            }

            _confirmed?.Dispose();
            _confirmed = null;
            foreach (var subscription in _police)
            {
                subscription.Dispose();
            }

            _police.Clear();
            _awards?.Dispose();
            _awards = null;
            _raidPending = false;

            Graph.Dispose();
            Graph = null;
        }

        private void SendTreasury(TreasurySnapshot snapshot)
        {
            if (!IsServerInitialized)
            {
                return;
            }

            SnapshotCodec.Encode(snapshot, out var categories, out var kinds, out var incomes, out var expenses);
            RpcTreasury(snapshot.CleanBalance, snapshot.DirtyBalance, categories, kinds, incomes, expenses);
        }

        private void SendSuspicion(SuspicionSnapshot snapshot)
        {
            if (IsServerInitialized)
            {
                RpcSuspicion(snapshot.Value, snapshot.Excess, snapshot.CurrentDay);
            }
        }

        private void SendDay(DaySnapshot snapshot)
        {
            if (IsServerInitialized)
            {
                RpcDay(snapshot.DayNumber, (byte)snapshot.Phase, snapshot.ElapsedSeconds, snapshot.OpenDurationSeconds,
                    snapshot.Phase == DayPhase.Ended && !Graph.AwaitingReport);
            }
        }

        /// <summary>O anki oyuncu sayısının çarpanları (docs/10). Ayar yoksa ×1.</summary>
        private PlayerScaling Scaling()
        {
            var scaling = _config != null ? _config.PlayerScaling : null;
            return scaling != null ? scaling.For(PlayerCount()) : new PlayerScaling(1f, 1f, 1f, 3);
        }

        private int PlayerCount()
        {
            var directory = SessionDirectoryLookup.FindDirectory();
            if (directory != null && directory.PlayerCount > 0)
            {
                return directory.PlayerCount;
            }

            return ServerManager != null ? Math.Max(1, ServerManager.Clients.Count) : 1;
        }

        /// <summary>Host: günün sivil polis planını müşteri akışına verir (Customers polisleri müşteri olarak doğurur).</summary>
        private void PlanCops(CopVisitsPlanned plan)
        {
            var specs = new List<CopVisitSpec>(plan.Visits.Count);
            foreach (var visit in plan.Visits)
            {
                specs.Add(new CopVisitSpec(visit.DisguiseId, visit.SignIds, visit.KnowsPassword, visit.Inspects));
            }

            foreach (var director in FindObjectsByType<CustomerDirector>(FindObjectsSortMode.None))
            {
                director.PlanCops(plan.DayNumber, specs);
            }
        }

        private void OnRaided(VenueRaided e)
        {
            _raidPending = true;
            Debug.Log($"[VenueSession] Baskın: {e.DayNumber}. gün {e.Bribe} ₺ rüşvet ödenemedi (kasada {e.Available} ₺).", this);
            if (IsServerInitialized)
            {
                RpcRaided(e.DayNumber, e.Bribe, e.Available);
            }
        }

        private void SendBribeDue(int dayNumber, int amount)
        {
            if (IsServerInitialized)
            {
                RpcBribeDue(dayNumber, amount);
            }
        }

        /// <summary>İstemci: baskın (kaybetme ekranı açılır, gün durur). Geç katılan da görür.</summary>
        [ObserversRpc(BufferLast = true)]
        private void RpcRaided(int dayNumber, int bribe, int available)
        {
            if (IsServerInitialized || Graph == null)
            {
                return;
            }

            Graph.Bus.Publish(new VenueRaided(dayNumber, bribe, available));
        }

        /// <summary>İstemci: ertesi günün rüşveti (hesap defterinde gösterilir).</summary>
        [ObserversRpc]
        private void RpcBribeDue(int dayNumber, int amount)
        {
            if (IsServerInitialized || Graph == null)
            {
                return;
            }

            Graph.Bus.Publish(new PoliceBribeDue(dayNumber, amount));
        }

        /// <summary>Host: ödül ekranındaki oyuncular (Sakin kalan ödülü hiç olay yaşamayanı da bilmeli).</summary>
        private static IReadOnlyCollection<PlayerId> Roster()
        {
            var roster = new List<PlayerId>();
            foreach (var avatar in FindObjectsByType<MrWashee.Player.PlayerAvatar>(FindObjectsSortMode.None))
            {
                if (avatar.Id.Value >= 0 && !roster.Contains(avatar.Id))
                {
                    roster.Add(avatar.Id);
                }
            }

            return roster;
        }

        private NotebookState ReadNotebook(DayReportController ledger, IRoleService roles)
        {
            if (Graph == null)
            {
                return default;
            }

            var day = Graph.Days.CreateSnapshot();
            return new NotebookState
            {
                Day = day.DayNumber,
                DayRunning = Graph.DayRunning,
                SecondsLeft = day.OpenDurationSeconds - day.ElapsedSeconds,
                Role = roles != null ? roles.GetRole(LocalPlayer()) : RoleId.None,
                Clean = Graph.Treasury.CleanBalance,
                Dirty = Graph.Treasury.DirtyBalance,
                Notes = Graph.IsHost ? FindNotes() : _notes,
                Yesterday = ledger != null ? ledger.Flow?.Last : null
            };
        }

        private static PlayerId LocalPlayer()
        {
            foreach (var avatar in FindObjectsByType<MrWashee.Player.PlayerAvatar>(FindObjectsSortMode.None))
            {
                if (avatar.IsOwner)
                {
                    return avatar.Id;
                }
            }

            return new PlayerId(-1);
        }

        private static IReadOnlyList<string> FindNotes()
        {
            var oldMan = FindFirstObjectByType<OldManController>();
            return oldMan != null && oldMan.Director != null ? oldMan.Director.Notes : Array.Empty<string>();
        }

        private void SendNotes()
        {
            if (IsServerInitialized)
            {
                RpcNotes(new List<string>(FindNotes()).ToArray());
            }
        }

        /// <summary>İstemci: yaşlı adamın notları. Geç katılan da görür.</summary>
        [ObserversRpc(BufferLast = true)]
        private void RpcNotes(string[] notes)
        {
            if (!IsServerInitialized && notes != null)
            {
                _notes = notes;
            }
        }

        private void SendAwards(DayAwardsReady e)
        {
            if (!IsServerInitialized)
            {
                return;
            }

            var count = e.Awards.Count;
            var ids = new string[count];
            var players = new int[count];
            var values = new int[count];
            for (var i = 0; i < count; i++)
            {
                ids[i] = e.Awards[i].AwardId;
                players[i] = e.Awards[i].Player.Value;
                values[i] = e.Awards[i].Value;
            }

            RpcAwards(e.DayNumber, e.HeadlineKey, ids, players, values);
        }

        /// <summary>İstemci: gün sonu gazetesi (docs/27).</summary>
        [ObserversRpc]
        private void RpcAwards(int dayNumber, string headlineKey, string[] ids, int[] players, int[] values)
        {
            if (IsServerInitialized || Graph == null || ids == null || players == null || values == null)
            {
                return;
            }

            var count = Math.Min(ids.Length, Math.Min(players.Length, values.Length));
            var awards = new AwardResult[count];
            for (var i = 0; i < count; i++)
            {
                awards[i] = new AwardResult(ids[i], new PlayerId(players[i]), values[i]);
            }

            Graph.Bus.Publish(new DayAwardsReady(dayNumber, headlineKey, awards));
        }

        private void SendAwardsDismissed(int dayNumber)
        {
            if (IsServerInitialized)
            {
                RpcAwardsDismissed(dayNumber);
            }
        }

        /// <summary>İstemci: host gazeteyi geçti, herkeste kapanır.</summary>
        [ObserversRpc]
        private void RpcAwardsDismissed(int dayNumber)
        {
            if (IsServerInitialized || Graph == null)
            {
                return;
            }

            Graph.Bus.Publish(new DayAwardsDismissed(dayNumber));
        }

        [ObserversRpc(BufferLast = true)]
        private void RpcTreasury(int clean, int dirty, string[] categories, byte[] kinds, int[] incomes, int[] expenses)
        {
            if (IsServerInitialized || Graph == null)
            {
                return;
            }

            Graph.Treasury.ApplySnapshot(SnapshotCodec.Decode(clean, dirty, categories, kinds, incomes, expenses));
        }

        [ObserversRpc(BufferLast = true)]
        private void RpcSuspicion(float value, float excess, int currentDay)
        {
            if (IsServerInitialized || Graph == null)
            {
                return;
            }

            Graph.Suspicion.ApplySnapshot(new SuspicionSnapshot(value, excess, currentDay));
        }

        [ObserversRpc(BufferLast = true)]
        private void RpcDay(int dayNumber, byte phase, float elapsed, float openDuration, bool confirmed)
        {
            if (IsServerInitialized || Graph == null)
            {
                return;
            }

            Graph.Days.ApplySnapshot(new DaySnapshot(dayNumber, (DayPhase)phase, elapsed, openDuration), confirmed);
        }
    }
}
