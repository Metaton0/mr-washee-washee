using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;

namespace MrWashee.Tables
{
    /// <summary>
    /// Masadaki hileciler, düz C#, yalnızca host ([docs/04](../../../../../docs/04-sistemler.md#hileciler-ve-cctv),
    /// [docs/11](../../../../../docs/11-npc.md#hileciler)).
    /// </summary>
    /// <remarks>
    /// <list type="bullet">
    /// <item>Oyun başında havuzdan tohumla <see cref="CheatingRules.MethodsPerRun"/> yöntem seçilir (her oyunda farklı).</item>
    /// <item>Masaya oturan uygun müşteri (eski müşteri) <see cref="CheatingRules.FirstRandomDay"/>. günden itibaren
    /// olasılıkla hileci olur; olasılık oyuncu ölçeği (<see cref="IncidentFrequency"/>) ve boş hile tespitçisiyle küçülür.
    /// Senaryolu gün olayı (<see cref="CheatingRules.ScriptedEventId"/>) bir hileciyi kesin getirir.</item>
    /// <item>Hileci her 8-15 sn'de bir 1,5 sn işaret gösterir (<see cref="CheaterSignChanged"/>). Görüş kontrolü
    /// (<see cref="ReportSighting"/>) işaret açıkken gelirse kayıt düşülür; <see cref="Accuse"/> o kayıttan sonraki
    /// pencere içindeyse yakalar.</item>
    /// <item>Gün sonunda yakalanmayan her hileci (kaçan dahil) ceza olarak kasadan düşer.</item>
    /// </list>
    /// </remarks>
    public sealed class TableCheating : IDisposable
    {
        private sealed class Cheater
        {
            public int CustomerId;
            public int Table;
            public CheatMethod Method;
            public Group Group;
            public bool Caught;
            public bool Gone;
            public readonly Dictionary<PlayerId, float> SeenAt = new Dictionary<PlayerId, float>();

            /// <summary>İşaret en son ne zaman CCTV kamerasından görüldü (#23).</summary>
            public float CameraSeenAt = float.NegativeInfinity;

            /// <summary>CCTV işareti bu zamana kadar sürer; 0 = işaretli değil.</summary>
            public float MarkedUntil;
        }

        private sealed class Group
        {
            public readonly List<Cheater> Members = new List<Cheater>();
            public bool Tutorial;
            public bool Wary;
            public bool SignActive;
            public float NextChange;
        }

        private readonly CheatingRules _rules;
        private readonly EventBus _bus;
        private readonly CasinoTables _tables;
        private readonly Treasury _treasury;
        private readonly IRoleService _roles;
        private readonly Random _random;
        private readonly List<CheatMethod> _runMethods = new List<CheatMethod>();
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly List<Group> _groups = new List<Group>();
        private readonly Dictionary<int, Cheater> _cheaters = new Dictionary<int, Cheater>();

        // Bugün zarı atılanlar: bardan masaya dönen ya da masa değiştiren için bir daha atılmaz.
        private readonly HashSet<int> _rolled = new HashSet<int>();
        private float _time;
        private int _day;
        private bool _dayOpen;
        private bool _scriptedPending;

        public TableCheating(CheatingRules rules, EventBus bus, CasinoTables tables, Treasury treasury, IRoleService roles, RunSeed seed)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _tables = tables ?? throw new ArgumentNullException(nameof(tables));
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            _roles = roles;
            _random = seed.CreateRandom("tables.cheating");

            PickRunMethods();

            _tables.CustomerSeated += OnSeated;
            _tables.CustomerUnseated += OnUnseated;
            _subscriptions.Add(bus.Subscribe<DayStarted>(OnDayStarted));
            _subscriptions.Add(bus.Subscribe<DayEnded>(OnDayEnded));
            _subscriptions.Add(bus.Subscribe<DayEventTriggered>(OnDayEvent));
            _subscriptions.Add(bus.Subscribe<PowerChanged>(OnPowerChanged));
        }

        /// <summary>Bu oyunda kullanılan yöntemler (tohumla seçilmiş).</summary>
        public IReadOnlyList<CheatMethod> RunMethods => _runMethods;

        /// <summary>Oyuncu sayısı çarpanı (docs/10 ölçek tablosu, "hileci sıklığı"). Bağlayıcı gün başında ayarlar.</summary>
        public float IncidentFrequency { get; set; } = 1f;

        public CheatingRules Rules => _rules;

        /// <summary>Bugünün hilecileri sayısı (yakalanan, kaçan dahil).</summary>
        public int CheaterCountToday => _cheaters.Count;

        /// <summary>Bugün yakalanmamış hileci sayısı (şu ana kadar).</summary>
        public int UncaughtCount
        {
            get
            {
                var count = 0;
                foreach (var cheater in _cheaters.Values)
                {
                    if (!cheater.Caught)
                    {
                        count++;
                    }
                }

                return count;
            }
        }

        public bool IsCheater(int customerId) => _cheaters.ContainsKey(customerId);

        public bool TryGetMethod(int customerId, out string methodId)
        {
            methodId = _cheaters.TryGetValue(customerId, out var cheater) ? cheater.Method.Id : null;
            return methodId != null;
        }

        /// <summary>Hilecinin işareti şu an görünüyor mu.</summary>
        public bool IsSignActive(int customerId) =>
            _cheaters.TryGetValue(customerId, out var cheater) && cheater.Group.SignActive && !cheater.Caught && !cheater.Gone;

        /// <summary>İşareti şu an görünen müşteriler (host'taki görüş taraması için).</summary>
        public void GetActiveSigns(List<int> result)
        {
            result.Clear();
            foreach (var cheater in _cheaters.Values)
            {
                if (cheater.Group.SignActive && !cheater.Caught && !cheater.Gone)
                {
                    result.Add(cheater.CustomerId);
                }
            }
        }

        /// <summary>Hilecinin yöntem id'si (görünüş için); hileci değilse boş.</summary>
        public string MethodOf(int customerId) => _cheaters.TryGetValue(customerId, out var cheater) ? cheater.Method.Id : string.Empty;

        /// <summary>Bu oyuncu hileci suçlayabilir mi? Hile tespitçisi (ya da yerine geçen barmen); rol boşsa herkes (docs/10).</summary>
        public bool CanAccuse(PlayerId player) => true; // Rol kilidi yok (docs/02, karar Ferhat 2026-12-19): herkes yapabilir.

        /// <summary>Host: zamanı ilerletir; işaretleri açar/kapatır.</summary>
        public void Tick(float deltaSeconds)
        {
            if (!(deltaSeconds > 0f))
            {
                return;
            }

            _time += deltaSeconds;
            foreach (var cheater in _cheaters.Values)
            {
                if (cheater.MarkedUntil > 0f && _time >= cheater.MarkedUntil)
                {
                    Unmark(cheater);
                }
            }

            foreach (var group in _groups)
            {
                // Uzun bir karede birden çok değişim olabilir; her biri sırayla yayınlanır.
                while (HasLiveMember(group) && _time >= group.NextChange)
                {
                    if (group.SignActive)
                    {
                        SetSign(group, false);
                        group.NextChange += NextInterval(group);
                    }
                    else
                    {
                        SetSign(group, true);
                        group.NextChange += _rules.SignDuration;
                    }
                }
            }
        }

        /// <summary>
        /// Host: <paramref name="watcher"/> şu an bu müşteriye bakıyor (mesafe/açı bağlayıcıda <see cref="CheatSight"/> ile
        /// ölçülür). İşaret açıksa görüldü sayılır.
        /// </summary>
        /// <returns>İşaret görüldü mü.</returns>
        public bool ReportSighting(PlayerId watcher, int customerId)
        {
            if (!IsSignActive(customerId) || !CanAccuse(watcher))
            {
                return false;
            }

            _cheaters[customerId].SeenAt[watcher] = _time;
            return true;
        }

        /// <summary>
        /// Host: CCTV kamerası şu an bu müşteriyi görüyor (açı/mesafe bağlayıcıda ölçülür, #23). İşaret açıksa
        /// "kameradan görüldü" kaydı düşer; ardından <see cref="TryMark"/> pencere içinde işaretleyebilir.
        /// </summary>
        /// <returns>İşaret görüldü mü.</returns>
        public bool RecordCameraSighting(int customerId)
        {
            if (!IsSignActive(customerId))
            {
                return false;
            }

            _cheaters[customerId].CameraSeenAt = _time;
            return true;
        }

        /// <summary>CCTV işareti şu an sürüyor mu.</summary>
        public bool IsMarked(int customerId) =>
            _cheaters.TryGetValue(customerId, out var cheater) && !cheater.Caught && !cheater.Gone
            && cheater.MarkedUntil > 0f && _time < cheater.MarkedUntil;

        /// <summary>
        /// Host: monitördeki oyuncu kişiyi işaretledi (docs/11 CCTV). İşaret son <paramref name="sightWindowSeconds"/> içinde
        /// kameradan görüldüyse <paramref name="markSeconds"/> boyunca işaretli kalır (<see cref="CheaterMarkChanged"/>).
        /// Masuma ya da görülmemiş işarete bir şey olmaz.
        /// </summary>
        /// <returns>İşaretlendi mi.</returns>
        public bool TryMark(int customerId, float sightWindowSeconds, float markSeconds)
        {
            if (!(markSeconds > 0f) || !_cheaters.TryGetValue(customerId, out var cheater) || cheater.Caught || cheater.Gone)
            {
                return false;
            }

            if (_time - cheater.CameraSeenAt > sightWindowSeconds)
            {
                return false;
            }

            var wasMarked = IsMarked(customerId);
            cheater.MarkedUntil = _time + markSeconds;
            if (!wasMarked)
            {
                _bus.Publish(new CheaterMarkChanged(customerId, cheater.Table, true));
            }

            return true;
        }

        /// <summary>İşareti gören bu oyuncunun yakalamak için süresi (sn): hile tespitçisi daha uzun görür (docs/11, öneri).</summary>
        public float CatchSecondsFor(PlayerId player) =>
            _roles != null && _roles.GetRole(player) == RoleId.CheatSpotter ? _rules.SpotterCatchWindowSeconds : _rules.CatchWindowSeconds;

        /// <summary>Oyuncu bu hilecinin işaretini gördü ve yakalama süresi sürüyor.</summary>
        public bool CanCatch(PlayerId player, int customerId) =>
            _cheaters.TryGetValue(customerId, out var cheater) && !cheater.Caught && !cheater.Gone
            && cheater.SeenAt.TryGetValue(player, out var seenAt) && _time - seenAt <= CatchSecondsFor(player);

        /// <summary>Host: oyuncu masadaki müşteriyi hileci diye suçladı (etkileşim).</summary>
        public CheatAccusationResult Accuse(PlayerId accuser, int customerId)
        {
            // CCTV'den işaretlenen hileciyi işaret süresince masadaki herhangi bir oyuncu yakalayabilir (docs/11).
            var marked = IsMarked(customerId);
            if (!marked && !CanAccuse(accuser))
            {
                return CheatAccusationResult.NotAllowed;
            }

            if (!_tables.TryGetTable(customerId, out var table))
            {
                return CheatAccusationResult.NotAtTable;
            }

            if (!_cheaters.TryGetValue(customerId, out var cheater))
            {
                _bus.Publish(new CheatAccused(customerId, table, accuser, CheatAccusationResult.FalseAccusation, null));
                _bus.Publish(new SuspicionIncident(SuspicionIncidentKind.FalseCheatAccusation));
                return CheatAccusationResult.FalseAccusation;
            }

            if (cheater.Caught)
            {
                return CheatAccusationResult.AlreadyCaught;
            }

            if (!marked && !CanCatch(accuser, customerId))
            {
                cheater.Group.Wary = true;
                _bus.Publish(new CheatAccused(customerId, table, accuser, CheatAccusationResult.Denied, cheater.Method.Id));
                return CheatAccusationResult.Denied;
            }

            cheater.Caught = true;
            Unmark(cheater);
            if (cheater.Group.SignActive)
            {
                _bus.Publish(new CheaterSignChanged(customerId, cheater.Method.Id, table, false));
            }

            if (_rules.CaughtBounty > 0)
            {
                _treasury.Earn(MoneyKind.Dirty, _rules.CaughtBounty, MoneyCategories.CaughtCheaterBounty);
            }

            _bus.Publish(new CheatAccused(customerId, table, accuser, CheatAccusationResult.Caught, cheater.Method.Id));
            _bus.Publish(new CheaterCaught(customerId, cheater.Method.Id, table, accuser));
            return CheatAccusationResult.Caught;
        }

        public void Dispose()
        {
            _tables.CustomerSeated -= OnSeated;
            _tables.CustomerUnseated -= OnUnseated;
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void Unmark(Cheater cheater)
        {
            if (cheater.MarkedUntil <= 0f)
            {
                return;
            }

            cheater.MarkedUntil = 0f;
            _bus.Publish(new CheaterMarkChanged(cheater.CustomerId, cheater.Table, false));
        }

        private void PickRunMethods()
        {
            var pool = new List<CheatMethod>(_rules.MethodPool);
            for (var i = pool.Count - 1; i > 0; i--)
            {
                var j = _random.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }

            _runMethods.AddRange(pool.GetRange(0, _rules.MethodsPerRun));

            // Öğretici hileci tek kişilik yöntem ister; seçilenlerin hepsi ortaklıysa birini tek kişilikle değiştir.
            if (_runMethods.TrueForAll(m => m.Partnered))
            {
                _runMethods[_runMethods.Count - 1] = pool.Find(m => !m.Partnered);
            }
        }

        private void OnDayStarted(DayStarted e)
        {
            foreach (var group in _groups)
            {
                if (group.SignActive)
                {
                    SetSign(group, false);
                }
            }

            foreach (var cheater in _cheaters.Values)
            {
                Unmark(cheater);
            }

            _groups.Clear();
            _cheaters.Clear();
            _rolled.Clear();
            _day = e.DayNumber;
            _dayOpen = true;
            _scriptedPending = false;
        }

        private void OnDayEnded(DayEnded e)
        {
            if (!_dayOpen)
            {
                return;
            }

            _dayOpen = false;
            foreach (var group in _groups)
            {
                if (group.SignActive)
                {
                    SetSign(group, false);
                }
            }

            var uncaught = UncaughtCount;
            var paid = 0;
            if (uncaught > 0 && _rules.UncaughtPenalty > 0)
            {
                paid = _treasury.Extract(checked(uncaught * _rules.UncaughtPenalty), MoneyCategories.UncaughtCheaterPenalty);
            }

            _bus.Publish(new UncaughtCheatersCounted(e.DayNumber, uncaught, paid));
        }

        private void OnDayEvent(DayEventTriggered e)
        {
            if (!_dayOpen || !string.Equals(e.EventId, _rules.ScriptedEventId, StringComparison.Ordinal))
            {
                return;
            }

            // Masada uygun biri varsa o hileci olur; yoksa sıradaki oturan.
            for (var t = 0; t < _tables.TableCount; t++)
            {
                foreach (var (customerId, typeId) in _tables.GetSeatedCustomers(t))
                {
                    if (IsEligible(customerId, typeId))
                    {
                        MakeScripted(customerId, t);
                        return;
                    }
                }
            }

            _scriptedPending = true;
        }

        private void OnSeated(int customerId, string typeId, int table)
        {
            if (_dayOpen && _cheaters.TryGetValue(customerId, out var cheater))
            {
                ComeBack(cheater, table);
                return;
            }

            if (!_dayOpen || !IsEligible(customerId, typeId))
            {
                return;
            }

            if (_scriptedPending)
            {
                _scriptedPending = false;
                MakeScripted(customerId, table);
                return;
            }

            if (_rolled.Add(customerId))
            {
                RollForCheater(customerId, table);
            }
        }

        /// <summary>Hileci masaya döndü (barda bekliyordu ya da masa değiştirdi): işaretleri baştan sayılır.</summary>
        private void ComeBack(Cheater cheater, int table)
        {
            cheater.Table = table;
            if (!cheater.Gone || cheater.Caught)
            {
                return;
            }

            var alone = !HasLiveMember(cheater.Group);
            cheater.Gone = false;
            if (alone)
            {
                cheater.Group.SignActive = false;
                cheater.Group.NextChange = _time + NextInterval(cheater.Group);
            }
        }

        /// <summary>Elektrik gitti (docs/30, öneri): masadaki herkes için zar bir kez daha atılır, yani bu anda hile sıklığı iki katıdır.</summary>
        private void OnPowerChanged(PowerChanged e)
        {
            if (e.IsOn || !_dayOpen)
            {
                return;
            }

            for (var t = 0; t < _tables.TableCount; t++)
            {
                foreach (var (customerId, typeId) in _tables.GetSeatedCustomers(t))
                {
                    if (IsEligible(customerId, typeId))
                    {
                        RollForCheater(customerId, t);
                    }
                }
            }
        }

        private void RollForCheater(int customerId, int table)
        {
            if (_day < _rules.FirstRandomDay)
            {
                return;
            }

            var chance = _rules.RandomChance * Math.Max(0f, IncidentFrequency);
            if (_roles != null && !_roles.TryGetPlayer(RoleId.CheatSpotter, out _))
            {
                chance *= _rules.EmptySpotterChanceMultiplier;
            }

            if (_random.NextDouble() >= chance)
            {
                return;
            }

            var method = _runMethods[_random.Next(_runMethods.Count)];
            if (method.Partnered && TryPickPartner(customerId, table, out var partner))
            {
                var group = NewGroup(tutorial: false);
                AddCheater(group, customerId, table, method);
                AddCheater(group, partner, table, method);
                return;
            }

            if (method.Partnered)
            {
                method = PickSingleMethod();
            }

            AddCheater(NewGroup(tutorial: false), customerId, table, method);
        }

        private void OnUnseated(int customerId, int table)
        {
            if (!_cheaters.TryGetValue(customerId, out var cheater) || cheater.Gone)
            {
                return;
            }

            if (cheater.Group.SignActive && !cheater.Caught)
            {
                _bus.Publish(new CheaterSignChanged(customerId, cheater.Method.Id, table, false));
            }

            Unmark(cheater);
            cheater.Gone = true;
        }

        private void MakeScripted(int customerId, int table) =>
            AddCheater(NewGroup(tutorial: true), customerId, table, PickSingleMethod());

        private bool IsEligible(int customerId, string typeId) =>
            !_cheaters.ContainsKey(customerId) && typeId != null && _rules.EligibleTypeIds.Contains(typeId);

        private bool TryPickPartner(int customerId, int table, out int partner)
        {
            var candidates = new List<int>();
            foreach (var (id, typeId) in _tables.GetSeatedCustomers(table))
            {
                if (id != customerId && IsEligible(id, typeId))
                {
                    candidates.Add(id);
                }
            }

            partner = candidates.Count > 0 ? candidates[_random.Next(candidates.Count)] : -1;
            return candidates.Count > 0;
        }

        private CheatMethod PickSingleMethod()
        {
            var singles = _runMethods.FindAll(m => !m.Partnered);
            return singles[_random.Next(singles.Count)];
        }

        private Group NewGroup(bool tutorial)
        {
            var group = new Group { Tutorial = tutorial };
            _groups.Add(group);
            return group;
        }

        private void AddCheater(Group group, int customerId, int table, CheatMethod method)
        {
            var cheater = new Cheater { CustomerId = customerId, Table = table, Method = method, Group = group };
            group.Members.Add(cheater);
            _cheaters[customerId] = cheater;
            group.NextChange = _time + NextInterval(group);
        }

        private float NextInterval(Group group)
        {
            var interval = _rules.SignIntervalMin + (float)_random.NextDouble() * (_rules.SignIntervalMax - _rules.SignIntervalMin);
            if (group.Tutorial)
            {
                interval *= _rules.TutorialIntervalMultiplier;
            }

            if (group.Wary)
            {
                interval *= _rules.DeniedIntervalMultiplier;
            }

            if (group.Members.Count > 0)
            {
                var first = group.Members[0];
                if (first.Table >= 0 && first.Table < _tables.MaxTables && _tables.IsAttended(first.Table))
                {
                    interval *= first.Method.AttendedIntervalMultiplier;
                }
            }

            return Math.Max(interval, 0.01f);
        }

        private void SetSign(Group group, bool active)
        {
            group.SignActive = active;
            foreach (var member in group.Members)
            {
                if (!member.Caught && !member.Gone)
                {
                    _bus.Publish(new CheaterSignChanged(member.CustomerId, member.Method.Id, member.Table, active));
                }
            }
        }

        private static bool HasLiveMember(Group group)
        {
            foreach (var member in group.Members)
            {
                if (!member.Caught && !member.Gone)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
