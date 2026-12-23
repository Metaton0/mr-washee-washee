using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;

namespace MrWashee.Gang
{
    /// <summary>
    /// Çete ve haraç, düz C# ([docs/04](../../../../docs/04-sistemler.md#çete-ve-haraç), [docs/10](../../../../docs/10-denge.md#çete-gangconfig),
    /// [docs/11](../../../../docs/11-npc.md#çete), [docs/13](../../../../docs/13-kavga-fizik.md#3-gün-çete-kavgası)). Yalnızca host kurar.
    /// </summary>
    /// <remarks>
    /// Akış: <see cref="DayEventTriggered"/> (<c>gang_arrives</c>, 3. gün) → <see cref="GangArrived"/>, lider bekler.
    /// <see cref="Pay"/> → haraç kasadan alınır (<see cref="MoneyCategories.GangProtection"/>), <see cref="GangOutcome.Paid"/>.
    /// <see cref="Refuse"/> ya da bekleme süresi dolar → <see cref="GangFightStarted"/> + <see cref="BrawlHappened"/> (<see cref="BrawlScale.Major"/>).
    /// Kavgada tüm çeteciler dışarı atılırsa (<see cref="ThrownOut"/>, kimlik <c>gang_&lt;id&gt;</c>) kazanılır; süre dolar ya da
    /// savaşan oyuncuların hepsi aynı anda yerdeyse (<see cref="GangSettings.StandUpChances"/> hakkı bittiyse) kaybedilir,
    /// çete fazladan parayı alıp gider.
    /// Sonuç kayda yazılır; aynı karşılaşma bir daha gelmez.
    /// </remarks>
    public sealed class GangDirector : IDisposable
    {
        private readonly GangSettings _settings;
        private readonly EventBus _bus;
        private readonly Treasury _treasury;
        private readonly Func<IReadOnlyCollection<PlayerId>> _players;
        private readonly Func<int, GangScale> _scaleFor;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly Dictionary<string, GangOutcome> _outcomes = new Dictionary<string, GangOutcome>(StringComparer.Ordinal);
        private readonly HashSet<string> _thrownOut = new HashSet<string>();
        private readonly Dictionary<string, int> _throwOuts = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly HashSet<PlayerId> _fighters = new HashSet<PlayerId>();
        private readonly Dictionary<PlayerId, float> _downLeft = new Dictionary<PlayerId, float>();
        private readonly Dictionary<PlayerId, int> _hits = new Dictionary<PlayerId, int>();
        private readonly List<PlayerId> _scratch = new List<PlayerId>();

        private GangScale _scale;
        private float _timer;
        private int _standUpsUsed;
        private bool _allDown;

        /// <param name="players">Host: şu an oturumdaki oyuncular (kavgaya hepsi katılır).</param>
        /// <param name="scaleFor">Oyuncu sayısı → ölçek (docs/10). <c>null</c> ise ×1, 3 çeteci.</param>
        public GangDirector(GangSettings settings, EventBus bus, Treasury treasury,
            Func<IReadOnlyCollection<PlayerId>> players, Func<int, GangScale> scaleFor = null)
        {
            _settings = settings;
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            _players = players ?? throw new ArgumentNullException(nameof(players));
            _scaleFor = scaleFor ?? (_ => new GangScale(1f, 3));

            _subscriptions.Add(_bus.Subscribe<DayEventTriggered>(OnDayEvent));
            _subscriptions.Add(_bus.Subscribe<DayEnded>(OnDayEnded));
            _subscriptions.Add(_bus.Subscribe<ThrownOut>(OnThrownOut));
            _subscriptions.Add(_bus.Subscribe<PlayerLeft>(OnPlayerLeft));
            _subscriptions.Add(_bus.Subscribe<PlayerJoined>(OnPlayerJoined));
        }

        public GangPhase Phase { get; private set; } = GangPhase.Idle;

        public GangSettings Settings => _settings;

        /// <summary>Bu karşılaşmadaki çeteci sayısı.</summary>
        public int MemberCount => _scale.Members;

        /// <summary>İstenen haraç (ölçeklenmiş).</summary>
        public int Demand => _scale.Scale(_settings.Harac);

        /// <summary>Kavga kaybedilirse alınacak para (ölçeklenmiş).</summary>
        public int LossTake => _scale.Scale(_settings.FightLossTake);

        /// <summary>Aşamanın kalan süresi (karar bekleyişi ya da kavga süresi, sn).</summary>
        public float TimeLeft => Phase == GangPhase.Deciding || Phase == GangPhase.Fighting ? _timer : 0f;

        public int ThrownOutCount => _thrownOut.Count;

        /// <summary>Herkes yere düşse de kavganın süreceği kaç hak kaldı.</summary>
        public int StandUpsLeft => Math.Max(0, _settings.StandUpChances - _standUpsUsed);

        /// <summary>Bu çeteci bu kavgada kaç kez dışarı atıldı.</summary>
        public int TimesThrownOut(string npcId) => npcId != null && _throwOuts.TryGetValue(npcId, out var n) ? n : 0;

        /// <summary>Bu kavgada pes edene kadar dışarı atıldı mı (<c>ThrownOut</c> kimliği, ör. <c>gang_12</c>).</summary>
        public bool WasThrownOut(string npcId) => npcId != null && _thrownOut.Contains(npcId);

        /// <summary>Bitmiş karşılaşmalar ve sonuçları (kayıtta tutulur, ileride dallanma için).</summary>
        public IReadOnlyDictionary<string, GangOutcome> Outcomes => _outcomes;

        public bool IsPlayerDown(PlayerId player) => _downLeft.ContainsKey(player);

        /// <summary>Host: çeteyi hemen getirir (gün olayı beklemeden; test/hata ayıklama). Daha önce bittiyse gelmez.</summary>
        public bool Arrive()
        {
            if (Phase != GangPhase.Idle || _outcomes.ContainsKey(_settings.EncounterId))
            {
                return false;
            }

            var count = Math.Max(1, _players().Count);
            _scale = _scaleFor(count);
            _timer = _settings.DecisionSeconds;
            Phase = GangPhase.Deciding;
            _bus.Publish(new GangArrived(_settings.EncounterId, _scale.Members, Demand, _settings.DecisionSeconds));
            return true;
        }

        /// <summary>Host: tezgahta "Öde". Para yetmezse ne varsa alınır (docs/10).</summary>
        public bool Pay(PlayerId actor)
        {
            if (Phase != GangPhase.Deciding)
            {
                return false;
            }

            Resolve(GangOutcome.Paid, Demand);
            return true;
        }

        /// <summary>Host: tezgahta "Defol". Kavga başlar.</summary>
        public bool Refuse(PlayerId actor)
        {
            if (Phase != GangPhase.Deciding)
            {
                return false;
            }

            StartFight();
            return true;
        }

        /// <summary>
        /// Host: bir çeteci bir oyuncuya vurdu. <see cref="GangSettings.HitsToKnockDownPlayer"/> vuruşta oyuncu yere düşer
        /// (<see cref="PlayerKnockedDown"/>). Yerdeki oyuncuya vuruş sayılmaz.
        /// </summary>
        /// <returns>Bu vuruşla yere düştüyse <c>true</c>.</returns>
        public bool HitPlayer(PlayerId player)
        {
            if (Phase != GangPhase.Fighting || !_fighters.Contains(player) || _downLeft.ContainsKey(player))
            {
                return false;
            }

            _hits.TryGetValue(player, out var hits);
            hits++;
            if (hits < _settings.HitsToKnockDownPlayer)
            {
                _hits[player] = hits;
                return false;
            }

            _hits.Remove(player);
            _downLeft[player] = _settings.PlayerDownSeconds;
            _bus.Publish(new PlayerKnockedDown(player, _settings.PlayerDownSeconds));
            CheckAllDown();
            return true;
        }

        /// <summary>Host: zamanı ilerletir (karar bekleyişi, kavga süresi, yerdeki oyuncular).</summary>
        public void Tick(float deltaSeconds)
        {
            if (deltaSeconds <= 0f)
            {
                return;
            }

            if (Phase == GangPhase.Deciding)
            {
                _timer -= deltaSeconds;
                if (_timer <= 0f)
                {
                    // docs/11: süre dolarsa ödemeyi reddetmiş sayılır.
                    StartFight();
                }

                return;
            }

            if (Phase != GangPhase.Fighting)
            {
                return;
            }

            TickDownPlayers(deltaSeconds);
            if (Phase != GangPhase.Fighting)
            {
                return;
            }

            _timer -= deltaSeconds;
            if (_timer <= 0f)
            {
                Resolve(GangOutcome.FightLost, LossTake);
            }
        }

        /// <summary>Kayıttan yükleme: bitmiş karşılaşmalar.</summary>
        public void Restore(IEnumerable<KeyValuePair<string, GangOutcome>> outcomes)
        {
            _outcomes.Clear();
            if (outcomes == null)
            {
                return;
            }

            foreach (var pair in outcomes)
            {
                if (!string.IsNullOrEmpty(pair.Key))
                {
                    _outcomes[pair.Key] = pair.Value;
                }
            }
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void OnDayEvent(DayEventTriggered e)
        {
            if (e.DayNumber == _settings.Day && string.Equals(e.EventId, _settings.ArrivalEventId, StringComparison.Ordinal))
            {
                Arrive();
            }
        }

        private void OnDayEnded(DayEnded e)
        {
            // Öneri: gün karar verilmeden kapanırsa haraç ödenmiş sayılır; kavga sürerken kapanırsa kavga kaybedilir.
            if (Phase == GangPhase.Deciding)
            {
                Resolve(GangOutcome.Paid, Demand);
            }
            else if (Phase == GangPhase.Fighting)
            {
                Resolve(GangOutcome.FightLost, LossTake);
            }

            if (Phase == GangPhase.Done)
            {
                Phase = GangPhase.Idle;
            }
        }

        private void OnThrownOut(ThrownOut e)
        {
            var prefix = _settings.MemberTypeId + "_";
            if (Phase != GangPhase.Fighting || e.NpcId == null || !e.NpcId.StartsWith(prefix, StringComparison.Ordinal))
            {
                return;
            }

            var times = TimesThrownOut(e.NpcId) + 1;
            _throwOuts[e.NpcId] = times;
            if (times < _settings.ThrowOutsToBeat)
            {
                return; // Hırslandı, geri dönecek.
            }

            _thrownOut.Add(e.NpcId);
            if (_thrownOut.Count >= _scale.Members)
            {
                Resolve(GangOutcome.FightWon, 0);
            }
        }

        private void OnPlayerLeft(PlayerLeft e)
        {
            if (Phase != GangPhase.Fighting)
            {
                return;
            }

            _fighters.Remove(e.Player);
            _downLeft.Remove(e.Player);
            _hits.Remove(e.Player);
            CheckAllDown();
        }

        private void OnPlayerJoined(PlayerJoined e)
        {
            // Öneri: kavga sırasında katılan (ya da geri dönen) oyuncu da kavgaya girer.
            if (Phase == GangPhase.Fighting)
            {
                _fighters.Add(e.Player);
            }
        }

        private void StartFight()
        {
            Phase = GangPhase.Fighting;
            _timer = _settings.FightTimeLimitSeconds;
            _thrownOut.Clear();
            _throwOuts.Clear();
            _fighters.Clear();
            _downLeft.Clear();
            _hits.Clear();
            _standUpsUsed = 0;
            _allDown = false;
            foreach (var player in _players())
            {
                _fighters.Add(player);
            }

            _bus.Publish(new GangFightStarted(_settings.EncounterId, _scale.Members, _settings.FightTimeLimitSeconds));
            _bus.Publish(new BrawlHappened(BrawlScale.Major, BrawlAreas.LaundromatId));
        }

        private void TickDownPlayers(float deltaSeconds)
        {
            _scratch.Clear();
            _scratch.AddRange(_downLeft.Keys);
            foreach (var player in _scratch)
            {
                var left = _downLeft[player] - deltaSeconds;
                if (left > 0f)
                {
                    _downLeft[player] = left;
                    continue;
                }

                _downLeft.Remove(player);
                _allDown = false;
                _bus.Publish(new PlayerGotUp(player));
            }
        }

        private void CheckAllDown()
        {
            if (Phase != GangPhase.Fighting || _fighters.Count == 0)
            {
                return;
            }

            foreach (var fighter in _fighters)
            {
                if (!_downLeft.ContainsKey(fighter))
                {
                    return;
                }
            }

            if (_allDown)
            {
                return; // Bu düşüş zaten sayıldı (ör. yerdekilerden biri oyundan çıktı).
            }

            if (StandUpsLeft > 0)
            {
                _allDown = true;
                _standUpsUsed++;
                return;
            }

            Resolve(GangOutcome.FightLost, LossTake);
        }

        private void Resolve(GangOutcome outcome, int amount)
        {
            var taken = amount > 0 ? _treasury.Extract(amount, MoneyCategories.GangProtection) : 0;
            Phase = GangPhase.Done;
            _timer = 0f;
            _outcomes[_settings.EncounterId] = outcome;

            _bus.Publish(new GangResolved(_settings.EncounterId, outcome, taken));

            // Karşılaşma bitti: yerdekiler hemen kalkar.
            _scratch.Clear();
            _scratch.AddRange(_downLeft.Keys);
            _downLeft.Clear();
            _hits.Clear();
            foreach (var player in _scratch)
            {
                _bus.Publish(new PlayerGotUp(player));
            }
        }
    }
}
